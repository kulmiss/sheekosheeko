// Renders every drawing in sprites.js to PNG files under Assets/Sheeko/Art.
// Needs Node 18+ and Playwright:  node Tools/art/render.js
const fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
const root = path.resolve(__dirname, '../..'), out = path.join(root, 'Assets/Sheeko/Art');
const defs = require('./sprites.js');
const font = (n, f) => `@font-face{font-family:${n};src:url(data:font/ttf;base64,${fs.readFileSync(path.join(root, 'Assets/Sheeko/Fonts', f)).toString('base64')})}`;
const jobs = [];
// a drawing from sprites.js: name, symbol id, pixel size, colour used for currentColor
const pic = (dir, name, id, w, h, color) => jobs.push({ file: `${dir}/${name}`, w, h, body: `<svg width="${w}" height="${h}" style="color:${color || '#2a1638'}"><use href="#${id}"/></svg>` });
const raw = (dir, name, vb, w, h, body, css) => jobs.push({ file: `${dir}/${name}`, w, h, body: `<svg width="${w}" height="${h}" viewBox="${vb}" preserveAspectRatio="none" style="${css || ''}">${body}</svg>` });

const words = { bisad:'cat', diin:'tortoise', geel:'camel', geri:'giraffe', libaax:'lion', maroodi:'elephant', ri:'goat', shimbir:'bird',
  hooyo:'mother', aabbe:'father', ayeeyo:'grandma', awoowe:'grandpa', walaal:'sibling', ilmo:'baby',
  biyo:'water', caano:'milk', bariis:'rice', moos:'banana', timir:'dates', malab:'honey', canjeero:'canjeero', ukun:'egg', dayax:'moon',
  khudaar:'carrot', dhagax:'stone', fure:'key', yaxaas:'croc', eey:'dog',
  kalluun:'fish', faras:'horse', hilib:'meat', tufaax:'apple', wiil:'boy', gabar:'girl', daruur:'cloudword', roob:'rain', ubax:'flower', buur:'mountain',
  albaab:'door', kursi:'chair', miis:'table', sariir:'bed', koob:'cup', qaaddo:'spoon', buug:'book',
  madax:'head', il:'eye', dheg:'ear', san:'nose', af:'mouth', ilig:'tooth', gacan:'hand', lug:'leg', cag:'foot', timo:'hair',
  shaati:'shirt', surwaal:'trousers', kabo:'shoes', koofiyad:'hat', guntiino:'guntiino', macawiis:'macawiis', sharabaad:'socks', jaakad:'jacket', goonno:'skirt', ookiyaale:'glasses',
  baabuur:'car', bas:'bus', diyaarad:'plane', doon:'boat', markab:'ship', tareen:'train', baaskiil:'bicycle', mooto:'moto', bajaaj:'bajaj', ambalaas:'ambulance' };
for (const [so, id] of Object.entries(words)) pic('Words', 'word_' + so, 's-' + id, 512, 512);
['kow','laba','saddex','afar','shan','lix','toddoba','siddeed','sagaal','toban'].forEach((so, i) => pic('Words', 'word_' + so, 's-n' + (i + 1), 512, 512));
const colours = { casaan:'#e0263f', buluug:'#2f6fd6', cagaar:'#2f9e58', jaalle:'#ffd21f', oranji:'#ff8420', bunni:'#7d4a2a', madow:'#1c1822', caddaan:'#ffffff', casuus:'#ff7eb6' };
for (const [so, c] of Object.entries(colours)) pic('Words', 'word_' + so, 's-splat', 512, 512, c);

pic('Scene', 'ayeeyo', 's-ayeeyo', 820, 1025);
pic('Scene', 'fire', 's-fire', 512, 512);
pic('Scene', 'drum', 's-drum', 512, 512);
pic('Scene', 'aqal', 's-aqal', 564, 512);
pic('Scene', 'acacia', 's-acacia', 512, 512);
pic('Scene', 'jug', 's-jug', 512, 512);
pic('Scene', 'mat', 's-mat', 512, 512);
pic('Scene', 'lamp', 's-lamp', 512, 512);
pic('Scene', 'basket', 's-basket', 512, 512);
pic('Scene', 'silk', 's-silk', 512, 512);
pic('Scene', 'star', 's-star', 256, 256);
pic('Scene', 'sun', 's-sun', 512, 512);
pic('Scene', 'bigmoon', 's-bigmoon', 768, 768);
pic('Scene', 'pond', 's-pond', 800, 240);
pic('Scene', 'camel_body', 's-camelbody', 512, 512);

const skies = { dusk: ['#43206a 0%,#9a3d7c 38%,#f0695e 62%,#ffb870 78%', '#2a1136', '#4a2150'], night: ['#10143f 0%,#2b307c 50%,#6a55a8 78%', '#141539', '#2b2d68'], day: ['#36b5cf 0%,#9fe0d8 52%,#fff0bd 76%', '#2f7d5b', '#52a86a'] };
for (const [n, [g, sil, sil2]] of Object.entries(skies)) {
  jobs.push({ file: 'Land/sky_' + n, w: 8, h: 512, body: `<div style="width:8px;height:512px;background:linear-gradient(${g})"></div>` });
  raw('Land', 'tree_' + n, '0 0 200 200', 256, 256, '<use href="#s-acacia" width="200" height="200"/>', `--trunk:${sil};--leaf:${sil};--leaf2:${sil2}`);
}
// hills are white and tinted in the app; each file is cropped to the band it fills
const hill = (i, top, d) => raw('Land', 'hill_' + i, `0 ${top} 1280 ${720 - top}`, 1280, 720 - top, `<path d="${d}" fill="#fff"/>`);
hill(1, 330, 'M0 440C120 372 220 350 330 392C420 330 520 352 600 402C740 360 840 330 930 388C1040 336 1160 344 1280 398V720H0Z');
hill(2, 430, 'M0 486C200 430 420 498 640 462C860 430 1080 486 1280 446V720H0Z');
hill(3, 500, 'M0 552C260 502 480 560 760 526C980 500 1140 546 1280 518V720H0Z');
hill(4, 590, 'M0 640C300 590 700 660 1280 604V720H0Z');
raw('Land', 'tuft', '0 0 48 60', 96, 120, '<g stroke="#fff" stroke-width="7" stroke-linecap="round"><path d="M14 56L6 18M24 56V6M34 56L44 18"/></g>');
raw('Land', 'mound', '0 0 100 56', 200, 112, '<path d="M4 56q4-46 46-46t46 46z" fill="#fff"/>');
raw('Land', 'cloud', '0 -10 120 70', 360, 210, '<path d="M20 56c-24 0-24-36 4-36c6-30 54-30 62-6c28-8 44 42 6 42z" fill="#fff"/>');

raw('Ui', 'round', '0 0 128 128', 128, 128, '<rect width="128" height="128" rx="60" fill="#fff"/>');
raw('Ui', 'circle', '0 0 256 256', 256, 256, '<circle cx="128" cy="128" r="126" fill="#fff"/>');
raw('Ui', 'glow', '0 0 256 256', 256, 256, '<defs><radialGradient id="g"><stop offset="0" stop-color="#fff"/><stop offset=".35" stop-color="#fff" stop-opacity=".6"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></radialGradient></defs><circle cx="128" cy="128" r="128" fill="url(#g)"/>');
raw('Ui', 'cloth', '0 0 76 18', 152, 36, [[0,26,'#d8344f'],[26,6,'#ffd06b'],[32,20,'#17767a'],[52,4,'#fff6e6'],[56,4,'#17767a'],[60,10,'#2a1638'],[70,6,'#ffd06b']].map(a => `<rect x="${a[0]}" width="${a[1]}" height="18" fill="${a[2]}"/>`).join(''));
raw('Ui', 'orbit', '0 0 256 256', 256, 256, '<circle cx="128" cy="128" r="116" fill="none" stroke="#fff" stroke-width="16"/>');
['back','next','home','play','sound','mute','again','check','adult','plus','x'].forEach(i => jobs.push({ file: 'Ui/icon_' + i, w: 128, h: 128, body: `<svg width="128" height="128" style="color:#fff"><use href="#i-${i}"/></svg>` }));
jobs.push({ file: 'Icon/app_icon', w: 1024, h: 1024, solid: true, body: `<div style="position:relative;width:1024px;height:1024px;overflow:hidden;background:linear-gradient(#43206a,#9a3d7c 38%,#f0695e 62%,#ffb870 80%)"><svg width="900" height="900" style="position:absolute;left:62px;top:-60px"><use href="#s-bigmoon"/></svg><svg width="1024" height="1024" viewBox="0 0 200 200" style="position:absolute;left:0;top:0"><path d="M0 160Q100 140 200 160V200H0Z" fill="#7a2f66"/></svg><svg width="720" height="720" style="position:absolute;left:142px;top:210px"><use href="#s-camel"/></svg></div>` });

(async () => {
  const exe = process.env.CHROME_PATH, b = await chromium.launch(exe ? { executablePath: exe } : {}), p = await b.newPage();
  await p.setContent(`<style>*{margin:0}body{background:transparent}#x{position:absolute;left:0;top:0}#x>*{display:block}${font('Grandstander', 'Grandstander-Black.ttf')}${font('Andika', 'Andika-Bold.ttf')}</style><svg width="0" height="0" style="position:absolute">${defs}</svg><div id="x"></div><i style="font-family:Grandstander">1</i>`);
  await p.evaluate(() => document.fonts.load('150px Grandstander'));
  await p.addStyleTag({ content: 'body>i{display:none}' });
  for (const j of jobs) {
    await p.setViewportSize({ width: Math.max(j.w, 64), height: j.h });
    await p.evaluate(h => { document.getElementById('x').innerHTML = h; }, j.body);
    const f = path.join(out, j.file + '.png'); fs.mkdirSync(path.dirname(f), { recursive: true });
    await p.screenshot({ path: f, omitBackground: !j.solid, clip: { x: 0, y: 0, width: j.w, height: j.h } });
  }
  await b.close(); console.log(jobs.length + ' pictures');
})();
