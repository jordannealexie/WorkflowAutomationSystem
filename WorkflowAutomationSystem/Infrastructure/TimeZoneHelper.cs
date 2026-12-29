namespace WorkflowAutomationSystem.Infrastructure;

public class TimeZoneHelper
{
    private readonly TimeZoneInfo _localZone;

    public TimeZoneHelper(TimeZoneInfo localZone)
    {
        _localZone = localZone;
    }

    public static TimeZoneHelper FromConfiguration(string timeZoneId)
    {
        TimeZoneInfo zone;
        try
        {
            zone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch
        {
            zone = TimeZoneInfo.Utc;
        }
        return new TimeZoneHelper(zone);
    }

    public DateTime ToLocal(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), _localZone);

    public DateTime ToUtc(DateTime local) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), _localZone);

    public string Format(DateTime? utc, string format = "yyyy-MM-dd HH:mm") =>
        utc.HasValue ? ToLocal(utc.Value).ToString(format) : "—";
}