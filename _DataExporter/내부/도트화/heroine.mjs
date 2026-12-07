// 엘피스 전신 일러스트(*_illust.png, *_illust_ui_upperbody.png)를 도트로 처음부터 그린다. 128x128 칸, 한 칸 8px.
// 몸선은 중심선(S자 콘트라포스토)과 폭 곡선으로 만든다: 어깨는 한쪽, 골반은 반대쪽으로 밀고 허리를 가장 좁게.
// 체형 어른은 허리 잘록함과 골반 곡선을 살리고, 학생과 아이는 같은 틀에서 비율을 줄이고 포즈만 다르게 한다.
// 색 계산과 PNG 쓰기는 pixelfx(C:/jinhyeong_project/pixelfx) 것을 쓴다.
// 사용: node heroine.mjs <Characters 폴더>

import { writeFileSync, readFileSync, existsSync } from "node:fs";
import { join } from "node:path";
import { pathToFileURL } from "node:url";

const FX = process.env.PIXELFX || "C:/jinhyeong_project/pixelfx";
const { rgb, red, green, blue, mix, hex, luma } = await import(pathToFileURL(`${FX}/src/core/color.js`).href);
const { encodePNG } = await import(pathToFileURL(`${FX}/tools/lib/png.mjs`).href);

const G = 128, CELL = 8;

const HEROES = {
  Aster: { b: "adult", skin: "#f8e0d4", hair: "#eab98c", c1: "#f08fa4", c2: "#f8eed2", c3: "#8a8a48", wing: "#f4829c", wing2: "#8a9a4a", horn: "#7c7c3a", eye: "#e8a030", pose: "bloom" },
  Glacia: { b: "adult", skin: "#f4e4e6", hair: "#c4e6ff", c1: "#58acea", c2: "#eef8ff", c3: "#2f6fb0", wing: "#86ccf4", wing2: "#3f84c8", horn: "#d4ecff", eye: "#3d98d8", pose: "cool" },
  Celeste: { b: "adult", skin: "#f6e0d8", hair: "#7c5cca", c1: "#4a3a9c", c2: "#2cbab2", c3: "#231a5c", wing: "#34c4c0", wing2: "#4a3a9c", horn: "#dccaff", eye: "#28cfc4", pose: "sway" },
  Hazel: { b: "adult", skin: "#e8c4a4", hair: "#7a4a2a", c1: "#8e5c34", c2: "#dcb47c", c3: "#4a2c18", wing: "#b07440", wing2: "#5e3a1e", horn: "#2c1c10", eye: "#e09a30", pose: "hip" },
  Daisy: { b: "teen", skin: "#fbe4d6", hair: "#f6da4c", c1: "#f6c234", c2: "#fffaf0", c3: "#c88a1c", wing: "#ffe272", wing2: "#d89a24", horn: "#c89020", eye: "#e8a020", pose: "cheer" },
  Scarlett: { b: "teen", skin: "#f8dcd0", hair: "#d23434", c1: "#c42a2a", c2: "#3c1a1a", c3: "#7a1414", wing: "#e44646", wing2: "#7a1414", horn: "#2c1010", eye: "#ff8830", pose: "fist" },
  Sylvia: { b: "teen", skin: "#f8e2d2", hair: "#4eac66", c1: "#2f8a52", c2: "#f4ecd0", c3: "#1c5a34", wing: "#72ca84", wing2: "#2f8a52", horn: "#bca464", eye: "#76d676", pose: "shy" },
  Aurelia: { b: "teen", skin: "#fae2d0", hair: "#f2d474", c1: "#eab834", c2: "#fffaf0", c3: "#a87814", wing: "#ffe484", wing2: "#d8a02c", horn: "#fff2b8", eye: "#f2aa30", pose: "cheer" },
  Ginger: { b: "child", skin: "#fce6d8", hair: "#f4e262", c1: "#f2d444", c2: "#7442c4", c3: "#a07a14", wing: "#9462e4", wing2: "#5a2ea4", horn: "#fff064", eye: "#a462f4", pose: "jump" },
};

// 체형 틀. 높이는 칸 단위. 어른 8등신 곡선, 학생은 줄이고 곡선을 낮추고, 아이는 머리를 크게
const BUILD = {
  adult: { top: 8, head: [6.6, 7.6], shoulder: 10.4, bust: 9.6, waist: 4.8, hip: 13.4, thigh: 6.4, sway: 7.5, lean: 4, feet: 113 },
  teen: { top: 14, head: [7.6, 8.4], shoulder: 9.6, bust: 8.4, waist: 6.6, hip: 9.4, thigh: 5.2, sway: 3, lean: 1.6, feet: 111 },
  child: { top: 34, head: [10.2, 10.4], shoulder: 7.4, bust: 7, waist: 6.4, hip: 7.4, thigh: 4.2, sway: 1.5, lean: 0.8, feet: 111 },
};

const lerp = (a, b, t) => a + (b - a) * t;
const sm = (t) => t * t * (3 - 2 * t);
// 제어점 [y, v] 사이를 부드럽게 보간
function curve(pts) {
  return (y) => {
    if (y <= pts[0][0]) return pts[0][1];
    for (let i = 1; i < pts.length; i++) if (y <= pts[i][0]) return lerp(pts[i - 1][1], pts[i][1], sm((y - pts[i - 1][0]) / (pts[i][0] - pts[i - 1][0])));
    return pts[pts.length - 1][1];
  };
}
// Catmull-Rom 으로 점들을 촘촘히
function spline(P, n = 14) {
  const out = [];
  for (let i = 0; i < P.length - 1; i++) {
    const p0 = P[Math.max(0, i - 1)], p1 = P[i], p2 = P[i + 1], p3 = P[Math.min(P.length - 1, i + 2)];
    for (let k = 0; k < n; k++) {
      const t = k / n, t2 = t * t, t3 = t2 * t;
      out.push([0, 1].map((d) => 0.5 * (2 * p1[d] + (-p0[d] + p2[d]) * t + (2 * p0[d] - 5 * p1[d] + 4 * p2[d] - p3[d]) * t2 + (-p0[d] + 3 * p1[d] - 3 * p2[d] + p3[d]) * t3)));
    }
  }
  out.push(P[P.length - 1]);
  return out;
}

class Canvas {
  constructor() { this.id = new Uint8Array(G * G); this.col = new Array(G * G).fill(0); this.kind = new Array(G * G).fill(""); this.z = 0; this.zs = {}; }
  put(x, y, color, kind) {
    x = Math.round(x); y = Math.round(y);
    if (x < 0 || y < 0 || x >= G || y >= G) return;
    const i = y * G + x; this.id[i] = this.z; this.col[i] = color; this.kind[i] = kind;
  }
  layer(kind) { this.z++; this.zs[this.z] = kind; return this.z; }
  disc(cx, cy, rx, ry, color, kind) {
    for (let y = Math.floor(cy - ry); y <= Math.ceil(cy + ry); y++) for (let x = Math.floor(cx - rx); x <= Math.ceil(cx + rx); x++)
      if (((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1) this.put(x, y, color, kind);
  }
  // 점들을 이어 반지름이 변하는 굵은 선
  stroke(P, R, color, kind, n = 14) {
    const pts = spline(P, n), rs = spline(R.map((r, i) => [i, r]), n);
    pts.forEach((p, i) => { const r = rs[Math.min(i, rs.length - 1)][1]; this.disc(p[0], p[1], r, r, color, kind); });
  }
  poly(P, color, kind) {
    let minY = Infinity, maxY = -Infinity;
    for (const p of P) { minY = Math.min(minY, p[1]); maxY = Math.max(maxY, p[1]); }
    for (let y = Math.floor(minY); y <= Math.ceil(maxY); y++) {
      const xs = [];
      for (let i = 0; i < P.length; i++) {
        const a = P[i], b = P[(i + 1) % P.length];
        if ((a[1] <= y + 0.5) !== (b[1] <= y + 0.5)) xs.push(a[0] + ((y + 0.5 - a[1]) / (b[1] - a[1])) * (b[0] - a[0]));
      }
      xs.sort((u, v) => u - v);
      for (let k = 0; k + 1 < xs.length; k += 2) for (let x = Math.round(xs[k]); x <= Math.round(xs[k + 1]) - 1; x++) this.put(x, y, color, kind);
    }
  }
}

const SHADE = hex("#3a2a6a"), LIGHT = hex("#fff4dc"), INK = hex("#160f26");

function draw(name, h) {
  const B = BUILD[h.b], c = new Canvas(), P = (k) => hex(h[k]);
  const skin = P("skin"), hair = P("hair"), c1 = P("c1"), c2 = P("c2"), c3 = P("c3"), wing = P("wing"), wing2 = P("wing2"), horn = P("horn"), eye = P("eye");
  const adult = h.b === "adult", k = h.b === "child" ? 0.66 : h.b === "teen" ? 0.9 : 1;
  const foot = B.feet, top = B.top, hr = B.head;
  const Y = (v) => foot - (foot - v) * k; // 키 축소는 발 기준
  // 몸 높이 기준점(어른 기준을 키 비율로)
  const yChin = Y(23), yHeadC = h.b === "child" ? top + hr[1] : Y(adult ? 14 : 15.5);
  const yNeck = h.b === "child" ? yHeadC + hr[1] + 1 : Y(adult ? 22.5 : 25), yShoulder = yNeck + 4 * (h.b === "child" ? 0.8 : 1.0);
  const yBust = yShoulder + 8 * k, yWaist = h.b === "child" ? yShoulder + 11 : Y(adult ? 42 : 47), yHip = h.b === "child" ? yWaist + 8 : Y(adult ? 52.5 : 58), yCrotch = yHip + 7 * k;
  const yKnee = lerp(yCrotch, foot - 3, 0.5), yAnkle = foot - 4;
  // 중심선: 머리는 한쪽으로 살짝 기울고, 어깨와 골반이 반대로 밀리는 S자
  const sw = B.sway, ln = B.lean;
  const cx = curve([[yHeadC - hr[1], 64 + ln * 0.6], [yShoulder, 64 - ln], [yWaist, 64 + ln * 0.3], [yHip, 64 + sw], [yCrotch, 64 + sw * 0.8], [foot, 64 + sw * 0.2]]);
  const hw = curve([[yNeck - 1, 3.4], [yShoulder, B.shoulder], [yBust, B.bust], [yWaist, B.waist], [yHip, B.hip], [yCrotch, B.hip - 1.5]]);

  // 1 날개(맨 뒤): 어깨에서 뻗어 위로 휘고 아랫단은 물결. 몸이 기운 쪽 날개를 더 크게 펴서 비대칭 여백
  const wingSpan = adult ? 1.0 : h.b === "teen" ? 0.85 : 0.7;
  for (const side of [-1, 1]) {
    const big = side === -1 ? 1.08 : 0.88, sx = cx(yShoulder) + side * 6, sy = yShoulder - 1;
    const tipX = sx + side * 34 * big * wingSpan, tipY = sy - 26 * big * wingSpan, midX = sx + side * 38 * big * wingSpan, midY = sy + 4 * wingSpan;
    c.layer("wing");
    c.poly([[sx, sy], [sx + side * 10, sy - 14 * wingSpan], [tipX, tipY], [midX, midY - 6], [midX - side * 5, midY + 6],
      [sx + side * 26 * wingSpan * big, sy + 17 * wingSpan], [sx + side * 18 * wingSpan * big, sy + 9], [sx + side * 14 * wingSpan, sy + 20 * wingSpan], [sx + side * 4, sy + 8]], wing, "wing");
    c.layer("wing2");
    c.stroke([[sx, sy], [sx + side * 14 * wingSpan, sy - 12 * wingSpan], [tipX, tipY]], [1.3, 1, 0.8], wing2, "wing2", 10);
    c.stroke([[sx + side * 6, sy - 6 * wingSpan], [midX - side * 3, midY - 5]], [0.9, 0.7], wing2, "wing2", 8);
  }

  // 2 꼬리: 골반 뒤에서 몸 반대쪽으로 S자로 흘러 여백을 채운다
  const tailSide = h.pose === "hip" || h.pose === "bloom" ? 1 : 1;
  const tx = cx(yHip) + 4;
  c.layer("tail");
  const tailLen = adult ? 1 : 0.8;
  c.stroke([[tx, yHip - 2], [tx + 12 * tailSide, yHip + 3], [tx + 22 * tailSide, yHip + 17 * tailLen], [tx + 30 * tailSide, yHip + 32 * tailLen], [tx + 26 * tailSide, yHip + 44 * tailLen], [tx + 15 * tailSide, yHip + 46 * tailLen], [tx + 12 * tailSide, yHip + 38 * tailLen]],
    [4.6, 4, 3.4, 2.6, 2, 1.6, 1.2], c1, "tail");
  c.layer("tail2");
  c.stroke([[tx + 14 * tailSide, yHip + 45 * tailLen], [tx + 10 * tailSide, yHip + 36 * tailLen]], [2.8, 2.2], c2, "tail2", 6); // 꼬리 끝 장식

  // 3 뒷머리: 한쪽으로 바람에 날리는 긴 머리가 허리 곡선 옆을 따라 흐른다
  c.layer("hairBack");
  const hx = cx(yHeadC), hl = adult ? 1 : h.b === "teen" ? 0.8 : 0.5;
  const hairBackPts = [[hx - 1, yHeadC - 4], [hx - 9, yHeadC + 3], [hx - 13 - ln, yShoulder + 6], [hx - 14, yWaist - 2 + 8 * hl], [hx - 10 + sw * 0.3, lerp(yWaist, yHip, 0.8) + 6 * hl], [hx - 12, yHip + 14 * hl]];
  c.stroke(hairBackPts, [8, 8.4, 7.6, 6.2, 4.4, 2.2], hair, "hairBack");
  c.stroke([[hx + 3, yHeadC], [hx + 10, yShoulder + 1], [hx + 12 + sw * 0.2, yBust + 8], [hx + 10, yWaist - 2]], [5.4, 4.8, 3.4, 1.6], hair, "hairBack");

  // 4 다리: 몸무게 받는 다리는 곧게, 다른 다리는 무릎을 굽혀 발끝을 교차. 허벅지가 도톰하고 종아리로 갸름하게
  const hipX = cx(yHip), thigh = B.thigh * (adult ? 1 : 1);
  const poseBend = h.pose === "hip" ? 9 : h.pose === "bloom" ? 7 : h.pose === "cool" ? 5 : h.pose === "sway" ? 8 : 3;
  c.layer("legBack");
  c.stroke([[hipX + 4, yHip + 2], [hipX + 4 + poseBend, yKnee], [hipX + 7 + poseBend * 0.4, yAnkle - 4], [hipX + 8, foot - 2]], [thigh, thigh * 0.62, thigh * 0.52, thigh * 0.34], skin, "skin");
  c.layer("legFront");
  c.stroke([[hipX - 4, yHip + 2], [hipX - 5 - poseBend * 0.2, yKnee], [hipX - 6, yAnkle - 4], [hipX - 6, foot - 2]], [thigh * 1.04, thigh * 0.64, thigh * 0.5, thigh * 0.32], skin, "skin");
  // 스타킹: 허벅지 윗단을 남기고 위로 덮는다(절대영역)
  if (adult || h.b === "teen") {
    const stock = mix(mix(c3, hex("#101020"), 0.3), skin, 0.25);
    c.layer("stock");
    c.stroke([[hipX - 4, yKnee - 9], [hipX - 5 - poseBend * 0.2, yKnee + 2], [hipX - 6, yAnkle - 4], [hipX - 6, foot - 4]], [thigh * 0.66, thigh * 0.62, thigh * 0.5, thigh * 0.33], stock, "stock");
    c.stroke([[hipX + 4 + poseBend * 0.7, yKnee - 9], [hipX + 4 + poseBend, yKnee + 2], [hipX + 7 + poseBend * 0.4, yAnkle - 4], [hipX + 8, foot - 4]], [thigh * 0.62, thigh * 0.6, thigh * 0.5, thigh * 0.33], stock, "stock");
  }
  // 발/굽
  c.layer("shoe");
  c.disc(hipX - 6, foot, 3.4, 1.8, c3, "shoe");
  c.disc(hipX + 8.5, foot, 3.4, 1.8, c3, "shoe");

  // 5 몸통: 폭 곡선(어깨 -> 가슴 -> 잘록한 허리 -> 골반)으로 채운 뒤 의상 색 분리
  c.layer("torsoSkin");
  const yTop = yNeck, yBot = yHip + 5 * k;
  for (let y = Math.round(yTop); y <= Math.round(yBot); y++) {
    const w = hw(y), x0 = cx(y) - w, x1 = cx(y) + w;
    for (let x = Math.round(x0); x <= Math.round(x1); x++) c.put(x, y, skin, "skin");
  }
  // 목선
  c.disc(cx(yNeck - 1), yNeck - 1, 3, 3.4, skin, "skin");
  // 상의: 어른은 가슴 아래~허리까지 몸에 붙는 보디, 학생과 아이는 단정하게 가슴 윗선까지 덮는다
  c.layer("top");
  const topStart = adult ? yShoulder + 3 : yNeck + 2;
  for (let y = Math.round(topStart); y <= Math.round(yHip - 1); y++) {
    const w = hw(y);
    // 어른은 어깨선 끈과 가슴 위 드러난 선: 윗선을 V자로
    const neck = adult ? Math.max(0, 6 - (y - topStart) * 1.1) : 0;
    for (let x = Math.round(cx(y) - w); x <= Math.round(cx(y) + w); x++) {
      if (adult && Math.abs(x - cx(y)) < neck) continue;
      c.put(x, y, c1, "cloth");
    }
  }
  // 허리 코르셋/허리끈: 허리선을 눈에 띄게 하는 대비색 띠
  c.layer("belt");
  for (let y = Math.round(yWaist - 1.2); y <= Math.round(yWaist + 1.4); y++) {
    const w = hw(y) + 0.4;
    for (let x = Math.round(cx(y) - w); x <= Math.round(cx(y) + w); x++) c.put(x, y, c2, "trim");
  }
  // 가슴 아래 라인 하이라이트 띠(어른): 곡선을 도드라지게 보조선
  if (adult) {
    c.layer("trim");
    for (const side of [-1, 1]) c.stroke([[cx(yBust) + side * 1.5, yBust + 3.4], [cx(yBust) + side * 5, yBust + 4.4], [cx(yBust) + side * 9, yBust + 2.6]], [0.5, 0.5, 0.5], c2, "trim", 6);
  }
  // 치마: 골반에서 퍼지는 곡선. 한쪽은 바람에 들려 허벅지와 대비를 만든다
  c.layer("skirt");
  const skW = hw(yHip) + (adult ? 3 : 4), skLen = (adult ? 8 : h.b === "teen" ? 13 : 12) * k;
  const skirt = [];
  for (let t = 0; t <= 1.001; t += 0.1) skirt.push([cx(yHip - 1) - lerp(hw(yHip - 1), skW, sm(t)), lerp(yHip - 1, yHip + skLen, t)]);
  for (let i = 0; i <= 8; i++) { const t = i / 8; skirt.push([cx(yHip) - skW + 2 * skW * t, yHip + skLen + (i % 2 ? 2.2 : 0) + Math.sin(t * Math.PI) * 1.2 - (t > 0.6 ? (t - 0.6) * 7 : 0)]); }
  for (let t = 1; t >= -0.001; t -= 0.1) skirt.push([cx(yHip - 1) + lerp(hw(yHip - 1), skW, sm(t)) + (t > 0.5 ? 1.5 : 0), lerp(yHip - 1, yHip + skLen - ((1 - t) < 0.5 ? 4 : 0) * 0, t < 0.001 ? 0 : t) * 0 + lerp(yHip - 1, yHip + skLen - 3, t)]);
  c.poly(skirt, c1, "cloth");
  c.layer("skirtTrim");
  c.stroke([[cx(yHip) - skW + 1, yHip + skLen + 0.5], [cx(yHip) - skW * 0.3, yHip + skLen + 2], [cx(yHip) + skW * 0.3, yHip + skLen + 0.5], [cx(yHip) + skW - 1, yHip + skLen - 2]], [0.7, 0.7, 0.7, 0.7], c2, "trim", 6);

  // 6 팔: 포즈마다 다르게. 한 손은 허리/골반 여백 만들기, 다른 손은 바깥으로 곡선
  const sL = [cx(yShoulder) - hw(yShoulder) + 1, yShoulder + 1], sR = [cx(yShoulder) + hw(yShoulder) - 1, yShoulder + 1];
  const arm = (a, b, d, color, r) => c.stroke([a, b, d], [r, r * 0.8, r * 0.62], color, "skin", 10);
  const ar = adult ? 3.0 : h.b === "teen" ? 2.7 : 2.4;
  const hipL = [cx(yHip) - hw(yHip) - 1, yHip - 1];
  const POSES = {
    hip: () => { c.layer("armL"); arm(sL, [sL[0] - 9, yBust + 3], [hipL[0] + 2, yWaist + 4], skin, ar); c.layer("armR"); arm(sR, [sR[0] + 9, yBust - 1], [sR[0] + 15, yShoulder - 14], skin, ar); },
    bloom: () => { c.layer("armL"); arm(sL, [sL[0] - 8, yBust + 6], [sL[0] - 11, yWaist + 8], skin, ar); c.layer("armR"); arm(sR, [sR[0] + 9, yBust + 1], [sR[0] + 12, yShoulder - 16], skin, ar); },
    cool: () => { c.layer("armL"); arm(sL, [sL[0] - 6, yBust + 8], [cx(yWaist) - 3, yWaist + 2], skin, ar); c.layer("armR"); arm(sR, [sR[0] + 8, yBust + 4], [sR[0] + 4, yBust - 4], skin, ar); },
    sway: () => { c.layer("armL"); arm(sL, [sL[0] - 10, yBust - 2], [sL[0] - 8, yShoulder - 14], skin, ar); c.layer("armR"); arm(sR, [sR[0] + 7, yBust + 5], [cx(yHip) + hw(yHip) - 2, yHip - 2], skin, ar); },
    cheer: () => { c.layer("armL"); arm(sL, [sL[0] - 7, yBust], [sL[0] - 9, yShoulder - 12], skin, ar); c.layer("armR"); arm(sR, [sR[0] + 8, yBust + 2], [sR[0] + 12, yBust - 8], skin, ar); },
    fist: () => { c.layer("armL"); arm(sL, [sL[0] - 8, yBust + 4], [sL[0] - 3, yBust - 6], skin, ar); c.layer("armR"); arm(sR, [sR[0] + 5, yBust + 6], [sR[0] + 3, yWaist + 8], skin, ar); },
    shy: () => { c.layer("armL"); arm(sL, [sL[0] - 3, yBust + 5], [cx(yBust) + 1, yBust + 2], skin, ar); c.layer("armR"); arm(sR, [sR[0] + 3, yBust + 5], [cx(yBust) + 2, yBust + 1], skin, ar); },
    jump: () => { c.layer("armL"); arm(sL, [sL[0] - 6, yBust - 3], [sL[0] - 8, yShoulder - 11], skin, ar); c.layer("armR"); arm(sR, [sR[0] + 6, yBust - 3], [sR[0] + 8, yShoulder - 11], skin, ar); },
  };
  POSES[h.pose]();

  // 7 머리
  c.layer("head");
  c.disc(hx, yHeadC, hr[0], hr[1], skin, "skin");
  // 뿔
  c.layer("horn");
  for (const side of [-1, 1]) c.stroke([[hx + side * 5, yHeadC - hr[1] + 3], [hx + side * 9, yHeadC - hr[1] - 5], [hx + side * 6, yHeadC - hr[1] - 11]], [2.2, 1.7, 0.6], horn, "horn", 10);
  // 앞머리와 옆머리
  c.layer("hairFront");
  c.disc(hx, yHeadC - 3.4, hr[0] + 1, hr[1] - 2.8, hair, "hair");
  for (let x = -hr[0]; x <= hr[0]; x += 2) c.stroke([[hx + x * 0.9 + 1, yHeadC - 5], [hx + x * 0.5, yHeadC + (Math.abs(x) < 3 ? -0.5 : 1.2)], [hx + x * 0.3 - 1, yHeadC + (Math.abs(x) < 3 ? 1.5 : 3)]], [1.6, 1.3, 0.5], hair, "hair", 5);
  for (const side of [-1, 1]) c.stroke([[hx + side * (hr[0] - 0.6), yHeadC - 1], [hx + side * (hr[0] + 0.2), yHeadC + 6], [hx + side * (hr[0] + 1), yNeck + 6]], [2.2, 2, 1.1], hair, "hair", 8);
  // 얼굴: 큰 눈과 속눈썹 선, 볼 홍조
  c.layer("face");
  const ey = yHeadC + 1.6, ex = hr[0] * 0.5, es = h.b === "child" ? 1.8 : 1.5;
  for (const side of [-1, 1]) {
    const x = hx + side * ex;
    c.disc(x, ey, es, es + 0.9, hex("#fffaf4"), "eyeW");
    c.disc(x, ey + 0.3, es - 0.2, es + 0.6, eye, "eye");
    c.disc(x, ey + 0.8, es * 0.45, es * 0.7, hex("#1a1030"), "pupil");
    c.put(x - 0.6, ey - 0.8, hex("#ffffff"), "spark");
    for (let i = -1; i <= 1; i++) c.put(x + i * 1.2 + side * 0.4, ey - es - 1.3 - (i === side ? 0.5 : 0), hex("#2a1a30"), "lash");
    c.put(x + side * (es + 1.8), ey + 2.6, mix(skin, hex("#ff7a8a"), 0.55), "blush");
    c.put(x + side * (es + 0.8), ey + 2.6, mix(skin, hex("#ff7a8a"), 0.55), "blush");
  }
  c.put(hx, yHeadC + 5.2, mix(skin, hex("#c04050"), 0.8), "mouth");
  c.put(hx + 1, yHeadC + 5.2, mix(skin, hex("#c04050"), 0.8), "mouth");
  return { c, yHeadC, hx, yShoulder, cxs: cx(yBust) };
}

// 셰이딩과 외곽선, 크기 변환은 하나로: 칸 색 배열을 받아 최종 RGBA 를 낸다
function finish(c) {
  const idAt = (x, y) => (x < 0 || y < 0 || x >= G || y >= G ? 0 : c.id[y * G + x]);
  const kindAt = (x, y) => (x < 0 || y < 0 || x >= G || y >= G ? "" : c.kind[y * G + x]);
  const out = new Array(G * G).fill(null);
  for (let y = 0; y < G; y++) for (let x = 0; x < G; x++) {
    const i = y * G + x, id = c.id[i];
    if (!id) continue;
    let col = c.col[i];
    const kind = c.kind[i], zOf = (xx, yy) => idAt(xx, yy);
    // 위에 놓인(나중에 그린) 영역이 위쪽에 붙어 있으면 그림자: 치마 아래 허벅지, 머리 아래 목처럼 겹침 깊이가 생긴다
    const above = zOf(x, y - 1), above2 = zOf(x, y - 2), left = zOf(x - 1, y);
    const castShade = (above > id && c.zs[above] !== "wing") || (above2 > id && above !== id && c.zs[above2] !== "wing");
    const lit = !idAt(x - 1, y - 1) || !idAt(x, y - 1) || !idAt(x - 1, y) || (left && left < id && kind !== kindAt(x - 1, y));
    const dr = !idAt(x + 1, y + 1) || !idAt(x + 1, y);
    const dr2 = !idAt(x + 2, y + 2) || !idAt(x, y + 2);
    if (castShade) col = mix(col, SHADE, 0.42);
    else if (dr) col = mix(col, SHADE, 0.34);
    else if (dr2 && (x + y) % 2 === 0) col = mix(col, SHADE, 0.18);
    else if (lit) col = mix(col, LIGHT, 0.3);
    // 안쪽 경계: 뒤 레이어 칸이 앞 레이어와 맞닿으면 어둡게 짧은 선(색 외곽선)
    const nb = [[1, 0], [0, 1], [-1, 0], [0, -1]].some(([dx, dy]) => idAt(x + dx, y + dy) > id && c.zs[idAt(x + dx, y + dy)] !== undefined && kindAt(x + dx, y + dy) !== kind && kindAt(x + dx, y + dy) !== "blush" && kindAt(x + dx, y + dy) !== "spark");
    if (nb && !["eyeW", "eye", "pupil", "spark", "lash", "blush", "mouth"].includes(kind)) col = mix(col, INK, 0.5);
    out[i] = col;
  }
  // 바깥 외곽선: 빈 칸 중 이웃에 도형이 있는 칸. 색은 이웃 색을 어둡게
  const res = out.slice();
  for (let y = 0; y < G; y++) for (let x = 0; x < G; x++) {
    if (out[y * G + x] !== null) continue;
    let n = null;
    for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
      const xx = x + dx, yy = y + dy;
      if (xx >= 0 && yy >= 0 && xx < G && yy < G && out[yy * G + xx] !== null) { n = out[yy * G + xx]; break; }
    }
    if (n !== null) res[y * G + x] = mix(rgb(red(n) * 0.3, green(n) * 0.3, blue(n) * 0.3), INK, 0.4);
  }
  return res;
}

function upscale(cells, x0, y0, w, h, scale) {
  const W = w * scale, H = h * scale, buf = new Uint8Array(W * H * 4);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    const gx = x0 + Math.floor(x / scale), gy = y0 + Math.floor(y / scale);
    if (gx < 0 || gy < 0 || gx >= G || gy >= G) continue;
    const c = cells[gy * G + gx];
    if (c === null) continue;
    const o = (y * W + x) * 4; buf[o] = red(c); buf[o + 1] = green(c); buf[o + 2] = blue(c); buf[o + 3] = 255;
  }
  return encodePNG(W, H, buf);
}

const root = process.argv[2];
for (const [name, h] of Object.entries(HEROES)) {
  const { c, yHeadC, hx } = draw(name, h), cells = finish(c), low = name.toLowerCase();
  const dir = join(root, name);
  writeFileSync(join(dir, `${low}_illust.png`), upscale(cells, 0, 0, G, G, CELL));
  // 상반신 UI: 머리를 중심으로 64x64 칸 잘라 256 로
  const x0 = Math.max(0, Math.min(G - 64, Math.round(hx) - 32)), y0 = Math.max(0, Math.min(G - 64, Math.round(yHeadC) - 12));
  writeFileSync(join(dir, `${low}_illust_ui_upperbody.png`), upscale(cells, x0, y0, 64, 64, 4));
  for (const f of [`${low}_illust.png.meta`, `${low}_illust_ui_upperbody.png.meta`]) {
    const m = join(dir, f);
    if (existsSync(m)) writeFileSync(m, readFileSync(m, "utf8").replace(/filterMode: \d/, "filterMode: 0"));
  }
}
console.log("엘피스 일러스트 9명 새로 그림");
