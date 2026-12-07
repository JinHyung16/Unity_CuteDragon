// Fx 플립북(_CxR.png)을 pixelfx 이펙트 프레임으로 다시 굽는다. 파일 이름, 크기, 칸 수는 그대로다.
// 사용: node fxbake.mjs <Fx 폴더>

import { readFileSync, writeFileSync, readdirSync, statSync, existsSync } from "node:fs";
import { join } from "node:path";
import { pathToFileURL } from "node:url";

const FX = process.env.PIXELFX || "C:/jinhyeong_project/pixelfx";
const lib = await import(pathToFileURL(`${FX}/tools/lib/fxlib.mjs`).href);
const { encodePNG } = await import(pathToFileURL(`${FX}/tools/lib/png.mjs`).href);

// 위에서부터 먼저 맞는 규칙을 쓴다
const MAP = [
  [/blackfire/, "shadow/shadow-flames"],
  [/rock_spike/, "nature/earth-spike"],
  [/dust|rock_chip/, "explosions/dirt-explosion"],
  [/heal|cooldown_reset|skill_acquire|aura_rise|dragon_aura/, "holy/heal"],
  [/thunder_hammer|bolt_land/, "lightning/thunderclap"],
  [/thunder_bolt/, "lightning/lightning-strike"],
  [/overload_coil|overload/, "lightning/tesla-coil"],
  [/electric|lightning/, "lightning/zap-hit"],
  [/ultimate_big_blast/, "explosions/big-explosion"],
  [/ultimate_gold_dragon/, "holy/holy-pillar"],
  [/breath|flame_jet/, "fire/fire-breath"],
  [/dragon_flame_tip|flame_tongue|flame_swirl|burst_flame|^.*flame_4x4/, "fire/flame-pillar"],
  [/flame/, "fire/flame-pillar"],
  [/fire|ember|bomb/, "explosions/small-explosion"],
  [/frozen_shatter|ice_break|ice_shatter/, "ice/ice-shatter"],
  [/frost_spike/, "ice/ice-spikes"],
  [/frost|ice/, "ice/frost-nova"],
  [/whirlpool|leviathan/, "water/whirlpool"],
  [/waterspout/, "water/geyser"],
  [/water|splash/, "water/splash"],
  [/tornado|wave_band/, "nature/tornado"],
  [/wind|gust/, "impacts/hit-flash"],
  [/petal|leaf|seed/, "nature/leaf-storm"],
  [/slash_mark/, "melee/sword-slash"],
  [/dragon_fang/, "melee/claw-swipe"],
  [/roar_ring/, "scifi/emp-blast"],
  [/shadow_poof|clone|split/, "spawn/poof"],
  [/enemy_death|pearl_erase/, "spawn/shatter-death"],
  [/beam_impact/, "impacts/hit-spark"],
  [/beam_bead/, "projectiles/energy-disc"],
  [/hit_flash|glow|light|star|blue/, "holy/sunburst"],
];

function* walk(dir) {
  for (const n of readdirSync(dir)) {
    const p = join(dir, n);
    if (statSync(p).isDirectory()) yield* walk(p); else yield p;
  }
}

const cache = new Map();
async function framesOf(id) {
  if (!cache.has(id)) {
    const fx = await lib.loadEffect(id), r = lib.renderFrames(fx, { bg: "none" });
    cache.set(id, r);
  }
  return cache.get(id);
}

async function bake(file, id, cols, rows, W, H) {
  const r = await framesOf(id), n = cols * rows, cw = Math.floor(W / cols), ch = Math.floor(H / rows);
  const pick = Array.from({ length: n }, (_, i) => r.frames[Math.round((i * (r.frames.length - 1)) / Math.max(1, n - 1))].clear);
  let x0 = r.w, y0 = r.h, x1 = -1, y1 = -1;
  for (const f of pick) for (let y = 0; y < r.h; y++) for (let x = 0; x < r.w; x++) {
    if (f[(y * r.w + x) * 4 + 3] > 8) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); }
  }
  if (x1 < 0) return false;
  const bw = x1 - x0 + 1, bh = y1 - y0 + 1, s = Math.min((cw - 2) / bw, (ch - 2) / bh);
  const out = new Uint8Array(W * H * 4);
  pick.forEach((f, i) => {
    const ox = (i % cols) * cw + Math.floor((cw - bw * s) / 2), oy = Math.floor(i / cols) * ch + Math.floor((ch - bh * s) / 2);
    const k = s >= 1 ? Math.floor(s) : s, dw = Math.floor(bw * k), dh = Math.floor(bh * k);
    const ox2 = (i % cols) * cw + Math.floor((cw - dw) / 2), oy2 = Math.floor(i / cols) * ch + Math.floor((ch - dh) / 2);
    for (let y = 0; y < dh; y++) for (let x = 0; x < dw; x++) {
      // 확대는 최근접, 축소는 칸 안 평균(알파 가중)
      let R = 0, G = 0, B = 0, A = 0, c = 0;
      const sx0 = x0 + Math.floor(x / k), sy0 = y0 + Math.floor(y / k);
      const span = s >= 1 ? 1 : Math.max(1, Math.ceil(1 / k)), sx = s >= 1 ? sx0 : x0 + Math.floor(x / k), sy = s >= 1 ? sy0 : y0 + Math.floor(y / k);
      for (let dy = 0; dy < span; dy++) for (let dx = 0; dx < span; dx++) {
        const xx = Math.min(r.w - 1, sx + dx), yy = Math.min(r.h - 1, sy + dy), p = (yy * r.w + xx) * 4, a = f[p + 3];
        R += f[p] * a; G += f[p + 1] * a; B += f[p + 2] * a; A += a; c++;
      }
      if (A === 0) continue;
      const o = ((oy2 + y) * W + ox2 + x) * 4;
      out[o] = R / A; out[o + 1] = G / A; out[o + 2] = B / A; out[o + 3] = A / c;
    }
  });
  writeFileSync(file, encodePNG(W, H, out));
  const meta = file + ".meta";
  if (existsSync(meta)) writeFileSync(meta, readFileSync(meta, "utf8").replace(/filterMode: \d/, "filterMode: 0"));
  return true;
}

// PNG 헤더에서 크기만 읽는다
const dims = (f) => { const b = readFileSync(f); return [b.readUInt32BE(16), b.readUInt32BE(20)]; };
let done = 0, skipped = [];
for (const file of walk(process.argv[2])) {
  const m = /^(.*[\/])?([^\/]*)_(\d)x(\d)\.png$/.exec(file);
  if (!m) continue;
  const rule = MAP.find(([re]) => re.test(m[2]));
  if (!rule) { skipped.push(m[2]); continue; }
  const [W, H] = dims(file);
  if (await bake(file, rule[1], +m[3], +m[4], W, H)) done++;
}
console.log(`플립북 ${done}장 굽기 완료`, skipped.length ? `제외: ${skipped.join(", ")}` : "");
