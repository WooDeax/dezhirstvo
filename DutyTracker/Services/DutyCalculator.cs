using System.Text.RegularExpressions;
using DutyTracker.Models;

namespace DutyTracker.Services;

public static class DutyCalculator
{
    public const string GroupName = "1-ПО-2";
    public static readonly DateOnly DefaultStartDate = new(2026, 10, 26);
    private static readonly string[] MonthsGenitive = ["января", "февраля", "марта", "апреля", "мая", "июня", "июля", "августа", "сентября", "октября", "ноября", "декабря"];
    private static readonly string[] DaysFull = ["Воскресенье", "Понедельник", "Вторник", "Среда", "Четверг", "Пятница", "Суббота"];
    private static readonly string[] DaysShort = ["Вс", "Пн", "Вт", "Ср", "Чт", "Пт", "Сб"];

    public static readonly string[] RawParticipants =
    [
        "Аврашко Матвей Анатольевич", "Бутырева Милана Романовна", "Вавилов Данил Сергеевич",
        "Верещагина Кристина Дмитриевна", "Гаврюшенко Иван Александрович", "Гиевская Вера Сергеевна",
        "Горяев Михаил Андреевич", "Григориади Полина Алексеевна", "Евсеев Дмитрий Валентинович",
        "Каликаки Илья Александрович", "Коцюруба Ярослав Русланович", "Мавропуло Мария Михайловна",
        "Мартиросян Артур Русланович", "Медведев Денис Сергеевич", "Мещерякова Екатерина Андреевна",
        "Панкратов Кирилл Алексеевич", "Павлов Михаил Иванович", "Пичугин Артём Сергеевич",
        "Прудник Яков Евгеньевич", "Романова Юлия Артёмовна", "Рыжак Артём Русланович",
        "Славенская Софья Сергеевна", "Сотников Матвей Денисович", "Шапкова Дарья Витальевна",
        "Шарафутдинов Тимур"
    ];

    public static IReadOnlyList<Participant> BuildParticipants()
    {
        var seen = new HashSet<string>();
        var list = new List<Participant>();
        foreach (var raw in RawParticipants)
        {
            var clean = Regex.Replace(raw.Trim(), @"\s+", " ");
            if (string.IsNullOrEmpty(clean) || !seen.Add(clean.ToLowerInvariant().Replace('ё', 'е'))) continue;
            int idx = list.Count + 1;
            var parts = clean.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var shortName = parts.Length <= 1 ? clean : $"{parts[0]} {string.Join(' ', parts.Skip(1).Take(2).Select(p => $"{char.ToUpperInvariant(p[0])}."))}";
            list.Add(new Participant($"p-{idx}", idx, clean, shortName));
        }
        return list;
    }

    public static bool IsStudyDay(DateOnly date) => date.DayOfWeek != DayOfWeek.Sunday;
    public static DateOnly NextStudyDay(DateOnly date) { var n = date.AddDays(1); while (!IsStudyDay(n)) n = n.AddDays(1); return n; }
    public static DateOnly GetMondayOfWeek(DateOnly date) => date.AddDays(-((int)date.DayOfWeek == 0 ? 6 : (int)date.DayOfWeek - 1));
    public static string FormatLongDate(DateOnly d) => $"{d.Day} {MonthsGenitive[d.Month - 1]} {d.Year}";
    public static string FormatShortDate(DateOnly d) => $"{d.Day:D2}.{d.Month:D2}.{d.Year}";

    public static int GetStudyDayIndex(DateOnly target, DateOnly start)
    {
        var startMon = GetMondayOfWeek(start);
        int startDow = (int)start.DayOfWeek == 0 ? 0 : (int)start.DayOfWeek - 1;
        var targetMon = GetMondayOfWeek(target);
        int targetDow = (int)target.DayOfWeek == 0 ? 0 : (int)target.DayOfWeek - 1;
        return ((targetMon.DayNumber - startMon.DayNumber) / 7) * 6 + (targetDow - startDow);
    }

    public static DutyAssignment? GetAssignmentForDate(IReadOnlyList<Participant> participants, DateOnly date, DateOnly start)
    {
        if (participants.Count == 0 || !IsStudyDay(date)) return null;
        int n = participants.Count, dayIdx = GetStudyDayIndex(date, start);
        int idx1 = ((dayIdx * 2) % n + n) % n, idx2 = (((dayIdx * 2 + 1) % n) + n) % n;
        var first = participants[idx1];
        var second = n > 1 ? participants[idx2] : null;
        bool isOddWrap = n > 1 && idx1 > idx2;
        int dow = (int)date.DayOfWeek;
        return new DutyAssignment(dayIdx + 1, date, DaysFull[dow], DaysShort[dow], FormatLongDate(date), FormatShortDate(date), first, second, isOddWrap, null, GetMondayOfWeek(date));
    }

    public static WeekSchedule GetWeekSchedule(IReadOnlyList<Participant> participants, DateOnly activeDate, DateOnly start)
    {
        var monday = GetMondayOfWeek(activeDate);
        var days = Enumerable.Range(0, 6).Select(i => GetAssignmentForDate(participants, monday.AddDays(i), start)).Where(x => x != null).Cast<DutyAssignment>().ToList();
        return new WeekSchedule(Math.Max(1, GetStudyDayIndex(monday, start) / 6 + 1), monday, $"{FormatLongDate(monday)} - {FormatLongDate(monday.AddDays(5))}", days);
    }

    public static EffectiveDateInfo GetEffectiveDateInfo(DateTime now)
    {
        var today = DateOnly.FromDateTime(now);
        var effective = today.DayOfWeek == DayOfWeek.Sunday ? today.AddDays(1) : (now.Hour >= 14 ? NextStudyDay(today) : today);
        return new EffectiveDateInfo(effective, today, effective != today, $"{now.Hour:D2}:{now.Minute:D2}", FormatLongDate(effective), DaysFull[(int)effective.DayOfWeek], FormatLongDate(today), DaysFull[(int)today.DayOfWeek], today.AddDays(1));
    }

    public static TodayLookup BuildTodayLookup(IReadOnlyList<Participant> participants, DateOnly start, DateTime now)
    {
        var info = GetEffectiveDateInfo(now);
        if (participants.Count == 0) return new TodayLookup("empty", info, null, null);
        var effectiveStart = IsStudyDay(start) ? start : NextStudyDay(start);
        if (info.EffectiveDate < effectiveStart) return new TodayLookup("before_start", info, null, GetAssignmentForDate(participants, effectiveStart, effectiveStart));
        return new TodayLookup("active", info, GetAssignmentForDate(participants, info.EffectiveDate, effectiveStart), GetAssignmentForDate(participants, NextStudyDay(info.EffectiveDate), effectiveStart));
    }
}
