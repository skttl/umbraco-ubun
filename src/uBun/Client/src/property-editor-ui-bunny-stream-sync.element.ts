import { html, customElement, property, state } from '@umbraco-cms/backoffice/external/lit';
import type { UmbPropertyEditorUiElement } from '@umbraco-cms/backoffice/property-editor';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { BunnyStreamValue } from './types/bunnystreamvalue';
import { client } from './api/client.gen';
import { VideoStatus, Ubun } from './api';

@customElement('ubun-property-editor-ui-bunny-stream-sync')
export class UBunPropertyEditorUIBunnyStreamSyncElement extends UmbLitElement implements UmbPropertyEditorUiElement {
  @property() public set value(newValue: BunnyStreamValue | undefined | null) {
    const changed = this._value?.JobId !== newValue?.JobId || this._value?.VideoId !== newValue?.VideoId;
    this._value = newValue;
    if (changed) {
      this._resolved = null;
      this._status = null;
      this.#refresh();
    }
  }
  public get value(): BunnyStreamValue | undefined | null { return this._value; }
  @state() private _value: BunnyStreamValue | undefined | null = null;
  @state() private _status: VideoStatus | null = null;
  @state() private _statusLoading = false;

  @state() private _resolved: BunnyStreamValue | null = null;
  #timer?: number;
  #request?: AbortController;
  #delay = 5000;
  #deadline = 0;

  override connectedCallback() {
    super.connectedCallback();
    document.addEventListener('visibilitychange', this.#visibilityChanged);
    this.#refresh();
  }

  override disconnectedCallback() {
    document.removeEventListener('visibilitychange', this.#visibilityChanged);
    this.#stop();
    super.disconnectedCallback();
  }

  #stop() {
    window.clearTimeout(this.#timer);
    this.#request?.abort();
    this.#request = undefined;
    this._statusLoading = false;
  }

  #visibilityChanged = () => {
    if (document.hidden) this.#stop();
    else if (this.#shouldPoll()) void this.#fetchStatus();
  };

  #refresh = () => {
    this.#stop();
    this.#delay = 5000;
    this.#deadline = Date.now() + 15 * 60_000;
    void this.#fetchStatus();
  };

  #shouldPoll() {
    return this._status === null || this._status === VideoStatus.UNKNOWN || this._status === VideoStatus.PREPARING;
  }

  #fetchStatus = async () => {
    const assetId = this.value?.VideoId;
    const jobId = this.value?.JobId;
    if ((!assetId && !jobId) || !this.isConnected || document.hidden || this.#request || Date.now() >= this.#deadline) return;
    const request = this.#request = new AbortController();
    this._statusLoading = true;
    try {
      if (jobId) {
        const { data, response } = await client.get<{ 200: { assetId: string; playbackUrl: string; failed: boolean } }>({
          security: [{ type: 'http', scheme: 'bearer' }],
          url: '/umbraco/ubun/api/v1/sync/' + encodeURIComponent(jobId), signal: request.signal,
        });
        if (request.signal.aborted) return;
        if (response.status === 204) this._status = VideoStatus.PREPARING;
        else if (!data) this._status = VideoStatus.UNKNOWN;
        else if (data.failed) this._status = VideoStatus.ERRORED;
        else {
          this._resolved = { VideoId: data.assetId, HlsUrl: data.playbackUrl };
          this._status = VideoStatus.READY;
        }
      } else {
        const { data } = await Ubun.getStatus({ query: { videoId: assetId! }, signal: request.signal });
        if (!request.signal.aborted) this._status = data ?? VideoStatus.UNKNOWN;
      }
    } catch {
      if (!request.signal.aborted) this._status = VideoStatus.UNKNOWN;
    } finally {
      if (this.#request === request) {
        this.#request = undefined;
        this._statusLoading = false;
        if (this.#shouldPoll()) {
          this.#timer = window.setTimeout(this.#fetchStatus, this.#delay);
          this.#delay = Math.min(this.#delay * 2, 30_000);
        }
      }
    }
  }

  #assetStatusColor = (status: VideoStatus | null) => {
    switch (status) {
      case VideoStatus.PREPARING: return 'warning';
      case VideoStatus.ERRORED: return 'danger';
      case VideoStatus.READY: return 'positive';
      default: return 'default';
    }
  };

  #assetStatusLabel = (status: VideoStatus | null) => {
    switch (status) {
      case VideoStatus.PREPARING: return 'Preparing';
      case VideoStatus.ERRORED: return 'Errored';
      case VideoStatus.READY: return 'Ready';
      case VideoStatus.NOT_FOUND: return 'Not Found';
      default: return 'Unknown';
    }
  };

  override render() {
    const video = this._resolved ?? this.value;
    return video
      ? html`<uui-ref-node name=${video.VideoId ?? 'No asset id'} detail=${video.HlsUrl ?? 'No playback URL'} readonly>
          <uui-icon slot="icon" name="icon-video"></uui-icon>
          ${this._statusLoading ? html`<uui-loader size="s" slot="tag"></uui-loader>` : html`<uui-tag size="s" slot="tag" color=${this.#assetStatusColor(this._status)} @click=${this.#refresh}>${this.#assetStatusLabel(this._status)}</uui-tag>`}
        </uui-ref-node>`
      : html`<uui-tag look="placeholder">No video uploaded to Bunny Stream</uui-tag>`;
  }
}

export default UBunPropertyEditorUIBunnyStreamSyncElement;
declare global { interface HTMLElementTagNameMap { 'ubun-property-editor-ui-bunny-stream-sync': UBunPropertyEditorUIBunnyStreamSyncElement; } }
