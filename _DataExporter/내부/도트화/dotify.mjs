// 캐릭터 파트 PNG 를 도트 + 니케풍 셀 셰이딩으로 다시 굽는다. 파일 이름, 캔버스 크기, 파트 위치는 그대로라 프리팹과 애니메이션은 건드리지 않는다.
// 색 처리와 PNG 쓰기는 pixelfx(C:/jinhyeong_project/pixelfx)의 core/color.js, tools/lib/png.mjs 를 쓴다.
// 사용: node dotify.mjs <캐릭터 폴더> [--src <원본 폴더>]   원본은 쓰지 않고 --src 에서 읽어 폴더에 덮어쓴다.

import { readFileSync, writeFileSync, readdirSync, statSync, existsSync } from "node:fs";
import { inflateSync } from "node:zlib";
import { join, basename, dirname } from "node:path";
import { pathToFileURL } from "node:url";

const FX = process.env.PIXELFX || "C:/jinhyeong_project/pixelfx";
const { rgb, red, green, blue, mix, luma, hex } = await import(pathToFileURL(`${FX}/src/core/color.js`).href);
const { encodePNG } = await import(pathToFileURL(`${FX}/tools/lib/png.mjs`).href);

function decode(buf) {
  let p = 8, w = 0, h = 0; const idat = [];
  while (p < buf.length) {
    const len = buf.readUInt32BE(p), type = buf.toString("ascii", p + 4, p + 8), d = buf.subarray(p + 8, p + 8 + len);
    if (type === "IHDR") { w = d.readUInt32BE(0); h = d.readUInt32BE(4); if (d[8] !== 8 || d[9] !== 6 || d[12] !== 0) throw new Error("RGBA8 비인터레이스만 지원"); }
    if (type === "IDAT") idat.push(d);
    p += 12 + len;
  }
  const raw = inflateSync(Buffer.concat(idat)), stride = w * 4, out = new Uint8Array(stride * h);
  for (let y = 0; y < h; y++) {
    const f = raw[y * (stride + 1)], o = y * stride, s = y * (stride + 1) + 1;
    for (let x = 0; x < stride; x++) {
      const a = x >= 4 ? out[o + x - 4] : 0, b = y ? out[o - stride + x] : 0, c = x >= 4 && y ? out[o - stride + x - 4] : 0;
      let v = raw[s + x];
      if (f === 1) v += a; else if (f === 2) v += b; else if (f === 3) v += (a + b) >> 1;
      else if (f === 4) { const pa = Math.abs(b - c), pb = Math.abs(a - c), pc = Math.abs(a + b - 2 * c); v += pa <= pb && pa <= pc ? a : pb <= pc ? b : c; }
      out[o + x] = v & 255;
    }
  }
  return { w, h, data: out };
}

const lumaOf = (r, g, b) => (0.299 * r + 0.587 * g + 0.114 * b) / 255;

// 한 칸(f x f)을 한 점으로. 외곽선 픽셀이 많으면 외곽선 칸, 아니면 외곽선 뺀 평균색
function toGrid(img, f) {
  const gw = Math.ceil(img.w / f), gh = Math.ceil(img.h / f), cells = new Array(gw * gh).fill(null);
  for (let gy = 0; gy < gh; gy++) for (let gx = 0; gx < gw; gx++) {
    let n = 0, dark = 0, r = 0, g = 0, b = 0, ir = 0;
    for (let y = gy * f; y < Math.min(img.h, gy * f + f); y++) for (let x = gx * f; x < Math.min(img.w, gx * f + f); x++) {
      const i = (y * img.w + x) * 4; n++;
      if (img.data[i + 3] < 128) continue;
      const R = img.data[i], G = img.data[i + 1], B = img.data[i + 2];
      if (lumaOf(R, G, B) < 0.2) dark++; else { r += R; g += G; b += B; ir++; }
    }
    const solid = dark + ir;
    if (solid < n * 0.5) continue;
    cells[gy * gw + gx] = dark >= solid * 0.4 || ir === 0 ? { line: true } : { c: rgb(r / ir, g / ir, b / ir) };
  }
  return { gw, gh, cells };
}

// 중앙값 분할로 k 색
function palette(colors, k) {
  let boxes = [colors.slice()];
  while (boxes.length < k) {
    boxes.sort((a, b) => b.length - a.length);
    const box = boxes.shift();
    if (!box || box.length < 2) { if (box) boxes.push(box); break; }
    const rng = [0, 1, 2].map((ch) => { const v = box.map((c) => [red, green, blue][ch](c)); return Math.max(...v) - Math.min(...v); });
    const ch = rng.indexOf(Math.max(...rng)), f = [red, green, blue][ch];
    box.sort((a, b) => f(a) - f(b));
    const m = box.length >> 1;
    boxes.push(box.slice(0, m), box.slice(m));
  }
  return boxes.filter((b) => b.length).map((b) => rgb(b.reduce((s, c) => s + red(c), 0) / b.length, b.reduce((s, c) => s + green(c), 0) / b.length, b.reduce((s, c) => s + blue(c), 0) / b.length));
}
const dist = (a, b) => (red(a) - red(b)) ** 2 + (green(a) - green(b)) ** 2 + (blue(a) - blue(b)) ** 2;
const nearest = (pal, c) => pal.reduce((best, p) => (dist(p, c) < dist(best, c) ? p : best), pal[0]);

const SHADE_TINT = hex("#3a2a6a"), LIGHT_TINT = hex("#fff4d8"), INK = hex("#160f26");

function shade(grid, pal) {
  const { gw, gh, cells } = grid, has = (x, y) => x >= 0 && y >= 0 && x < gw && y < gh && cells[y * gw + x] !== null;
  const out = new Array(gw * gh).fill(null);
  for (let y = 0; y < gh; y++) for (let x = 0; x < gw; x++) {
    const cell = cells[y * gw + x];
    if (!cell) continue;
    if (cell.line) { out[y * gw + x] = null; continue; }
    let c = nearest(pal, cell.c);
    const upLeft = !has(x - 1, y - 1) || !has(x, y - 1) || !has(x - 1, y);
    const upLeft2 = !has(x - 2, y - 2) || !has(x - 2, y) || !has(x, y - 2);
    const downRight = !has(x + 1, y + 1) || !has(x + 1, y);
    const downRight2 = !has(x + 2, y + 2) || !has(x, y + 2);
    // 셀 셰이딩: 오른쪽 아래는 차갑게 한 단 어둡게, 왼쪽 위 가장자리는 따뜻하게 밝게, 안쪽 위쪽엔 광택 한 줄
    if (downRight) c = mix(c, SHADE_TINT, 0.38);
    else if (downRight2 && (x + y) % 2 === 0) c = mix(c, SHADE_TINT, 0.2);
    else if (upLeft) c = mix(c, LIGHT_TINT, 0.34);
    else if (upLeft2 && luma(c) > 0.45) c = mix(c, LIGHT_TINT, 0.16);
    out[y * gw + x] = c;
  }
  // 외곽선 칸은 이웃 안쪽 색을 어둡게 가져와 색 있는 외곽선으로
  for (let y = 0; y < gh; y++) for (let x = 0; x < gw; x++) {
    const cell = cells[y * gw + x];
    if (!cell || !cell.line) continue;
    let sr = 0, sg = 0, sb = 0, n = 0;
    for (let dy = -2; dy <= 2; dy++) for (let dx = -2; dx <= 2; dx++) {
      const v = out[(y + dy) * gw + x + dx];
      if (has(x + dx, y + dy) && v !== null && v !== undefined) { sr += red(v); sg += green(v); sb += blue(v); n++; }
    }
    out[y * gw + x] = n ? mix(rgb((sr / n) * 0.28, (sg / n) * 0.28, (sb / n) * 0.28), INK, 0.45) : INK;
  }
  return out;
}

function render(img, f, grid, cells) {
  const out = new Uint8Array(img.w * img.h * 4);
  for (let y = 0; y < img.h; y++) for (let x = 0; x < img.w; x++) {
    const c = cells[Math.floor(y / f) * grid.gw + Math.floor(x / f)];
    if (c === null || c === undefined) continue;
    const i = (y * img.w + x) * 4;
    out[i] = red(c); out[i + 1] = green(c); out[i + 2] = blue(c); out[i + 3] = 255;
  }
  return out;
}

const factorOf = (w, h) => (w >= 512 ? 8 : Math.max(2, Math.round(Math.max(w, h) / 64)));

function dotifyGroup(files, srcOf, dstOf) {
  const imgs = files.map((f) => ({ f, img: decode(readFileSync(srcOf(f))) }));
  const grids = imgs.map(({ img }) => { const k = factorOf(img.w, img.h); return { k, grid: toGrid(img, k) }; });
  const colors = grids.flatMap(({ grid }) => grid.cells.filter((c) => c && !c.line).map((c) => c.c));
  const pal = colors.length ? palette(colors, 14) : [];
  imgs.forEach(({ f, img }, i) => {
    const { k, grid } = grids[i];
    writeFileSync(dstOf(f), encodePNG(img.w, img.h, render(img, k, grid, shade(grid, pal))));
    // 점 필터로 임포트해야 도트가 흐려지지 않는다
    const meta = dstOf(f) + ".meta";
    if (existsSync(meta)) writeFileSync(meta, readFileSync(meta, "utf8").replace(/filterMode: \d/, "filterMode: 0"));
  });
}

const args = process.argv.slice(2);
const root = args[0], srcRoot = args.includes("--src") ? args[args.indexOf("--src") + 1] : root;
const pngsIn = (dir) => readdirSync(dir).filter((n) => n.toLowerCase().endsWith(".png"));
let count = 0;
for (const dir of readdirSync(root)) {
  const full = join(root, dir);
  if (!statSync(full).isDirectory() || dir === "Animations") continue;
  // 캐릭터 폴더 하나가 한 팔레트 묶음. Spirit 은 하위 폴더 하나씩
  const groups = dir === "Spirit"
    ? readdirSync(full).filter((n) => statSync(join(full, n)).isDirectory()).map((n) => join(dir, n))
    : [dir];
  for (const g of groups) {
    const files = pngsIn(join(srcRoot, g));
    if (!files.length) continue;
    dotifyGroup(files, (f) => join(srcRoot, g, f), (f) => join(root, g, f));
    count += files.length;
  }
  if (dir === "Spirit") for (const f of pngsIn(full)) { dotifyGroup([f], (x) => join(srcRoot, dir, x), (x) => join(root, dir, x)); count++; }
}
console.log(`도트화 ${count}장`);
