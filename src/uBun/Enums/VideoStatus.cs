using System.Text.Json.Serialization;

namespace uBun.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum VideoStatus
{
    NotFound = 0,
    Unknown = 1,
    Preparing = 2,
    Errored = 3,
    Ready = 4,
}
