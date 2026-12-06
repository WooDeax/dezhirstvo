using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DutyTracker.Models;
using DutyTracker.Services;

var token = Environment.GetEnvironmentVariable("TG_BOT_TOKEN") ?? "";
var defaultChatId = Environment.GetEnvironmentVariable("TG_CHAT_ID") ?? "";
if (string.IsNullOrWhiteSpace(token)) { Console.WriteLine("Укажите TG_BOT_TOKEN"); return; }

var mskZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Moscow");
DateTime NowMsk() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, mskZone);
var participants = DutyCalculator.BuildParticipants();
using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(40) };
var apiBase = "https:" + "https://telegram.org" + token + "/";

string FormatToday(DateTime now)
{
    var lookup = DutyCalculator.BuildTodayLookup(participants, DutyCalculator.DefaultStartDate, now);
    var info = lookup.EffectiveDateInfo;
    var a = lookup.CurrentAssignment;
    var next = lookup.NextAssignment;
    if (a is null) return "Нет данных о дежурствах.";

    var sub = info.IsSwitchedToNextDay ? $"<i>Сегодня: {info.TodayDayOfWeek.ToLowerInvariant()}, {info.TodayDateFormatted}</i>\n" : "";
    var p2 = a.SecondDuty is not null ? $"\n👤 <b>Дежурный 2</b> ({a.SecondDuty.FormattedNumber}):\n<b>{a.SecondDuty.FullName}</b>\n" : "";
    var nextBlock = "";
    if (next is not null)
    {
        var np2 = next.SecondDuty is not null ? $"\n• {next.SecondDuty.FormattedNumber} {next.SecondDuty.FullName}" : "";
        nextBlock = $"\n──────────────\n⏭ <b>Следующее дежурство</b> ({next.DayOfWeekFull}, {next.FormattedShortDate}):\n• {next.FirstDuty.FormattedNumber} {next.FirstDuty.FullName}{np2}";
    }
    return $"📌 <b>Группа {DutyCalculator.GroupName}</b>\n{sub}📅 <b>{info.EffectiveDayOfWeek}, {info.EffectiveDateFormatted}</b>\n\n" +
           $"👤 <b>Дежурный 1</b> ({a.FirstDuty.FormattedNumber}):\n<b>{a.FirstDuty.FullName}</b>\n{p2}{nextBlock}";
}

string FormatWeek(DateTime now, int? selectedDow = null)
{
    var info = DutyCalculator.GetEffectiveDateInfo(now);
    var week = DutyCalculator.GetWeekSchedule(participants, info.EffectiveDate, DutyCalculator.DefaultStartDate);
    var lines = new List<string> { $"🗓 <b>Расписание ({DutyCalculator.GroupName})</b>", $"<i>{week.WeekRangeLabel}</i>\n" };

    foreach (var d in week.Days)
    {
        bool isAct = d.Date == info.EffectiveDate;
        string tag = isAct ? (d.Date == info.CurrentCalendarDate ? " — <b>дежурят сегодня</b>" : d.Date == info.TomorrowDate ? " — <b>дежурят завтра</b>" : $" — <b>дежурят в {d.DayOfWeekFull.ToLowerInvariant()}</b>") : "";
        string mark = (selectedDow.HasValue && (int)d.Date.DayOfWeek == selectedDow.Value) ? "👉 " : "";
        string p2 = d.SecondDuty is not null ? $" | {d.SecondDuty.FormattedNumber} {d.SecondDuty.ShortName}" : "";
        lines.Add($"{mark}<b>{d.DayOfWeekFull}</b> ({d.FormattedShortDate}){tag}\n    {d.FirstDuty.FormattedNumber} {d.FirstDuty.ShortName}{p2}");
    }
    return string.Join("\n", lines);
}

object WeekKeyboard(DateTime now)
{
    var info = DutyCalculator.GetEffectiveDateInfo(now);
    var week = DutyCalculator.GetWeekSchedule(participants, info.EffectiveDate, DutyCalculator.DefaultStartDate);
    string[] shorts = ["Пн", "Вт", "Ср", "Чт", "Пт", "Сб"];
    var row = Enumerable.Range(0, 6).Select(i =>
    {
        var d = week.WeekKey.AddDays(i);
        return new { text = $"{shorts[i]} {d.Day:D2}.{d.Month:D2}", callback_data = $"day_{i + 1}" };
    }).ToArray();
    var appRow = new object[] {
        new { text = "📱 Открыть в Telegram", web_app = new { url = "https://woodeax.github.io/dezhirstvo/" } },
        new { text = "📥 Скачать APK", url = "https://github.com/WooDeax/dezhirstvo/releases/download/latest-apk/ru.group1po2.duty-Signed.apk" }
    };
    return new { inline_keyboard = new object[][] { row, appRow } };
}

string FormatParticipants(DateTime now, string query = "")
{
    var info = DutyCalculator.GetEffectiveDateInfo(now);
    var week = DutyCalculator.GetWeekSchedule(participants, info.EffectiveDate, DutyCalculator.DefaultStartDate);
    var map = new Dictionary<string, DutyAssignment>();
    foreach (var d in week.Days) { map.TryAdd(d.FirstDuty.Id, d); if (d.SecondDuty != null) map.TryAdd(d.SecondDuty.Id, d); }

    var q = query.Trim().ToLowerInvariant().Replace('ё', 'е');
    var list = string.IsNullOrEmpty(q)
        ? participants
        : participants.Where(p => p.FullName.ToLowerInvariant().Replace('ё', 'е').Contains(q) || p.OrderIndex.ToString() == q).ToList();

    if (list.Count == 0)
        return $"🔍 <b>Ничего не найдено</b>\nПо запросу «{query}» никого нет.";

    var header = string.IsNullOrEmpty(q) ? $"👥 <b>Участники группы {DutyCalculator.GroupName} ({list.Count})</b>\n" : $"🔍 <b>Поиск: «{query}»</b>\n";
    var lines = new List<string> { header };
    foreach (var p in list)
    {
        map.TryGetValue(p.Id, out var a);
        string dateStr = a is not null ? $"{a.DayOfWeekShort}, {a.FormattedShortDate}" : "—";
        string badge = (a is not null && a.Date == info.EffectiveDate)
            ? (a.Date == info.CurrentCalendarDate ? " <b>(дежурит сегодня)</b>" : a.Date == info.TomorrowDate ? " <b>(дежурит завтра)</b>" : $" <b>(дежурит в {a.DayOfWeekFull.ToLowerInvariant()})</b>")
            : "";
        lines.Add($"{p.FormattedNumber} <b>{p.SurnameAndName}</b> {p.Patronymic} — <i>{dateStr}</i>{badge}");
    }
    return string.Join("\n", lines);
}

async Task SendMsg(string chatId, string text, object? markup = null)
{
    var payload = markup is null
        ? (object)new { chat_id = chatId, text, parse_mode = "HTML" }
        : new { chat_id = chatId, text, parse_mode = "HTML", reply_markup = markup };
    await http.PostAsJsonAsync(apiBase + "sendMessage", payload);
}

if (args.Contains("--notify"))
{
    var now = NowMsk();
    if (now.DayOfWeek == DayOfWeek.Saturday && Environment.GetEnvironmentVariable("FORCE_SEND") != "true") return;
    var target = now.Hour < 14 ? now.Date.AddHours(14) : now;
    if (!string.IsNullOrWhiteSpace(defaultChatId))
        await SendMsg(defaultChatId, FormatToday(target), WeekKeyboard(target));
    return;
}

Console.WriteLine("Бот 1-ПО-2 запущен...");
long offset = 0;
DateOnly lastAutoSentDate = DateOnly.MinValue;

while (true)
{
    try
    {
        var now = NowMsk();
        var today = DateOnly.FromDateTime(now);
        if (!string.IsNullOrWhiteSpace(defaultChatId) && now.Hour == 14 && now.DayOfWeek != DayOfWeek.Saturday && lastAutoSentDate != today)
        {
            lastAutoSentDate = today;
            await SendMsg(defaultChatId, FormatToday(now), WeekKeyboard(now));
        }

        var res = await http.GetFromJsonAsync<JsonElement>($"{apiBase}getUpdates?offset={offset}&timeout=25");
        if (!res.TryGetProperty("result", out var updates)) continue;

        foreach (var u in updates.EnumerateArray())
        {
            offset = u.GetProperty("update_id").GetInt64() + 1;
            if (u.TryGetProperty("callback_query", out var cb))
            {
                var cbId = cb.GetProperty("id").GetString();
                var data = cb.GetProperty("data").GetString() ?? "";
                var msg = cb.GetProperty("message");
                var chatId = msg.GetProperty("chat").GetProperty("id").GetInt64().ToString();
                var msgId = msg.GetProperty("message_id").GetInt64();
                if (data.StartsWith("day_") && int.TryParse(data[4..], out var dow))
                    await http.PostAsJsonAsync(apiBase + "editMessageText", new { chat_id = chatId, message_id = msgId, text = FormatWeek(NowMsk(), dow), parse_mode = "HTML", reply_markup = WeekKeyboard(NowMsk()) });
                await http.PostAsJsonAsync(apiBase + "answerCallbackQuery", new { callback_query_id = cbId });
            }
            else if (u.TryGetProperty("message", out var msg) && msg.TryGetProperty("text", out var txtEl))
            {
                var chatId = msg.GetProperty("chat").GetProperty("id").GetInt64().ToString();
                var raw = txtEl.GetString()?.Trim() ?? "";
                var cmd = raw.Split(' ')[0].Split('@')[0].ToLowerInvariant();
                var arg = raw.Contains(' ') ? raw[(raw.IndexOf(' ') + 1)..] : "";

                if (cmd is "/start" or "/duty") await SendMsg(chatId, FormatToday(NowMsk()), WeekKeyboard(NowMsk()));
                else if (cmd == "/schedule") await SendMsg(chatId, FormatWeek(NowMsk()), WeekKeyboard(NowMsk()));
                else if (cmd == "/list") await SendMsg(chatId, FormatParticipants(NowMsk(), arg));
                else if (cmd == "/app")
                {
                    var kb = new { inline_keyboard = new object[][] { new object[] { new { text = "📱 Открыть приложение", web_app = new { url = "https://woodeax.github.io/dezhirstvo/" } } }, new object[] { new { text = "📥 Скачать Android APK", url = "https://github.com/WooDeax/dezhirstvo/releases/download/latest-apk/ru.group1po2.duty-Signed.apk" } } } };
                    await SendMsg(chatId, "📲 <b>Приложение «Дежурства 1-ПО-2»</b>\n\n• <b>Открыть в Telegram</b> — работает сразу на Android и iPhone без установки.\n• <b>Скачать Android APK</b> — нативное приложение (Avalonia C#).", kb);
                }
            }
        }
    }
    catch (Exception ex) { Console.WriteLine("Ошибка: " + ex.Message); await Task.Delay(3000); }
}
