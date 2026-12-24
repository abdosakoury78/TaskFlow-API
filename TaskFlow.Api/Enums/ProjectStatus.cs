using System.Text.Json.Serialization;
public enum ProjectStatus
{
    [JsonStringEnumMemberName("active")]
    Active,
    [JsonStringEnumMemberName("completed")]
    Completed,
    [JsonStringEnumMemberName("on-hold")]
    OnHold
}