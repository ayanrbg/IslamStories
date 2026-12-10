// Frames from PlayLab.Record (f00000.jpg …, sound.wav if recorded) → an mp4 the user can watch (H.264, yuv420p, plays everywhere).
//   node Tools/games/video.js <frames dir> <out.mp4> [fps=30]
// ffmpeg comes from Tools/art/node_modules/ffmpeg-static (npm install --no-save ffmpeg-static@5 in Tools/art).
const { execFileSync } = require('child_process');
const path = require('path');
const ffmpeg = require(path.join(__dirname, '../art/node_modules/ffmpeg-static'));
const [dir, out, fps = '30'] = process.argv.slice(2);
if (!dir || !out) { console.error('usage: node video.js <frames dir> <out.mp4> [fps]'); process.exit(1); }
const wav = path.join(dir, 'sound.wav');
const audio = require('fs').existsSync(wav) ? ['-i', wav, '-c:a', 'aac', '-b:a', '160k', '-shortest'] : [];
execFileSync(ffmpeg, ['-y', '-loglevel', 'error', '-framerate', fps, '-i', path.join(dir, 'f%05d.jpg'), ...audio,
  '-vf', 'scale=trunc(iw/2)*2:trunc(ih/2)*2', '-c:v', 'libx264', '-preset', 'medium', '-crf', '20', '-pix_fmt', 'yuv420p', '-movflags', '+faststart', out], { stdio: 'inherit' });
console.log('wrote', out);
