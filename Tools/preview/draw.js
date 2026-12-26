// Turns the files from "Preview shots" into PNG pictures:  node Tools/preview/draw.js <folder>
const fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
const root = path.resolve(__dirname, '../..'), dir = path.resolve(process.argv[2]);
const uri = (f, t) => `data:${t};base64,${fs.readFileSync(f).toString('base64')}`;
const find = d => fs.readdirSync(d, { withFileTypes: true }).flatMap(e => e.isDirectory() ? find(path.join(d, e.name)) : e.name.endsWith('.png') ? [path.join(d, e.name)] : []);
const art = {}; find(path.join(root, 'Assets/Sheeko/Art')).forEach(f => { const b = fs.readFileSync(f); art[path.basename(f, '.png')] = { f, w: b.readUInt32BE(16), h: b.readUInt32BE(20) }; });
const names = Object.keys(art), cls = n => 'p' + names.indexOf(n);
const fonts = ['Grandstander-Black', 'Andika-Regular', 'Andika-Bold'].map(n => `@font-face{font-family:"${n}";src:url(${uri(path.join(root, 'Assets/Sheeko/Fonts', n + '.ttf'), 'font/ttf')})}`).join('');
const css = names.map(n => `.${cls(n)}{--u:url(${uri(art[n].f, 'image/png')})}`).join('');
const item = i => {
  const [a, b, c, d, x, y, rx, ry, w, h] = i.at;
  // Unity's y axis points up, the browser's points down
  const box = `position:absolute;left:0;top:0;width:${w}px;height:${h}px;opacity:${i.a};transform-origin:0 0;transform:matrix(${a},${-b},${-c},${d},${x + a * rx + c * (ry + h)},${-(y + b * rx + d * (ry + h))});`;
  if (i.text !== undefined) return `<div style="${box}color:${i.css};font:${i.size}px/${(i.wraps && i.font.startsWith('Andika') ? 1.6 : 1.2) * i.line} '${i.font}';display:flex;align-items:${i.top ? 'flex-start' : 'center'};justify-content:${i.left ? 'flex-start' : i.right ? 'flex-end' : 'center'};text-align:${i.left ? 'left' : i.right ? 'right' : 'center'};white-space:pre">${i.text.replace(/&/g, '&amp;').replace(/</g, '&lt;')}</div>`;
  if (i.lines) return `<svg width="${w}" height="${h}" style="${box}overflow:visible" fill="none" stroke="${i.css}" stroke-linecap="round" stroke-linejoin="round">${i.lines.map(l => `<path stroke-width="${l.w}" d="M${(l.p.length === 1 ? [l.p[0], l.p[0]] : l.p).map(q => q.join(' ')).join('L')}"/>`).join('')}</svg>`;
  if (!i.sprite) return `<div style="${box}background:${i.css}"></div>`;
  if (i.type === 'Sliced') return `<div style="${box}background:${i.css};border-radius:${60 / i.mult}px"></div>`;
  const s = art[i.sprite], fit = i.type === 'Tiled' ? `${s.w / i.mult}px ${s.h / i.mult}px` : i.keep ? 'contain' : '100% 100%', rep = i.type === 'Tiled' ? 'repeat' : 'no-repeat';
  return i.white ? `<div class="${cls(i.sprite)}" style="${box}background:var(--u) center/${fit} ${rep}"></div>`
    : `<div class="${cls(i.sprite)}" style="${box}background:${i.css};-webkit-mask:var(--u) center/${fit} ${rep}"></div>`;
};
(async () => {
  const exe = process.env.CHROME_PATH, b = await chromium.launch(exe ? { executablePath: exe } : {}), p = await b.newPage();
  await p.setContent(`<style>*{margin:0}body{overflow:hidden;background:#000}${fonts}${css}</style><div id="x"></div>${['Grandstander-Black', 'Andika-Regular', 'Andika-Bold'].map(f => `<i style="font-family:'${f}'">a</i>`).join('')}`);
  await p.evaluate(() => document.fonts.ready);
  for (const n of JSON.parse(fs.readFileSync(path.join(dir, 'index.json')))) {
    const s = JSON.parse(fs.readFileSync(path.join(dir, n + '.json')));
    await p.setViewportSize({ width: s.w, height: s.h });
    await p.evaluate(([h, w, t, k]) => { document.getElementById('x').innerHTML = `<div style="position:absolute;left:${w / 2}px;top:${t / 2}px;transform:scale(${k})">${h}</div>`; }, [s.items.map(item).join(''), s.w, s.h, s.k]);
    await p.waitForTimeout(80);
    await p.screenshot({ path: path.join(dir, n + '.jpg'), type: 'jpeg', quality: 85 });
  }
  await b.close();
})();
