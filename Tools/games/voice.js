// TEMPORARY voice for the bundled word games: Edge TTS, the same synthesis the lesson
// narration uses (Backend-Islam-Stories/services/edgeTts.js). Stand-ins until real
// recordings — a native speaker for the Arabic words, children's voices for the prompts
// (plan §2.7, §2.9). Dropping recorded mp3s with the same names in replaces them: the app
// only looks at the file names.
//
//   node voice.js [game ...] [--force]        default: every game in Assets/Resources/Games
//
// Writes:
//   Games/common/voice/<lang>/<key>.mp3      prompts of Games/common/prompts.json
//   Games/<game>/voice/ar/<item>.mp3         the Arabic word; hint_<item>.mp3 — its first sound
//   LessonVoice/<lang>/<key>.mp3             the player's shared phrases (praise, «try again»…)
//   Games/<game>/voice/<lang>/find_<item>.mp3, meet_<item>.mp3, fact_<item>.mp3
//   Games/<game>/voice/<lang>/<key>.mp3      the game's own prompts (game.json "prompts")
//   Games/<game>/voice/ar/<word>.mp3         a letter game's words (game.json "words")
// Existing files are kept unless --force.
const fs = require('fs');
const path = require('path');

const BACKEND = process.env.BACKEND || 'E:/Backends/Backend-Islam-Stories';
const { textToSpeech } = require(path.join(BACKEND, 'services/edgeTts'));

const ROOT = path.join(__dirname, '../../Assets/Resources/Games');
const LANGS = { ru: 'ru', kz: 'kz', en: 'en-US' }; // game language → backend TTS code
const force = process.argv.includes('--force');
const only = process.argv.slice(2).filter(a => !a.startsWith('--'));

let made = 0, kept = 0;

// Resources/LessonVoice/<lang>/<key> — see LessonVoice in LessonPlayerMedia.cs.
const PLAYER = {
  correct: { ru: 'Машаллах, правильно!', kz: 'Машаллаһ, дұрыс!', en: "MashaAllah, that's right!" },
  try_again: { ru: 'Попробуй ещё!', kz: 'Тағы байқап көр!', en: 'Try again!' },
  listen_yourself: { ru: 'Послушай себя!', kz: 'Өзіңді тыңда!', en: 'Listen to yourself!' },
  say_with_friend: { ru: 'Скажи вместе с другом!', kz: 'Досыңмен бірге айт!', en: 'Say it with your friend!' },
  reward: { ru: 'Машаллах! Ты молодец!', kz: 'Машаллаһ! Жарайсың!', en: 'MashaAllah! Well done!' },
};

async function say(file, text, lang) {
  if (!text) return;
  if (!force && fs.existsSync(file)) { kept++; return; }
  fs.mkdirSync(path.dirname(file), { recursive: true });
  const mp3 = await textToSpeech(text, lang, 'female');
  fs.writeFileSync(file, mp3);
  made++;
  console.log(path.relative(ROOT, file), '←', text);
}

async function main() {
  const prompts = JSON.parse(fs.readFileSync(path.join(ROOT, 'common/prompts.json'), 'utf8'));
  for (const [key, texts] of Object.entries(prompts))
    for (const [lang, code] of Object.entries(LANGS))
      await say(path.join(ROOT, 'common/voice', lang, key + '.mp3'), texts[lang], code);

  // Phrases the lesson player plays in lessons and games alike (LessonVoice.PlayBundled).
  const bundled = path.join(ROOT, '../LessonVoice');
  for (const [key, texts] of Object.entries(PLAYER))
    for (const [lang, code] of Object.entries(LANGS))
      await say(path.join(bundled, lang, key + '.mp3'), texts[lang], code);

  const games = fs.readdirSync(ROOT).filter(d => fs.existsSync(path.join(ROOT, d, 'game.json')));
  for (const id of games) {
    if (only.length && !only.includes(id)) continue;
    const game = JSON.parse(fs.readFileSync(path.join(ROOT, id, 'game.json'), 'utf8'));
    const dir = path.join(ROOT, id, 'voice');
    // The game's own wording of shared prompts («Какую букву будем учить?»).
    for (const [key, texts] of Object.entries(game.prompts || {}))
      for (const [lang, code] of Object.entries(LANGS))
        await say(path.join(dir, lang, key + '.mp3'), texts[lang], code);
    // A letter game's words on its letters: only the Arabic word.
    for (const w of game.words || []) await say(path.join(dir, 'ar', w.id + '.mp3'), w.ar, 'ar');
    for (const item of game.items) {
      await say(path.join(dir, 'ar', item.id + '.mp3'), item.ar, 'ar');
      // The first sound, for the recall hint (plan §2.13).
      await say(path.join(dir, 'ar', 'hint_' + item.id + '.mp3'), item.hint, 'ar');
      for (const [lang, code] of Object.entries(LANGS)) {
        await say(path.join(dir, lang, 'find_' + item.id + '.mp3'), item.find?.[lang], code);
        await say(path.join(dir, lang, 'meet_' + item.id + '.mp3'), item.meet?.[lang], code);
        await say(path.join(dir, lang, 'fact_' + item.id + '.mp3'), item.fact?.[lang], code);
      }
    }
  }
  console.log(`made ${made}, kept ${kept}`);
}

main().catch(e => { console.error(e); process.exit(1); });
