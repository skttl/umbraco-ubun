using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Scoping;
using Locks = Umbraco.Cms.Core.Constants.Locks;
using Umbraco.Extensions;
using uBun.Models;

namespace uBun.Services;

// One transfer per instance. The lease also prevents another instance taking the same job.
internal sealed class SyncWorker(IServiceScopeFactory factory, IRuntimeState runtime, ILogger<SyncWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            if (runtime.Level != RuntimeLevel.Run) continue;
            try
            {
                using var scope = factory.CreateScope();
                foreach (var job in scope.ServiceProvider.GetRequiredService<SyncStore>().Due().Take(32).ToArray())
                {
                    stoppingToken.ThrowIfCancellationRequested();
                    using var work = factory.CreateScope();
                    await Process(work.ServiceProvider, job, stoppingToken);
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Unable to process the BunnyStream queue");
            }
        }
    }

    private async Task Process(IServiceProvider services, SyncJob original, CancellationToken token)
    {
        var store = services.GetRequiredService<SyncStore>();
        var service = services.GetRequiredService<IBunnyStreamService>();
        var job = original with { Due = DateTime.UtcNow.AddMinutes(40) };
        if (!store.Update(original, job)) return;
        try
        {
            if (job.Delete != null)
            {
                await service.DeleteVideo(job.Delete, token);
                store.Update(job, null);
                return;
            }

            var node = await Load(services, job);
            var raw = node?.GetValue<string>(job.Property);
            var value = raw == null ? null : JsonSerializer.Deserialize<BunnyStreamValue>(raw);
            if (node == null || value?.JobId != job.Id || value.Src != node.GetValue<string>(job.Upload))
            {
                store.Update(job, null, replaced: job.Uploaded);
                return;
            }

            if (job.Uploaded == null)
            {
                var files = services.GetRequiredService<MediaFileManager>();
                var (asset, hash) = await Upload(files, service, node, job.Upload, value, token);
                if (asset == null)
                {
                    await Complete(services, store, job, value, null);
                    return;
                }
                ArgumentException.ThrowIfNullOrEmpty(asset.Guid);
                var uploaded = job with { Uploaded = asset.Guid, Hash = hash, Attempts = 0 };
                if (!store.Update(job, uploaded))
                {
                    await service.DeleteVideo(asset.Guid, token);
                    return;
                }
                job = uploaded;

            }

            var current = await service.GetVideo(job.Uploaded!, token);
            if (current?.Status == 4)
            {
                await Complete(services, store, job, value, current.HlsUrl, current.EmbedUrl);
                return;
            }
            if (current?.Status is 5 or 6 || job.Attempts >= 120)
                store.Update(job, null, new BunnyStreamValue { Failed = true }, job.Uploaded);
            else
                store.Update(job, job with { Attempts = job.Attempts + 1,
                    Due = DateTime.UtcNow.AddSeconds(Math.Min(60, 5 * (job.Attempts + 1))) });
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            store.Update(job, job with { Due = DateTime.UtcNow });
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "BunnyStream job {JobId} failed", job.Id);
            if (job.Failures >= 5 && job.Delete == null)
                store.Update(job, null, new BunnyStreamValue { Failed = true }, job.Uploaded);
            else
                store.Update(job, job with { Failures = job.Failures + 1,
                    Due = DateTime.UtcNow.AddSeconds(10 << Math.Min(job.Failures, 8)) });
        }
    }

    private static async Task<IContentBase?> Load(IServiceProvider services, SyncJob job) => job.Kind switch
    {
        "media" => services.GetRequiredService<IMediaService>().GetById(job.Node),
        "member" => (await services.GetRequiredService<IMemberService>().GetByKeysAsync([job.Node])).SingleOrDefault(),
        _ => services.GetRequiredService<IContentService>().GetById(job.Node)
    };

    internal static async Task Complete(IServiceProvider services, SyncStore store, SyncJob job,
        BunnyStreamValue previous, string? url, string? embedUrl = null)
    {
        // Re-read under the tree lock after network I/O. Only write the property we own.
        using var scope = services.GetRequiredService<ICoreScopeProvider>().CreateCoreScope();
        scope.WriteLock(job.Kind switch
        {
            "media" => Locks.MediaTree, "member" => Locks.MemberTree, _ => Locks.ContentTree
        });
        var node = await Load(services, job);
        var raw = node?.GetValue<string>(job.Property);
        if (node == null || raw == null || JsonSerializer.Deserialize<BunnyStreamValue>(raw)?.JobId != job.Id
            || node.GetValue<string>(job.Upload) != previous.Src)
        {
            store.Update(job, null, replaced: job.Uploaded);
            scope.Complete();
            return;
        }

        var result = job.Uploaded == null ? previous : new BunnyStreamValue { JobId = job.Id, Src = previous.Src,
            Sha256 = job.Hash, VideoId = job.Uploaded, HlsUrl = url, EmbedUrl = embedUrl };
        if (store.Update(job, null, result, job.Uploaded == null ? null : previous.VideoId))
        {
            node.SetValue(job.Property, JsonSerializer.Serialize(result));
            // Never publish here. A published pending value resolves through the converter.
            switch (node)
            {
                case IMedia media:
                    if (!services.GetRequiredService<IMediaService>().Save(media).Success)
                        throw new InvalidOperationException("Saving media was cancelled.");
                    break;
                case IMember member:
                    services.GetRequiredService<IMemberService>().Save(member);
                    break;
                case IContent content:
                    if (!services.GetRequiredService<IContentService>().Save(content).Success)
                        throw new InvalidOperationException("Saving content was cancelled.");
                    break;
            }
        }
        scope.Complete();
    }

    internal static async Task<(BunnyVideo? Asset, string Hash)> Upload(MediaFileManager files,
        IBunnyStreamService service, IContentBase node, string alias, BunnyStreamValue previous, CancellationToken token)
    {
        await using var file = files.GetFile(node, out var path, alias) ?? throw new FileNotFoundException();
        var length = file.CanSeek ? file.Length : files.FileSystem.GetSize(path!);
        if (length <= 0) throw new InvalidDataException("Empty video file.");
        if (previous.Sha256 != null && previous.VideoId != null)
        {
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(file, token));
            if (hash == previous.Sha256) return (null, hash);
            if (file.CanSeek) file.Position = 0;
        }
        await using var reopened = !file.CanSeek && previous.Sha256 != null
            ? files.FileSystem.OpenFile(path!) : null;
        if (service is BunnyStreamService bunnyStream)
        {
            using var digest = SHA256.Create();
            await using var stream = new CryptoStream(reopened ?? file, digest, CryptoStreamMode.Read, leaveOpen: true);
            var asset = await bunnyStream.Upload(stream, length, node.Name ?? "Untitled video", token);
            return (asset, Convert.ToHexString(digest.Hash!));
        }

        // Compatibility for custom implementations of the original byte[] contract.
        var bytes = new byte[checked((int)length)];
        await (reopened ?? file).ReadExactlyAsync(bytes, token);
        var created = await service.CreateVideo(bytes, node.Name ?? "Untitled video", token);
        return (created, Convert.ToHexString(SHA256.HashData(bytes)));
    }
}
