// Google Flow (flow.google.com) image generation from the command line — Nano Banana 3 by default.
// Flow has no public API (every generation is guarded by reCAPTCHA), so this drives a real Chrome
// over CDP: one Chrome profile per Google account, logged in once by hand, then reused forever.
//
//   node flow.js gen "<prompt>" [options]       generate, download PNGs, print their paths
//       --ref <img>        reference image (repeatable): style / object to keep, image to edit
//       --n <1-4>          images per prompt (default 1)
//       --aspect <a:b>     1:1 (default), 16:9, 9:16, 4:3, 3:4, 3:2, 2:3, 4:5, 5:4, 21:9, 1:4, 4:1, 1:8, 8:1
//       --model <name>     model as written in Flow (default "Nano Banana 3")
//       --res <1K|2K>      resolution (default 1K = 1024 px; 2K = 2048 px for backgrounds and anything
//                          that needs detail — only on the paid account, free ones fall back to 1K)
//       --out <dir>        output folder (default Tools/flow/out)
//       --name <base>      file base name (default from the prompt)
//       --cut              also cut the background out: Tools/art/cutout.js --paper (<name>_cut.png + _check)
//       --no-open          don't open the result for the user (batches: open one overview sheet at the end instead)
//       --account <email>  use this account (default: the active one, rotating on limits)
//   node flow.js login [label]                  open a fresh profile on Google sign-in; log in by hand
//   node flow.js accounts                       list accounts, which is active, which hit a limit
//   node flow.js use <email>                    make this account active
//   node flow.js primary <email|none>           account always tried first (the paid one); others only while it is limited
//   node flow.js reset [email]                  clear the "limit reached" mark (all accounts if none given)
//   node flow.js shot <out.png>                 screenshot of the Flow tab (to see what went wrong)
//   node flow.js close                          close the automation Chrome
//
// Accounts: profiles live in ~/.flow-chrome/profiles/<label> (machine-bound — Chrome encrypts
// cookies per Windows user). Cookies are also exported to ~/keys/flow/<email>.json, which dev-sync
// carries (encrypted) to the other machine; there the profile is rebuilt from them, no new login.
// When Flow says the quota is used up, the account is marked for LIMIT_HOURS and the job reruns
// on the next account.
//
// Output: <name>_<k>.png (1024 px on the free plan; Flow's max for the account) + <name>.json
// (prompt, refs, account, media ids); with --n > 1 also <name>_sheet.png for a quick look.
const fs = require('fs');
const os = require('os');
const path = require('path');
const crypto = require('crypto');
const { spawn, execFileSync } = require('child_process');
const { chromium } = require('playwright-core');
const sharp = require('sharp');

const PORT = 9333;
const CDP = `http://127.0.0.1:${PORT}`;
const ROOT = path.join(os.homedir(), '.flow-chrome');
const PROFILES = path.join(ROOT, 'profiles');
const STATE = path.join(ROOT, 'state.json');
const KEYS = path.join(os.homedir(), 'keys', 'flow');
const CHROME = [
  'C:/Program Files/Google/Chrome/Application/chrome.exe',
  'C:/Program Files (x86)/Google/Chrome/Application/chrome.exe',
  path.join(os.homedir(), 'AppData/Local/Google/Chrome/Application/chrome.exe'),
].find(f => fs.existsSync(f));
const HOME_URL = 'https://flow.google.com/?hl=ru';
const LIMIT_HOURS = 20;
const LIMIT_RE = /лимит|limit|quota|квот|исчерпа|закончил|недостаточно|не осталось|попробуйте (позже|завтра)|try again (later|tomorrow)|out of (credits|generations)|run out|upgrade to continue/i;
const ERROR_RE = /не удалось|ошибк|failed|error|something went wrong|нарушает|policy|unsafe|не можем/i;

// ---------- state ----------
function loadState() {
  let s = {};
  try { s = JSON.parse(fs.readFileSync(STATE, 'utf8')); } catch {}
  s.accounts ??= {};
  // accounts known from the synced cookie exports (other machine) but not yet seen here
  try {
    for (const f of fs.readdirSync(KEYS)) {
      if (!f.endsWith('.json')) continue;
      const email = f.slice(0, -5);
      s.accounts[email] ??= { label: email.split('@')[0] };
    }
  } catch {}
  return s;
}
function saveState(s) { fs.mkdirSync(ROOT, { recursive: true }); fs.writeFileSync(STATE, JSON.stringify(s, null, 2)); }
const log = (...a) => console.error('[flow]', ...a);
const sleep = ms => new Promise(r => setTimeout(r, ms));

// ---------- chrome ----------
async function cdpUp() {
  try { const r = await fetch(CDP + '/json/version'); return r.ok; } catch { return false; }
}
async function closeChrome() {
  if (!(await cdpUp())) return;
  try { const b = await chromium.connectOverCDP(CDP); const s = await b.newBrowserCDPSession(); await s.send('Browser.close').catch(() => {}); } catch {}
  for (let i = 0; i < 40 && await cdpUp(); i++) await sleep(250);
  await sleep(800);
}
async function launch(profileDir, url) {
  fs.mkdirSync(profileDir, { recursive: true });
  const args = [
    `--remote-debugging-port=${PORT}`, `--user-data-dir=${profileDir}`,
    '--no-first-run', '--no-default-browser-check',
    '--disable-background-timer-throttling', '--disable-renderer-backgrounding', '--disable-backgrounding-occluded-windows',
    url,
  ];
  spawn(CHROME, args, { detached: true, stdio: 'ignore' }).unref();
  for (let i = 0; i < 60 && !(await cdpUp()); i++) await sleep(250);
  if (!(await cdpUp())) throw new Error('Chrome did not open the debugging port');
}

// Connect to Chrome running the profile of `email` (start / switch / rebuild it as needed).
async function connect(state, email) {
  const acc = state.accounts[email];
  const dir = path.join(PROFILES, acc.label);
  const fresh = !fs.existsSync(dir);
  if (state.running !== email || !(await cdpUp())) {
    await closeChrome();
    log(`starting Chrome for ${email}`);
    await launch(dir, fresh ? 'about:blank' : HOME_URL);
    state.running = email; saveState(state);
  }
  const browser = await chromium.connectOverCDP(CDP);
  const ctx = browser.contexts()[0];
  if (fresh) await importCookies(ctx, email);
  return { browser, ctx };
}

async function exportCookies(ctx, email) {
  const ck = (await ctx.cookies()).filter(c => /google|youtube/.test(c.domain));
  if (!ck.some(c => c.name === 'SID' || c.name === '__Secure-1PSID')) return;
  fs.mkdirSync(KEYS, { recursive: true });
  fs.writeFileSync(path.join(KEYS, email + '.json'), JSON.stringify(ck));
}
async function importCookies(ctx, email) {
  const f = path.join(KEYS, email + '.json');
  if (!fs.existsSync(f)) throw new Error(`no profile and no saved cookies for ${email}; run: node flow.js login`);
  log(`rebuilding the profile of ${email} from ~/keys/flow`);
  await ctx.addCookies(JSON.parse(fs.readFileSync(f, 'utf8')));
}

async function flowPage(ctx) {
  let p = ctx.pages().find(p => p.url().includes('flow.google.com'));
  if (!p) { p = ctx.pages()[0] || await ctx.newPage(); await p.goto(HOME_URL); }
  p.setDefaultTimeout(30000);
  return p;
}
async function signedInEmail(p) {
  const labels = await p.evaluate(() => [...document.querySelectorAll('[aria-label]')].map(e => e.getAttribute('aria-label')));
  for (const l of labels) { const m = l && l.match(/[\w.+-]+@[\w-]+\.[\w.]+/); if (m) return m[0].toLowerCase(); }
  return null;
}

// ---------- accounts ----------
function pickAccount(state, wanted) {
  if (wanted) { if (!state.accounts[wanted]) throw new Error(`unknown account ${wanted}`); return wanted; }
  const ok = e => !(state.accounts[e].limitUntil > Date.now());
  const all = Object.keys(state.accounts);
  if (!all.length) throw new Error('no accounts yet; run: node flow.js login');
  // the primary account (paid plan) always comes first; the others only while it is limited
  if (state.primary && state.accounts[state.primary] && ok(state.primary)) {
    if (state.active !== state.primary) { state.active = state.primary; saveState(state); }
    return state.primary;
  }
  if (state.active && state.accounts[state.active] && ok(state.active)) return state.active;
  const next = all.find(ok);
  if (!next) {
    const soon = Math.min(...all.map(e => state.accounts[e].limitUntil));
    throw new Error(`all accounts hit the limit; the first frees up ${new Date(soon).toLocaleString()} (or: node flow.js reset)`);
  }
  state.active = next; saveState(state);
  return next;
}

async function login(label) {
  const state = loadState();
  label ||= 'acc' + (Object.keys(state.accounts).length + 1);
  const dir = path.join(PROFILES, label);
  await closeChrome();
  await launch(dir, 'https://accounts.google.com/ServiceLogin?continue=' + encodeURIComponent(HOME_URL));
  const browser = await chromium.connectOverCDP(CDP);
  const ctx = browser.contexts()[0];
  console.log('Log in to Google in the Chrome window that just opened (waiting up to 15 min)...');
  for (let i = 0; i < 900; i++) {
    await sleep(1000);
    const p = ctx.pages().find(p => p.url().startsWith('https://flow.google.com'));
    if (!p) {
      // after the password Google may park the tab on a security checkup / recovery page: already
      // signed in by then, so go straight to Flow
      const q = ctx.pages().find(q => /myaccount\.google\.com|gds\.google\.com|accounts\.google\.com\/(speedbump|signin\/v2\/challenge\/selection)/.test(q.url()));
      if (q && i % 5 === 4) await q.goto(HOME_URL).catch(() => {});
      continue;
    }
    const email = await signedInEmail(p).catch(() => null);
    if (!email) { if (/flow\.google\.com\/about/.test(p.url()) && i % 20 === 19) await p.goto(HOME_URL).catch(() => {}); continue; }
    state.accounts[email] = { ...(state.accounts[email] || {}), label };
    state.running = email; state.active ??= email;
    saveState(state);
    await exportCookies(ctx, email);
    console.log(`Logged in: ${email} (profile ${label}). Cookies saved to ~/keys/flow/${email}.json`);
    await browser.close();
    return;
  }
  throw new Error('login timed out');
}

// ---------- Flow UI ----------
// First-run dialogs on a fresh account (welcome / "help improve AI tools" with marketing and research
// checkboxes / tours): click through with the neutral button and leave every checkbox unticked.
async function dismissOnboarding(p) {
  const btn = p.locator('[role=dialog] button, mat-dialog-container button, .cdk-overlay-pane button')
    .filter({ hasText: /^\s*(Далее|Next|Начать|Get started|Понятно|Got it|Продолжить|Continue|Готово|Done|Закрыть|Close)\s*$/ });
  for (let i = 0; i < 6; i++) {
    await p.waitForTimeout(800);
    const b = btn.last();
    if (!(await b.isVisible().catch(() => false))) return;
    log(`first-run dialog: "${(await b.innerText()).trim()}"`);
    await b.click().catch(() => {});
    await p.waitForTimeout(1200);
  }
}

async function openProject(p, state, email) {
  const acc = state.accounts[email];
  await dismissOnboarding(p);
  if (acc.project && p.url().startsWith(acc.project)) return;
  if (acc.project) {
    await p.goto(acc.project + '?hl=ru');
    await p.locator('div.ProseMirror').waitFor({ timeout: 30000 }).catch(() => {});
    if (p.url().startsWith(acc.project)) return;
  }
  await p.goto(HOME_URL);
  await p.waitForTimeout(2500);
  await dismissOnboarding(p);
  if (!(await signedInEmail(p))) throw new Error(`${email} is not signed in to Flow any more; run: node flow.js login ${acc.label}`);
  await p.getByText(/Новый проект|New project/).first().click();
  await p.waitForURL(/\/project\//, { timeout: 30000 });
  acc.project = p.url().replace(/[?#].*$/, '').replace(/\/edit\/.*$/, '');
  saveState(state);
  log(`new Flow project ${acc.project}`);
  await dismissOnboarding(p);
  await p.locator('div.ProseMirror').waitFor();
}

async function clearPrompt(p) {
  for (let i = 0; i < 3; i++) await p.keyboard.press('Escape');
  // some accounts open projects with the "Flow agent" chat on (side panel + prompt bar without the
  // model chip): switch it off to get the plain generation prompt back
  const panelClose = p.locator('flow-agent-panel .header-right button').filter({ has: p.locator('mat-icon:text-is("right_panel_close")') });
  if (await panelClose.isVisible().catch(() => false)) { log('closing the Flow agent panel'); await panelClose.click(); await p.waitForTimeout(1500); }
  const agent = p.locator('button.switch[aria-pressed="true"]').filter({ has: p.locator('mat-icon:text-is("spark")') });
  if (await agent.count()) { log('switching the Flow agent off'); await agent.first().click(); await p.waitForTimeout(1500); }
  const clear = p.locator('button.clear-button'); // "Очистить запрос": drops text and attached references
  if (await clear.isVisible().catch(() => false)) { await clear.click(); await p.waitForTimeout(500); }
  await p.locator('div.ProseMirror').click();
  await p.keyboard.press('Control+A'); await p.keyboard.press('Backspace');
}

async function settingsChip(p) {
  // the chip next to the send button: "<model> <aspect icon> x<n>"
  return p.locator('button').filter({ hasText: /x[1-4]\s*$/ }).last();
}

async function applySettings(p, { model, aspect, n, res }) {
  const chip = await settingsChip(p);
  const text = (await chip.innerText()).replace(/\s+/g, ' ');
  await chip.click(); await p.waitForTimeout(700);
  const img = p.getByText(/^(Изображение|Image)$/).first();
  if (await img.count()) { await img.click(); await p.waitForTimeout(300); }
  // aspect: Flow's own aspect-ratio menu trigger (aria-label "Соотношение сторон: 1:1")
  const ratioBtn = p.locator('button.aspect-ratio-menu-trigger').last();
  const curRatio = async () => ((((await ratioBtn.getAttribute('aria-label').catch(() => '')) || '') + ' ' +
    ((await ratioBtn.innerText().catch(() => '')) || '')).match(/\d{1,2}:\d{1,2}/) || [])[0];
  if (await ratioBtn.count()) {
    if (await curRatio() !== aspect) {
      await ratioBtn.click(); await p.waitForTimeout(600);
      await p.locator('[role=menu] [role=menuitem], [role=menu] button, [role=listbox] [role=option]')
        .filter({ hasText: new RegExp('(^|\\D)' + aspect.replace(':', '\\:') + '(\\D|$)') }).first().click();
      await p.waitForTimeout(500);
    }
    const now = await curRatio();
    if (now !== aspect) throw new Error(`aspect did not apply: wanted ${aspect}, the panel shows ${now}`);
  } else if (aspect !== '1:1') throw new Error('aspect control not found in the settings panel');
  if (!text.includes(model)) {
    const modelBtn = p.locator('button, [role=combobox]').filter({ hasText: /Nano Banana|Imagen|Gemini|GPT|Seedream/ }).last();
    await modelBtn.click(); await p.waitForTimeout(500);
    await p.locator('[role=menu] *, [role=listbox] *, [role=option]').filter({ hasText: model }).last().click();
    await p.waitForTimeout(400);
  }
  // resolution: paid plans show a 1K / 2K switch (free plans have none — 1K only)
  const resBtn = p.locator('flow-toggles[aria-label*="Разрешение"] button[role=radio], flow-toggles[aria-label*="esolution"] button[role=radio]')
    .filter({ hasText: new RegExp(`^\\s*${res}\\s*$`) }).first();
  if (await resBtn.isVisible().catch(() => false)) { await resBtn.click(); await p.waitForTimeout(300); }
  else if (res !== '1K') log(`${res} is not offered on this account (free plan) — getting 1K`);
  await p.getByText(`x${n}`, { exact: true }).last().click(); await p.waitForTimeout(300);
  await p.keyboard.press('Escape'); await p.waitForTimeout(300);
  const after = (await (await settingsChip(p)).innerText()).replace(/\s+/g, ' ');
  if (!after.includes(model) || !after.includes(`x${n}`)) throw new Error(`settings did not apply (chip shows "${after}")`);
}

const chipCount = p => p.locator('flow-ingredient-chip').count();
async function chipsSettled(p, want) {
  for (let i = 0; i < 90; i++) {
    const n = await chipCount(p);
    const busy = await p.locator('flow-ingredient-chip [aria-busy=true]').count();
    if (n >= want && !busy) return true;
    await p.waitForTimeout(1000);
  }
  return false;
}
// "Загрузить" → file chooser. On an account's first upload Flow first asks to confirm the rights to
// the image ("Права на использование этого изображения" → "Принимаю"); accept it and go on.
async function openFileChooser(p) {
  const upload = p.getByText(/^(Загрузить|Upload)$/).last();
  const accept = p.getByRole('button', { name: /^\s*(Принимаю|I agree|Accept)\s*$/ });
  for (let attempt = 0; attempt < 2; attempt++) {
    const fcP = p.waitForEvent('filechooser', { timeout: 20000 }).catch(() => null);
    if (attempt === 0 || !(await accept.isVisible().catch(() => false))) await upload.click();
    const first = await Promise.race([fcP, accept.waitFor({ state: 'visible', timeout: 20000 }).then(() => 'accept').catch(() => null)]);
    if (first && first !== 'accept') return first;
    if (first === 'accept') {
      log('accepting Flow\'s upload-rights notice (once per account)');
      const fcAfter = p.waitForEvent('filechooser', { timeout: 6000 }).catch(() => null);
      await accept.click();
      const fc = await fcAfter;
      if (fc) return fc;
      continue; // the notice did not reopen the chooser: click "Загрузить" again
    }
  }
  throw new Error('the upload file chooser did not open');
}

async function attachRef(p, file, tmpDir) {
  const buf = fs.readFileSync(file);
  const ext = path.extname(file).toLowerCase() || '.png';
  const name = 'ref_' + crypto.createHash('sha1').update(buf).digest('hex').slice(0, 10) + ext;
  const had = await chipCount(p);
  await p.locator('button.add-menu-trigger').click(); await p.waitForTimeout(1200);
  const search = p.getByPlaceholder(/Поиск объектов|Search/).last();
  const option = () => p.getByRole('option').filter({ hasText: name });
  if (await search.count()) { await search.fill(name); await p.waitForTimeout(1500); }
  if (await option().count()) {           // uploaded before: pick it from the library
    await option().first().click();
    for (let i = 0; i < 6 && await chipCount(p) <= had; i++) await p.waitForTimeout(500);
    const add = p.getByText(/Добавить в запрос|Add to prompt/).last();
    if (await chipCount(p) <= had && await add.isVisible().catch(() => false)) await add.click();
  } else {                                // new: upload; Flow attaches it to the prompt by itself
    const up = path.join(tmpDir, name);
    fs.copyFileSync(file, up);
    const fc = await openFileChooser(p);
    await fc.setFiles(up);
    for (let i = 0; i < 90 && await chipCount(p) <= had; i++) {
      await p.waitForTimeout(1000);
      // older behaviour: the row stays in the open menu and has to be added by hand
      if (i > 3 && await option().locator('img').count()) {
        await option().first().click(); await p.waitForTimeout(1500);
        const add = p.getByText(/Добавить в запрос|Add to prompt/).last();
        if (await chipCount(p) <= had && await add.isVisible().catch(() => false)) await add.click();
      }
    }
  }
  if (!(await chipsSettled(p, had + 1))) throw new Error(`reference ${path.basename(file)} did not attach`);
  await p.keyboard.press('Escape').catch(() => {});
}

// The project grid is a virtual scroller, newest first: tiles further down are rendered only when in
// view, so "ids not seen before" is NOT a safe test for new images (old tiles pop into the DOM when
// the grid re-lays out). New results are the tiles ABOVE the tile that was first before submitting.
const scrollGridTop = p => p.evaluate(() => { for (const e of document.querySelectorAll('*')) if (e.scrollTop > 0) e.scrollTop = 0; });
const gridTiles = p => p.evaluate(() => [...document.querySelectorAll('flow-grid-tile-container')].map(t => {
  const img = t.querySelector('img[data-media-id]');
  return { id: img ? img.dataset.mediaId : null, text: t.innerText.trim(), ready: !!img && img.complete && img.naturalWidth > 0 };
}));
const toastTexts = p => p.evaluate(() => [...document.querySelectorAll('[role=alert], mat-snack-bar-container, .mat-mdc-snack-bar-container, [class*=toast]')]
  .map(e => e.innerText.trim()).filter(Boolean));

async function generate(p, prompt, n) {
  await scrollGridTop(p); await p.waitForTimeout(600);
  const anchor = ((await gridTiles(p))[0] || {}).id || null;   // newest tile before this prompt
  const toastsBefore = new Set(await toastTexts(p));
  await p.locator('div.ProseMirror').click();
  await p.keyboard.insertText(prompt.replace(/\s*\n\s*/g, ' '));
  await p.waitForTimeout(400);
  await p.keyboard.press('Enter');
  const t0 = Date.now();
  let fresh = [], fresh_ready = false;
  while (Date.now() - t0 < 300000) {
    await p.waitForTimeout(1500);
    await scrollGridTop(p);
    const list = await gridTiles(p);
    const idx = anchor ? list.findIndex(t => t.id === anchor) : list.length;
    if (idx < 0) continue;                                     // anchor not rendered this instant
    const mine = list.slice(0, idx);
    const texts = [...mine.map(t => t.text), ...(await toastTexts(p)).filter(t => !toastsBefore.has(t))].filter(t => t && !/^\d+\s?%$/.test(t));
    const msg = texts.find(t => LIMIT_RE.test(t)) || texts.find(t => ERROR_RE.test(t) && t.length < 400);
    if (msg) return { error: msg, limit: LIMIT_RE.test(msg) };
    fresh = mine.filter(t => t.id).map(t => t.id);
    fresh_ready = mine.length >= n && mine.every(t => t.id && t.ready && !/\d+\s?%/.test(t.text));
    if (fresh.length >= n && fresh_ready) break;
  }
  if (fresh.length < n || !fresh_ready) return { error: `timed out: ${fresh.length}/${n} images after ${(Date.now() - t0) / 1000}s` };
  fresh = fresh.slice(0, n);
  await p.waitForTimeout(1500); // the tile swaps the blurred preview for the final image
  const urls = await p.evaluate(ids => ids.map(id => document.querySelector(`img[data-media-id="${id}"]`).src.replace(/=[^=/]*$/, '=s0-rp')), fresh);
  return { ids: fresh, urls, seconds: (Date.now() - t0) / 1000 };
}

async function download(p, url) {
  const bytes = await p.evaluate(async u => {
    const r = await fetch(u); if (!r.ok) throw new Error('HTTP ' + r.status);
    return Array.from(new Uint8Array(await r.arrayBuffer()));
  }, url);
  return Buffer.from(bytes);
}

async function sheet(files, out) {
  const T = 512, G = 12;
  const tiles = await Promise.all(files.map(f => sharp(f).resize(T, T, { fit: 'contain', background: '#ffffff' }).png().toBuffer()));
  await sharp({ create: { width: tiles.length * (T + G) + G, height: T + 2 * G, channels: 3, background: '#808080' } })
    .composite(tiles.map((t, i) => ({ input: t, left: G + i * (T + G), top: G }))).png().toFile(out);
}

function slug(s) { return s.toLowerCase().replace(/[^a-z0-9а-яё]+/gi, '_').replace(/^_|_$/g, '').slice(0, 40) || 'image'; }

// ---------- commands ----------
async function cmdGen(prompt, o) {
  const n = Math.max(1, Math.min(4, +o.n || 1));
  const aspect = o.aspect || '1:1';
  const model = o.model || 'Nano Banana 3';
  const res = String(o.res || '1K').toUpperCase();
  if (!['1K', '2K', '4K'].includes(res)) throw new Error('--res is 1K, 2K or 4K');
  const out = path.resolve(o.out || path.join(__dirname, 'out'));
  const name = o.name || slug(prompt);
  const refs = (o.ref || []).map(f => path.resolve(f));
  for (const f of refs) if (!fs.existsSync(f)) throw new Error(`no such reference: ${f}`);
  fs.mkdirSync(out, { recursive: true });
  const tmpDir = fs.mkdtempSync(path.join(os.tmpdir(), 'flowref-'));
  const state = loadState();

  for (let attempt = 0; attempt < 10; attempt++) {
    const email = pickAccount(state, o.account);
    const { browser, ctx } = await connect(state, email);
    try {
      const p = await flowPage(ctx);
      await openProject(p, state, email);
      await clearPrompt(p);
      await applySettings(p, { model, aspect, n, res });
      for (const f of refs) await attachRef(p, f, tmpDir);
      log(`${email}: generating ${n} × ${aspect} ${res} with ${model}${refs.length ? `, ${refs.length} ref(s)` : ''}`);
      const r = await generate(p, prompt, n);
      if (r.error) {
        const shot = path.join(out, `${name}_error.png`);
        await p.screenshot({ path: shot }).catch(() => {});
        if (r.limit && !o.account) {
          state.accounts[email].limitUntil = Date.now() + LIMIT_HOURS * 3600e3;
          state.active = null; saveState(state);
          log(`${email} hit the limit ("${r.error.slice(0, 120)}"); switching account`);
          continue;
        }
        throw new Error(`${r.error}\n(screenshot: ${shot})`);
      }
      const files = [];
      for (let i = 0; i < r.urls.length; i++) {
        const f = path.join(out, n === 1 ? `${name}.png` : `${name}_${i + 1}.png`);
        fs.writeFileSync(f, await download(p, r.urls[i]));
        files.push(f);
      }
      fs.writeFileSync(path.join(out, `${name}.json`), JSON.stringify({
        prompt, refs, model, aspect, account: email, project: state.accounts[email].project,
        mediaIds: r.ids, seconds: r.seconds, date: new Date().toISOString(),
      }, null, 2));
      if (files.length > 1) { const s = path.join(out, `${name}_sheet.png`); await sheet(files, s); console.log(s); }
      if (o.cut) {
        for (const f of [...files]) {
          const c = f.replace(/\.png$/, '_cut.png');
          execFileSync(process.execPath, [path.join(__dirname, '../art/cutout.js'), f, c, '--paper'], { stdio: 'inherit' });
          files.push(c);
        }
      }
      await exportCookies(ctx, email);
      state.accounts[email].lastUsed = new Date().toISOString(); saveState(state);
      for (const f of files) console.log(f);
      // the user checks every result: open it (the sheet when there are several) in the default viewer
      if (!o['no-open']) {
        const show = files.length > 1 ? path.join(out, `${name}_sheet.png`) : files[0];
        spawn('cmd.exe', ['/c', `start "" "${show}"`], { detached: true, stdio: 'ignore', windowsVerbatimArguments: true }).unref();
      }
      return;
    } finally {
      await browser.close().catch(() => {}); // disconnects; Chrome keeps running
      fs.rmSync(tmpDir, { recursive: true, force: true });
    }
  }
}

function parseArgs(argv) {
  const pos = [], o = {};
  for (let i = 0; i < argv.length; i++) {
    const a = argv[i];
    if (!a.startsWith('--')) { pos.push(a); continue; }
    const k = a.slice(2);
    if (k === 'cut' || k === 'no-open') { o[k] = true; continue; }
    const v = argv[++i];
    if (k === 'ref') (o.ref ??= []).push(v); else o[k] = v;
  }
  return { pos, o };
}

(async () => {
  const { pos, o } = parseArgs(process.argv.slice(2));
  const cmd = pos.shift();
  const state = loadState();
  switch (cmd) {
    case 'gen':
      if (!pos[0]) throw new Error('usage: node flow.js gen "<prompt>" [--ref img] [--n 1-4] [--aspect 1:1] [--out dir] [--name base] [--cut]');
      await cmdGen(pos.join(' '), o); break;
    case 'login': await login(pos[0]); break;
    case 'accounts':
      for (const [e, a] of Object.entries(state.accounts)) {
        const lim = a.limitUntil > Date.now() ? `limit until ${new Date(a.limitUntil).toLocaleString()}` : 'ok';
        const here = fs.existsSync(path.join(PROFILES, a.label)) ? 'profile here' : 'from synced cookies';
        console.log(`${e === state.active ? '*' : ' '} ${e}  [${a.label}]${e === state.primary ? ' PRIMARY' : ''}  ${lim}  (${here})${a.lastUsed ? '  last ' + a.lastUsed.slice(0, 16) : ''}`);
      }
      break;
    case 'use':
      if (!state.accounts[pos[0]]) throw new Error('unknown account'); state.active = pos[0]; saveState(state); break;
    case 'primary': // the account always tried first (paid plan); "none" to clear
      if (pos[0] === 'none') delete state.primary;
      else { if (!state.accounts[pos[0]]) throw new Error('unknown account'); state.primary = pos[0]; }
      saveState(state); break;
    case 'reset':
      for (const [e, a] of Object.entries(state.accounts)) if (!pos[0] || e === pos[0]) delete a.limitUntil;
      saveState(state); break;
    case 'shot': {
      const b = await chromium.connectOverCDP(CDP); const p = await flowPage(b.contexts()[0]);
      await p.screenshot({ path: pos[0] || 'flow_shot.png' }); console.log(p.url()); await b.close(); break;
    }
    case 'close': await closeChrome(); delete state.running; saveState(state); break;
    default: console.log(fs.readFileSync(__filename, 'utf8').split('\n').filter(l => l.startsWith('//')).map(l => l.slice(3)).join('\n'));
  }
})().catch(e => { console.error('[flow] ERROR:', e.message); process.exit(1); });
