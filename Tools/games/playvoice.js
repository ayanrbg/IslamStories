// TEMPORARY voice for the simple games (plan §2.16, stage 1): Edge TTS stand-ins for the prompts in
// Assets/Resources/Play/prompts.json → Assets/Resources/Play/voice/<lang>/<key>.mp3. The real voice
// (ElevenLabs, stage 6) is dropped in with the same file names. Praise and «now the dot» come from
// Games/common (Tools/games/voice.js).
//   node Tools/games/playvoice.js [--force]
const fs = require('fs');
const path = require('path');
const BACKEND = process.env.BACKEND || 'E:/Backends/Backend-Islam-Stories';
const { textToSpeech } = require(path.join(BACKEND, 'services/edgeTts'));
const ROOT = path.join(__dirname, '../../Assets/Resources/Play');
const LANGS = { ru: 'ru', kz: 'kz', en: 'en-US' };
const force = process.argv.includes('--force');

(async () => {
  const prompts = JSON.parse(fs.readFileSync(path.join(ROOT, 'prompts.json'), 'utf8'));
  let made = 0, kept = 0;
  for (const [key, texts] of Object.entries(prompts))
    for (const [lang, code] of Object.entries(LANGS)) {
      const file = path.join(ROOT, 'voice', lang, key + '.mp3');
      if (!texts[lang]) continue;
      if (!force && fs.existsSync(file)) { kept++; continue; }
      fs.mkdirSync(path.dirname(file), { recursive: true });
      fs.writeFileSync(file, await textToSpeech(texts[lang], code, 'female'));
      made++;
      console.log(lang, key, '←', texts[lang]);
    }
  console.log(`made ${made}, kept ${kept}`);
})().catch(e => { console.error(e); process.exit(1); });
