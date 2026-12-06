namespace DutyTracker.Models;

public record Participant(string Id, int OrderIndex, string FullName, string ShortName)
{
    public string FormattedNumber => $"№{OrderIndex:D2}";
    public string SurnameAndName => string.Join(' ', FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2));
    public string Patronymic => string.Join(' ', FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(2));
}

public record DutyAssignment(int DayNumber, DateOnly Date, string DayOfWeekFull, string DayOfWeekShort, string FormattedDate, string FormattedShortDate, Participant FirstDuty, Participant? SecondDuty, bool IsOddCompletionPair, string? OddCompletionNote, DateOnly WeekKey);
public record WeekSchedule(int WeekNumber, DateOnly WeekKey, string WeekRangeLabel, IReadOnlyList<DutyAssignment> Days);
public record EffectiveDateInfo(DateOnly EffectiveDate, DateOnly CurrentCalendarDate, bool IsSwitchedToNextDay, string LocalTimeFormatted, string EffectiveDateFormatted, string EffectiveDayOfWeek, string TodayDateFormatted, string TodayDayOfWeek, DateOnly TomorrowDate);
public record TodayLookup(string Status, EffectiveDateInfo EffectiveDateInfo, DutyAssignment? CurrentAssignment, DutyAssignment? NextAssignment);
