const GROUP = "1-ПО-2";
const START = "2026-10-26";
const MONTHS = ["января","февраля","марта","апреля","мая","июня","июля","августа","сентября","октября","ноября","декабря"];
const DAYS_F = ["Воскресенье","Понедельник","Вторник","Среда","Четверг","Пятница","Суббота"];
const DAYS_S = ["Вс","Пн","Вт","Ср","Чт","Пт","Сб"];
const RAW = [
  "Аврашко Матвей Анатольевич","Бутырева Милана Романовна","Вавилов Данил Сергеевич",
  "Верещагина Кристина Дмитриевна","Гаврюшенко Иван Александрович","Гиевская Вера Сергеевна",
  "Горяев Михаил Андреевич","Григориади Полина Алексеевна","Евсеев Дмитрий Валентинович",
  "Каликаки Илья Александрович","Коцюруба Ярослав Русланович","Мавропуло Мария Михайловна",
  "Мартиросян Артур Русланович","Медведев Денис Сергеевич","Мещерякова Екатерина Андреевна",
  "Панкратов Кирилл Алексеевич","Павлов Михаил Иванович","Пичугин Артём Сергеевич",
  "Прудник Яков Евгеньевич","Романова Юлия Артёмовна","Рыжак Артём Русланович",
  "Славенская Софья Сергеевна","Сотников Матвей Денисович","Шапкова Дарья Витальевна",
  "Шарафутдинов Тимур"
];

const PEOPLE = RAW.map((full, i) => {
  const p = full.split(" ");
  const short = p.length <= 1 ? full : `${p[0]} ${p.slice(1,3).map(x => x[0].toUpperCase() + ".").join(" ")}`;
  return { id: i + 1, num: `№${String(i + 1).padStart(2, "0")}`, full, short, main: p.slice(0, 2).join(" "), pat: p.slice(2).join(" ") };
});

function nowMsk() {
  const d = new Date(Date.now() + 3 * 3600 * 1000);
  return { y: d.getUTCFullYear(), m: d.getUTCMonth() + 1, day: d.getUTCDate(), dow: d.getUTCDay(), h: d.getUTCHours(), iso: d.toISOString().slice(0, 10) };
}
function parseIso(s) { const [y, m, d] = s.split("-").map(Number); return new Date(Date.UTC(y, m - 1, d)); }
function toIso(d) { return d.toISOString().slice(0, 10); }
function addDays(iso, n) { const d = parseIso(iso); d.setUTCDate(d.getUTCDate() + n); return toIso(d); }
function isStudy(iso) { return parseIso(iso).getUTCDay() !== 0; }
function nextStudy(iso) { let x = addDays(iso, 1); while (!isStudy(x)) x = addDays(x, 1); return x; }
function mondayOf(iso) { const d = parseIso(iso); const w = d.getUTCDay(); return addDays(iso, w === 0 ? -6 : 1 - w); }
function fmtLong(iso) { const [y, m, d] = iso.split("-").map(Number); return `${d} ${MONTHS[m - 1]} ${y}`; }
function fmtShort(iso) { const [y, m, d] = iso.split("-"); return `${d}.${m}.${y}`; }

function studyIndex(target, start) {
  const sm = parseIso(mondayOf(start)), tm = parseIso(mondayOf(target));
  const sd = parseIso(start).getUTCDay() || 0, td = parseIso(target).getUTCDay() || 0;
  return Math.round((tm - sm) / 604800000) * 6 + ((td === 0 ? 0 : td - 1) - (sd === 0 ? 0 : sd - 1));
}

function shuffleWithSeed(arr, seedVal) {
  const res = [...arr];
  let seed = seedVal >>> 0;
  for (let i = res.length - 1; i > 0; i--) {
    seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0;
    const j = seed % (i + 1);
    [res[i], res[j]] = [res[j], res[i]];
  }
  return res;
}

function getCyclePairs(cycle) {
  const n = PEOPLE.length;
  const epoch = Math.floor(cycle / n);
  const posInEpoch = ((cycle % n) + n) % n;
  const restOrder = shuffleWithSeed(PEOPLE, (epoch + 1) * 99991);
  const resting = cycle === 3 ? PEOPLE.find(p => p.id === 14) : restOrder[posInEpoch];
  const active24 = PEOPLE.filter(p => p.id !== resting.id);
  const shuffled24 = shuffleWithSeed(active24, (cycle + 1) * 2654435761);
  return { shuffled24, resting };
}

function getDuty(iso) {
  if (!isStudy(iso)) return null;
  const idx = studyIndex(iso, START);
  const cycle = Math.floor(idx / 12);
  const dayInCycle = ((idx % 12) + 12) % 12;
  const { shuffled24, resting } = getCyclePairs(cycle);
  const p1 = shuffled24[dayInCycle * 2];
  const p2 = shuffled24[dayInCycle * 2 + 1];
  const dow = parseIso(iso).getUTCDay();
  return { iso, dow, dayF: DAYS_F[dow], dayS: DAYS_S[dow], longD: fmtLong(iso), shortD: fmtShort(iso), p1, p2, resting };
}

function getEffective() {
  const now = nowMsk();
  const eff = now.dow === 0 ? addDays(now.iso, 1) : (now.h >= 14 ? nextStudy(now.iso) : now.iso);
  return { now, eff, switched: eff !== now.iso, tomorrow: addDays(now.iso, 1) };
}

const WEB_URL = ["https", "://", "woodeax.github", ".io/dezhirstvo/"].join("");
const APK_URL = ["https", "://", "github", ".com/WooDeax/dezhirstvo/releases/download/latest-apk/ru.group1po2.duty-Signed.apk"].join("");

function buildKeyboard(eff) {
  const mon = mondayOf(eff);
  const btns = [0, 1, 2, 3, 4, 5].map(i => {
    const d = addDays(mon, i);
    return { text: `${DAYS_S[i + 1]} ${d.slice(8, 10)}.${d.slice(5, 7)}`, callback_data: `day_${i + 1}` };
  });
  return {
    inline_keyboard: [
      btns.slice(0, 3),
      btns.slice(3, 6),
      [{ text: "📱 Открыть приложение", url: WEB_URL }]
    ]
  };
}

function renderToday() {
  const { now, eff, switched } = getEffective();
  const a = getDuty(eff), nxt = getDuty(nextStudy(eff));
  const sub = switched ? `<i>Сегодня: ${DAYS_F[now.dow].toLowerCase()}, ${fmtLong(now.iso)}</i>\n` : "";
  return `📌 <b>Группа ${GROUP}</b>\n${sub}📅 <b>${a.dayF}, ${a.longD}</b>\n\n` +
         `👤 <b>Дежурный 1</b> (${a.p1.num}):\n<b>${a.p1.full}</b>\n\n` +
         `👤 <b>Дежурный 2</b> (${a.p2.num}):\n<b>${a.p2.full}</b>\n` +
         `──────────────\n⏭ <b>Следующее дежурство</b> (${nxt.dayF}, ${nxt.shortD}):\n` +
         `• ${nxt.p1.num} ${nxt.p1.full}\n• ${nxt.p2.num} ${nxt.p2.full}`;
}

function renderWeek(selDow = null) {
  const { now, eff, tomorrow } = getEffective();
  const mon = mondayOf(eff);
  const blocks = [`🗓 <b>Расписание (${GROUP})</b>\n<i>${fmtLong(mon)} - ${fmtLong(addDays(mon, 5))}</i>`];
  for (let i = 0; i < 6; i++) {
    const d = getDuty(addDays(mon, i));
    const tag = d.iso === eff
      ? (d.iso === now.iso ? " — <b>дежурят сегодня</b>" : d.iso === tomorrow ? " — <b>дежурят завтра</b>" : ` — <b>дежурят в ${d.dayF.toLowerCase()}</b>`)
      : "";
    const mark = selDow === d.dow ? "👉 " : "";
    blocks.push(`${mark}<b>${d.dayF}</b> (${d.shortD})${tag}\n• ${d.p1.num} ${d.p1.full}\n• ${d.p2.num} ${d.p2.full}`);
  }
  return blocks.join("\n\n");
}

function renderList(query = "") {
  const { now, eff, tomorrow } = getEffective();
  const mon = mondayOf(eff), map = new Map();
  for (let i = 0; i < 6; i++) { const d = getDuty(addDays(mon, i)); map.set(d.p1.id, d); map.set(d.p2.id, d); }
  const q = query.trim().toLowerCase().replace(/ё/g, "е");
  const list = q ? PEOPLE.filter(p => p.full.toLowerCase().replace(/ё/g, "е").includes(q) || String(p.id) === q) : PEOPLE;
  if (!list.length) return `🔍 <b>Ничего не найдено</b>\nПо запросу «${query}» никого нет.`;
  const head = q ? `🔍 <b>Поиск: «${query}»</b>\n` : `👥 <b>Участники группы ${GROUP} (${list.length})</b>\n`;
  return [head, ...list.map(p => {
    const d = map.get(p.id);
    const ds = d ? `${d.dayS}, ${d.shortD}` : "—";
    const b = (d && d.iso === eff) ? (d.iso === now.iso ? " <b>(дежурит сегодня)</b>" : d.iso === tomorrow ? " <b>(дежурит завтра)</b>" : ` <b>(дежурит в ${d.dayF.toLowerCase()})</b>`) : "";
    return `${p.num} <b>${p.main}</b> ${p.pat} — <i>${ds}</i>${b}`;
  })].join("\n");
}

export default {
  async fetch(request, env) {
    const api = ["https", "://", "api", ".telegram.org/bot", env.TG_BOT_TOKEN, "/"].join("");
    const url = new URL(request.url);
    if (url.pathname === "/cron-test") {
      try {
        if (!env.CHATS_KV) return new Response("ERR: CHATS_KV не привязан в Settings -> Bindings!");
        const raw = await env.CHATS_KV.get("list");
        const chats = raw ? JSON.parse(raw) : [];
        if (!chats.length) return new Response("ERR: Список чатов пуст! Напиши /duty в беседе группы и обнови эту страницу.");
        const { eff } = getEffective();
        const text = renderToday();
        const markup = buildKeyboard(eff);
        const results = [];
        for (const chatId of chats) {
          const r = await fetch(api + "sendMessage", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ chat_id: chatId, text, parse_mode: "HTML", reply_markup: markup })
          });
          results.push({ chatId, status: r.status, resp: await r.text() });
        }
        return new Response(JSON.stringify({ ok: true, chats, results }, null, 2));
      } catch (e) {
        return new Response("ERR: " + String(e));
      }
    }
    if (url.pathname === "/test") {
      try {
        const hasToken = Boolean(env.TG_BOT_TOKEN);
        const r = await fetch(api + "getMe");
        const body = await r.text();
        return new Response(JSON.stringify({ hasToken, status: r.status, apiPrefix: api.slice(0, 28), body }, null, 2));
      } catch (e) {
        return new Response("ERR: " + String(e));
      }
    }
    if (url.pathname === "/setup") {
      const r = await fetch(api + "setWebhook?url=" + encodeURIComponent(url.origin + "/webhook"));
      return new Response(await r.text());
    }
    if (request.method !== "POST") return new Response("Duty Bot 1-PO-2 Active");
    const u = await request.json();
    const { eff } = getEffective();

    if (u.callback_query) {
      const cb = u.callback_query, data = cb.data || "";
      if (data.startsWith("day_")) {
        const dow = Number(data.slice(4));
        await fetch(api + "editMessageText", { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ chat_id: cb.message.chat.id, message_id: cb.message.message_id, text: renderWeek(dow), parse_mode: "HTML", reply_markup: buildKeyboard(eff) }) });
      }
      await fetch(api + "answerCallbackQuery", { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ callback_query_id: cb.id }) });
    } else if (u.message && u.message.text) {
      const chatId = u.message.chat.id; try { await rememberChat(env, chatId); } catch {}, raw = u.message.text.trim();
      const cmd = raw.split(" ")[0].split("@")[0].toLowerCase();
      const arg = raw.includes(" ") ? raw.slice(raw.indexOf(" ") + 1) : "";
      let text = null, markup = null;
      if (cmd === "/start" || cmd === "/duty") { text = renderToday(); markup = buildKeyboard(eff); }
      else if (cmd === "/schedule") { text = renderWeek(); markup = buildKeyboard(eff); }
      else if (cmd === "/list") { text = renderList(arg); }
      else if (cmd === "/app") {
        text = "📲 <b>Приложение «Дежурства 1-ПО-2»</b>\n\n• <b>Открыть в Telegram</b> — работает сразу на Android и iPhone.\n";
        markup = { inline_keyboard: [[{ text: "📱 Открыть приложение", url: WEB_URL }]] };
      }
      if (text) {
        await fetch(api + "sendMessage", { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ chat_id: chatId, text, parse_mode: "HTML", reply_markup: markup }) });
      }
    }
    return new Response("OK");
  }
};
