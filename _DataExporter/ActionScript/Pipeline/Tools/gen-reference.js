'use strict';

function comparatorName(list, op) {
    for (const item of list.comparators || []) {
        if (item.op === op) {
            return item.name;
        }
    }
    return op;
}


// 태그 레퍼런스(HTML)를 굽는다. 좌측 태그 모음(검색) · 우측 사용법이다.
// **손으로 쓰지 않는다** — 어휘는 원장에서, 예시는 실제 Design/**/*.js 에서 뽑는다.
// 그래서 태그가 늘거나 스크립트가 바뀌면 이 문서도 같이 맞는다.
//
//   node Tools/gen-reference.js

const fs = require('fs');
const path = require('path');

const root = path.join(__dirname, '..', '..');
const vocabulary = path.join(__dirname, '..', 'Vocabulary');
const scripts = root;
const SYSTEM_DIRS = ['Stage', 'Enemy', 'Weapon', 'Ship'];
const target = path.join(root, '태그사전.html');

const ORDER = ['common', 'weapon', 'move'];
const GROUP = {
    common: { title: '공통', note: '국면 · 순서 · 조건' },
    weapon: { title: '무기', note: '어떻게 쏘나' },
    move: { title: '이동', note: '어떻게 나아가나' },
};

function esc(text) {
    return String(text)
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;');
}

// 같은 이름이 계통마다 있을 수 있다. 계통까지 넣어야 id 가 겹치지 않는다
function slug(scope, name) {
    return 'tag-' + scope + '-' + name.replace(/\s+/g, '-');
}

function loadLedger() {
    const lists = [];
    for (const file of fs.readdirSync(vocabulary).sort()) {
        if (file.endsWith('.tags.json') === false) {
            continue;
        }
        lists.push(JSON.parse(fs.readFileSync(path.join(vocabulary, file), 'utf8')));
    }
    lists.sort((a, b) => ORDER.indexOf(a.category) - ORDER.indexOf(b.category));
    return lists;
}

function collectActs(dir, found, top) {
    if (fs.existsSync(dir) === false) {
        return found;
    }
    if (top === true) {
        for (const system of SYSTEM_DIRS) {
            collectActs(path.join(dir, 'Design', system), found, false);
        }
        return found;
    }
    for (const item of fs.readdirSync(dir, { withFileTypes: true }).sort((a, b) => a.name < b.name ? -1 : 1)) {
        const full = path.join(dir, item.name);
        if (item.isDirectory()) {
            collectActs(full, found, false);
            continue;
        }
        if (item.name.endsWith('.js')) {
            found.push({ path: path.relative(scripts, full).replace(/\\/g, '/'), lines: fs.readFileSync(full, 'utf8').split(/\r?\n/) });
        }
    }
    return found;
}

function indentOf(line) {
    return line.match(/^ */)[0].length;
}

// 태그가 실제로 쓰인 가장 작은 블록을 뽑는다. MSDN 처럼 「진짜 코드」를 보여 주는 게 목적이다
function exampleFor(name, files) {
    const needle = '[' + name + ']';
    let uses = 0;
    let best = null;

    for (const file of files) {
        for (let i = 0; i < file.lines.length; i++) {
            const line = file.lines[i].split('#')[0];
            if (line.indexOf(needle) < 0) {
                continue;
            }
            uses++;
            if (best != null) {
                continue;
            }
            best = { file: file, hit: i };
        }
    }
    if (best == null) {
        return { uses: 0, snippet: null, source: null };
    }

    const lines = best.file.lines;
    const hit = best.hit;
    const hitIndent = indentOf(lines[hit]);

    let start = hit;
    for (let i = hit - 1; i >= 0; i--) {
        const body = lines[i].split('#')[0];
        if (body.trim().length === 0) {
            continue;
        }
        if (indentOf(lines[i]) < hitIndent && body.trim().startsWith('[/') === false) {
            start = i;
            break;
        }
    }
    const startIndent = indentOf(lines[start]);
    let end = start;
    for (let i = start + 1; i < lines.length; i++) {
        const body = lines[i].split('#')[0];
        if (body.trim().length === 0) {
            continue;
        }
        if (indentOf(lines[i]) <= startIndent) {
            end = body.trim().startsWith('[/') ? i : i - 1;
            break;
        }
        end = i;
    }

    let picked = lines.slice(start, end + 1);
    let marker = hit - start;
    if (picked.length > 16) {
        const from = Math.max(0, marker - 5);
        const to = Math.min(picked.length, marker + 7);
        picked = picked.slice(from, to);
        marker -= from;
    }
    while (picked.length > 0 && picked[picked.length - 1].trim().length === 0) {
        picked.pop();
    }
    const trim = Math.min.apply(null, picked.filter(l => l.trim().length > 0).map(indentOf));
    picked = picked.map(l => l.slice(trim));

    return { uses: uses, snippet: picked, marker: marker, source: best.file.path };
}

// 쓰인 곳이 없으면 정의에서 골격을 만든다 — 「없다」로 비워 두면 문서가 반쪽이다
function skeletonFor(tag) {
    const args = (tag.args || []).map(a => {
        if (a.enum) {
            return a.enum[0];
        }
        if (a.keywords) {
            return a.keywords[0];
        }
        if (a.type === 'name' || a.type === 'code') {
            return "'" + a.name + "'";
        }
        if (a.default !== undefined) {
            return String(a.default);
        }
        return '<' + a.name + '>';
    });
    const head = '[' + tag.name + (tag.suffix === 'free' ? ' <대상>' : '') + ']'
        + (args.length > 0 ? ' ' + args.join(' ') : '');
    if (tag.kind !== 'block') {
        return [head];
    }
    return [head, '    …', '[/' + tag.name + ']'];
}

function argRows(tag) {
    if ((tag.args || []).length === 0) {
        return '<p class="none">인자가 없다.</p>';
    }
    const rows = tag.args.map(a => {
        const unit = a.unit ? '<span class="unit">' + esc(a.unit) + '</span>' : '<span class="none">—</span>';
        const need = a.required === true
            ? '<span class="req">필수</span>'
            : (a.default === undefined ? '<span class="opt">선택</span>' : '<span class="opt">기본 ' + esc(a.default) + '</span>');
        const notes = [];
        if (a.enum) { notes.push(a.enum.map(v => '<code>' + esc(v) + '</code>').join(' · ')); }
        if (a.keywords) { notes.push(a.keywords.map(v => '<code>' + esc(v) + '</code>').join(' · ')); }
        if (a.hint) { notes.push(esc(a.hint)); }
        return '<tr><th scope="row"><code>' + esc(a.name) + '</code></th><td>' + esc(a.type)
            + '</td><td>' + unit + '</td><td>' + need + '</td><td>'
            + (notes.length > 0 ? notes.join('<br>') : '<span class="none">—</span>') + '</td></tr>';
    });
    return '<div class="scroll"><table class="args"><thead><tr><th scope="col">인자</th>'
        + '<th scope="col">자료형</th><th scope="col">단위</th><th scope="col">필수</th>'
        + '<th scope="col">값</th></tr></thead><tbody>' + rows.join('') + '</tbody></table></div>';
}

function signature(tag) {
    const args = (tag.args || []).map(a =>
        (a.required === true ? '' : '') + a.name + (a.required === true ? '' : '?'));
    return '[' + tag.name + (tag.suffix === 'free' ? ' &lt;대상&gt;' : '') + ']'
        + (args.length > 0 ? ' ' + args.map(esc).join(' ') : '');
}

function snippetHtml(example, tag) {
    if (example.snippet == null) {
        const skeleton = skeletonFor(tag).map(l => esc(l)).join('\n');
        return '<pre class="code skeleton"><code>' + skeleton + '</code></pre>'
            + '<p class="none">아직 쓰인 곳이 없어 정의에서 만든 골격이다.</p>';
    }
    const body = example.snippet.map((line, i) =>
        i === example.marker
            ? '<span class="hit">' + esc(line) + '</span>'
            : esc(line)).join('\n');
    return '<pre class="code"><code>' + body + '</code></pre>'
        + '<p class="src">' + esc(example.source) + ' · 이 태그가 쓰인 곳 ' + example.uses + '군데</p>';
}

function tagSection(tag, scope, files) {
    const example = exampleFor(tag.name, files);
    const chips = [];
    chips.push('<span class="chip kind">' + (tag.kind === 'block' ? '블록 · 닫는다'
        : tag.kind === 'line' ? '한 줄' : '값') + '</span>');
    if (tag.planned === true) {
        chips.push('<span class="chip warn">아직 런타임 없음</span>');
    }
    if (tag.deprecated === true) {
        chips.push('<span class="chip warn">없어질 태그</span>');
    }
    if (tag.csharp) {
        chips.push('<span class="chip">C# <code>' + esc(tag.csharp) + '</code></span>');
    }
    if (tag.emit) {
        chips.push('<span class="chip">노드 <code>' + esc(tag.emit) + '</code></span>');
    }

    const where = (tag.in || []).map(v =>
        v.startsWith('@') ? '<code title="여러 자리를 묶은 이름">' + esc(v) + '</code>'
            : (v === 'root' ? '<code>파일 최상위</code>' : '<code>[' + esc(v) + ']</code>')).join(' ');

    const extra = [];
    if (tag.kind === 'block') {
        extra.push('<div><dt>이 안에 담기는 것</dt><dd><code>' + esc(tag.name) + '</code> 자리</dd></div>');
    }
    if (tag.modifiers) {
        extra.push('<div><dt>수식어</dt><dd>' + tag.modifiers.map(m => '<code>[' + esc(m) + ']</code>').join(' ') + '</dd></div>');
    }
    if (tag.targets) {
        extra.push('<div><dt>바꿀 수 있는 대상</dt><dd>' + tag.targets.map(t =>
            '<code>' + esc(t.name) + '</code>' + (t.unit ? ' <span class="unit">' + esc(t.unit) + '</span>' : '')).join(' · ')
            + '</dd></div>');
    }
    if (tag.requiresOneOf) {
        extra.push('<div><dt>둘 중 하나는 필수</dt><dd>' + tag.requiresOneOf.map(v => '<code>[' + esc(v) + ']</code>').join(' · ') + '</dd></div>');
    }
    if (tag.requiresChild) {
        extra.push('<div><dt>반드시 안에 있어야</dt><dd><code>[' + esc(tag.requiresChild) + ']</code></dd></div>');
    }

    const searchBits = [tag.name, tag.summary || '', (tag.in || []).join(' '), tag.csharp || '',
        (GROUP[scope] || {}).title || '', tag.suffixHint || ''];
    for (const t of tag.targets || []) {
        searchBits.push(tag.name + ' ' + t.name, t.field);
    }
    for (const spec of tag.emitFields || []) {
        if (spec.child !== undefined) { searchBits.push(spec.child); }
        searchBits.push(spec.field);
    }
    for (const a of tag.args || []) {
        searchBits.push(a.name);
        if (a.enum) { searchBits.push(a.enum.join(' ')); }
    }
    const search = searchBits.join(' ').toLowerCase();

    const key = slug(scope, tag.name);
    return '<section class="tag" id="' + key + '" data-key="' + key + '" data-scope="' + esc(scope)
        + '" data-search="' + esc(search) + '" data-planned="' + (tag.planned === true ? '1' : '0') + '">'
        + '<header><h3><code>[' + esc(tag.name) + ']</code></h3>'
        + '<div class="chips"><span class="chip scope">' + esc((GROUP[scope] || {}).title || scope) + '</span>'
        + chips.join('') + '</div></header>'
        + (tag.summary ? '<p class="lead">' + esc(tag.summary) + '</p>' : '')
        + '<p class="where"><span class="label">쓸 수 있는 자리</span> ' + (where || '<span class="none">—</span>') + '</p>'
        + '<div class="sig"><span class="label">쓰는 꼴</span> <code>' + signature(tag) + '</code></div>'
        + argRows(tag)
        + (extra.length > 0 ? '<dl class="extra">' + extra.join('') + '</dl>' : '')
        + '<div class="example"><span class="label">예시</span>' + snippetHtml(example, tag) + '</div>'
        + '</section>';
}

function conditionSection(item, files, list) {
    const mod = item.modifier ? ' <code>[' + esc(item.modifier) + ']</code> 값' : '';
    const shape = '<code>[' + esc(item.subject) + ']</code>' + mod
        + ' <code>[' + esc(item.property) + ']</code> <code>[' + esc(comparatorName(list, item.op)) + ']</code> 값';
    const key = slug('condition', item.subject + ' ' + item.property + ' ' + item.op);
    const search = [item.subject, item.property, item.op, item.summary || '', item.csharp || '',
        item.modifier || '', '조건'].join(' ').toLowerCase();
    const example = exampleFor('[' + item.subject + ']', files);

    let snippet = '';
    if (example.snippet != null) {
        snippet = snippetHtml(example, { name: item.subject, args: [] });
    } else {
        const mv = item.modifier ? '[' + item.modifier + '] 600 ' : '';
        const line = '[if] [' + item.subject + '] ' + mv + '[' + item.property + '] ['
            + comparatorName(list, item.op) + '] 값';
        snippet = '<pre class="code skeleton"><code>' + esc(line) + '</code></pre>'
            + '<p class="none">아직 쓰인 곳이 없어 정의에서 만든 골격이다.</p>';
    }

    return '<section class="tag" id="' + key + '" data-key="' + key + '" data-scope="condition" data-search="'
        + esc(search) + '" data-planned="0">'
        + '<header><h3>' + shape + '</h3>'
        + '<div class="chips"><span class="chip cond">조건</span>'
        + '<span class="chip">C# <code>' + esc(item.csharp) + '</code></span></div></header>'
        + '<p class="lead">' + esc(item.summary || '') + '</p>'
        + '<p class="where"><span class="label">쓸 수 있는 자리</span> <code>[if]</code> <code>[else if]</code> '
        + '<code>[when]</code></p>'
        + '<div class="example"><span class="label">예시</span>' + snippet + '</div>'
        + '</section>';
}

function railItem(scope, name, planned) {
    const key = slug(scope, name);
    return '<li><a href="#' + key + '" data-key="' + key + '">'
        + '<code>' + esc(name) + '</code>'
        + (planned ? '<span class="dot" title="아직 런타임 없음"></span>' : '') + '</a></li>';
}

function build() {
    const lists = loadLedger();
    const files = collectActs(scripts, [], true);
    const rail = [];
    const body = [];
    let tagCount = 0;
    let conditionCount = 0;
    let plannedCount = 0;

    for (const list of lists) {
        const group = GROUP[list.category] || { title: list.category, note: '' };
        const items = list.tags.map(tag => {
            tagCount++;
            if (tag.planned === true) {
                plannedCount++;
            }
            body.push(tagSection(tag, list.category, files));
            return railItem(list.category, tag.name, tag.planned === true);
        });
        rail.push('<div class="group" data-scope="' + esc(list.category) + '">'
            + '<h2>' + esc(group.title) + '<span>' + esc(group.note) + '</span></h2>'
            + '<ul>' + items.join('') + '</ul></div>');
        body.unshift('');
    }

    const conditions = [];
    for (const list of lists) {
        for (const item of list.conditionMap || []) {
            conditionCount++;
            body.push(conditionSection(item, files, list));
            conditions.push(railItem('condition',
                item.subject + ' ' + item.property + ' ' + item.op, false));
        }
    }
    if (conditions.length > 0) {
        rail.push('<div class="group" data-scope="condition">'
            + '<h2>조건<span>대상 · 속성 · 비교 · 값</span></h2>'
            + '<ul>' + conditions.join('') + '</ul></div>');
    }

    const units = (lists.find(l => l.units) || {}).units || {};
    const unitRows = Object.keys(units).map(key =>
        '<tr><th scope="row"><code>' + esc(key) + '</code></th><td>' + esc(units[key]) + '</td></tr>').join('');

    const html = page({
        rail: rail.join(''),
        body: body.join('\n'),
        unitRows: unitRows,
        tagCount: tagCount,
        conditionCount: conditionCount,
        plannedCount: plannedCount,
        fileCount: files.length,
    });
    fs.writeFileSync(target, html, 'utf8');
    console.log('레퍼런스 -> ' + path.basename(target) + ' (태그 ' + tagCount + '개 · 조건 '
        + conditionCount + '개 · 예시를 뽑은 스크립트 ' + files.length + '개)');
}

function page(data) {
    return `<title>액션 스크립트 태그 사전</title>
<link rel="preconnect" href="https://fonts.googleapis.com">
<link rel="preconnect" href="https://fonts.gstatic.com" crossorigin>
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=IBM+Plex+Mono:wght@400;500;600&family=IBM+Plex+Sans+KR:wght@400;500;600;700&display=swap">
<style>
:root {
    --ground: #eef1f6;
    --panel: #ffffff;
    --panel-2: #f7f9fc;
    --line: #d3dae7;
    --line-soft: #e4e9f2;
    --text: #1b2432;
    --muted: #5d6b83;
    --faint: #8b97ac;
    --accent: #0b6f93;
    --accent-soft: #e3f2f9;
    --warn: #a4620a;
    --warn-soft: #fbf0dc;
    --code-bg: #f2f5fa;
    --hit: #d9eef7;
    --shadow: 0 1px 2px rgba(20, 30, 48, .06), 0 8px 24px rgba(20, 30, 48, .05);
}
@media (prefers-color-scheme: dark) {
    :root:not([data-theme="light"]) {
        --ground: #0b111c;
        --panel: #141b29;
        --panel-2: #101725;
        --line: #2a3650;
        --line-soft: #1e2839;
        --text: #cdd6e4;
        --muted: #8d9bb4;
        --faint: #6d7c95;
        --accent: #38d6ff;
        --accent-soft: #12303e;
        --warn: #ffb020;
        --warn-soft: #35280f;
        --code-bg: #0d1420;
        --hit: #16334160;
        --shadow: 0 1px 2px rgba(0, 0, 0, .4), 0 10px 30px rgba(0, 0, 0, .3);
    }
}
:root[data-theme="dark"] {
    --ground: #0b111c;
    --panel: #141b29;
    --panel-2: #101725;
    --line: #2a3650;
    --line-soft: #1e2839;
    --text: #cdd6e4;
    --muted: #8d9bb4;
    --faint: #6d7c95;
    --accent: #38d6ff;
    --accent-soft: #12303e;
    --warn: #ffb020;
    --warn-soft: #35280f;
    --code-bg: #0d1420;
    --hit: #16334160;
    --shadow: 0 1px 2px rgba(0, 0, 0, .4), 0 10px 30px rgba(0, 0, 0, .3);
}

* { box-sizing: border-box; }

body {
    margin: 0;
    background: var(--ground);
    color: var(--text);
    font-family: "IBM Plex Sans KR", "Malgun Gothic", system-ui, sans-serif;
    font-size: 15px;
    line-height: 1.65;
    -webkit-font-smoothing: antialiased;
}

code, pre, .mono { font-family: "IBM Plex Mono", "IBM Plex Sans KR", ui-monospace, monospace; }

.shell { display: grid; grid-template-columns: 304px minmax(0, 1fr); min-height: 100vh; }

/* ── 좌측 태그 모음 */
.rail {
    position: sticky; top: 0; align-self: start;
    height: 100vh; display: flex; flex-direction: column;
    background: var(--panel-2);
    border-right: 1px solid var(--line);
}
.rail-head { padding: 22px 20px 14px; border-bottom: 1px solid var(--line-soft); display: flex; flex-direction: column; gap: 12px; }
.brand { display: flex; flex-direction: column; gap: 2px; }
.brand strong { font-size: 15px; font-weight: 600; letter-spacing: -.01em; }
.brand span { font-size: 12px; color: var(--faint); letter-spacing: .04em; text-transform: uppercase; }
.search { position: relative; display: flex; }
.search input {
    width: 100%; padding: 9px 30px 9px 11px;
    font: 500 13px/1.4 "IBM Plex Mono", monospace;
    color: var(--text); background: var(--panel); border: 1px solid var(--line);
    border-radius: 7px; outline: none;
}
.search input::placeholder { color: var(--faint); font-weight: 400; }
.search input:focus-visible { border-color: var(--accent); box-shadow: 0 0 0 3px var(--accent-soft); }
.search kbd {
    position: absolute; right: 8px; top: 50%; transform: translateY(-50%);
    font: 500 11px "IBM Plex Mono", monospace; color: var(--faint);
    border: 1px solid var(--line); border-radius: 4px; padding: 0 4px; pointer-events: none;
}
.search input:focus-visible ~ kbd { display: none; }
.count { font-size: 12px; color: var(--faint); font-variant-numeric: tabular-nums; }

.rail-list { overflow-y: auto; padding: 8px 0 40px; flex: 1; scrollbar-width: thin; }
.group { padding: 6px 0; }
.group.hide { display: none; }
.group h2 {
    margin: 0; padding: 10px 20px 6px;
    font-size: 11px; font-weight: 600; letter-spacing: .1em; text-transform: uppercase;
    color: var(--muted); display: flex; flex-direction: column; gap: 1px;
    position: sticky; top: 0; background: var(--panel-2); z-index: 1;
}
.group h2 span { font-weight: 400; letter-spacing: 0; text-transform: none; color: var(--faint); font-size: 11px; }
.group ul { list-style: none; margin: 0; padding: 0; }
.group li.hide { display: none; }
.group a {
    display: flex; align-items: center; gap: 6px;
    padding: 4px 20px; color: var(--muted); text-decoration: none;
    border-left: 2px solid transparent;
}
.group a code { font-size: 12.5px; }
.group a:hover { color: var(--text); background: var(--accent-soft); }
.group a:focus-visible { outline: 2px solid var(--accent); outline-offset: -2px; }
.group a.active { color: var(--accent); border-left-color: var(--accent); background: var(--accent-soft); font-weight: 500; }
.dot { width: 5px; height: 5px; border-radius: 50%; background: var(--warn); flex: none; }

/* ── 우측 사용법 */
main { min-width: 0; padding: 0 0 96px; }
.hero { padding: 40px 40px 26px; border-bottom: 1px solid var(--line); background: var(--panel); }
.hero h1 { margin: 0 0 8px; font-size: 27px; font-weight: 700; letter-spacing: -.02em; text-wrap: balance; }
.hero p { margin: 0; max-width: 62ch; color: var(--muted); }
.stats { display: flex; flex-wrap: wrap; gap: 22px; margin-top: 22px; }
.stat { display: flex; flex-direction: column; }
.stat b { font: 600 20px/1.2 "IBM Plex Mono", monospace; font-variant-numeric: tabular-nums; }
.stat span { font-size: 11px; letter-spacing: .07em; text-transform: uppercase; color: var(--faint); }

.units { padding: 26px 40px 0; }
.units h2, .tags-head h2 { font-size: 12px; font-weight: 600; letter-spacing: .1em; text-transform: uppercase; color: var(--muted); margin: 0 0 12px; }
.units table { border-collapse: collapse; font-size: 13px; }
.units th, .units td { text-align: left; padding: 5px 18px 5px 0; vertical-align: top; }
.units th { font-weight: 500; white-space: nowrap; }
.units td { color: var(--muted); }
.units p { color: var(--muted); font-size: 13px; margin: 12px 0 0; }

.tags-head { padding: 34px 40px 0; }
.empty { display: none; padding: 40px; color: var(--muted); }
.empty.show { display: block; }

.tag {
    padding: 26px 40px;
    border-bottom: 1px solid var(--line-soft);
    scroll-margin-top: 8px;
}
.tag.hide { display: none; }
.tag header { display: flex; flex-wrap: wrap; align-items: baseline; gap: 10px 14px; }
.tag h3 { margin: 0; font-size: 17px; font-weight: 600; }
.tag h3 code { color: var(--accent); }
.chips { display: flex; flex-wrap: wrap; gap: 6px; }
.chip {
    font-size: 11px; color: var(--muted); background: var(--panel);
    border: 1px solid var(--line); border-radius: 20px; padding: 1px 9px; white-space: nowrap;
}
.chip code { font-size: 11px; color: var(--text); }
.chip.warn { color: var(--warn); background: var(--warn-soft); border-color: transparent; }
.chip.cond { color: var(--accent); background: var(--accent-soft); border-color: transparent; }
.chip.scope { color: var(--text); background: var(--panel-2); font-weight: 500; }
.lead { margin: 10px 0 0; max-width: 68ch; }
.where, .sig { margin: 10px 0 0; font-size: 13px; color: var(--muted); }
.sig code { font-size: 13px; color: var(--text); }
.label {
    display: inline-block; min-width: 92px;
    font-size: 11px; letter-spacing: .07em; text-transform: uppercase; color: var(--faint);
}
.where code, .extra code, .args code { font-size: 12.5px; }

.scroll { overflow-x: auto; margin: 14px 0 0; }
table.args { border-collapse: collapse; font-size: 13px; min-width: 460px; }
table.args thead th {
    text-align: left; padding: 0 20px 6px 0; border-bottom: 1px solid var(--line);
    font-size: 11px; font-weight: 600; letter-spacing: .07em; text-transform: uppercase; color: var(--faint);
    white-space: nowrap;
}
table.args td, table.args tbody th { text-align: left; padding: 7px 20px 7px 0; vertical-align: top; border-bottom: 1px solid var(--line-soft); }
table.args tbody th { font-weight: 500; white-space: nowrap; }
table.args td { color: var(--muted); }
.unit { font-family: "IBM Plex Mono", monospace; font-size: 12px; color: var(--accent); }
.req { color: var(--text); font-weight: 500; }
.opt, .none { color: var(--faint); }

.extra { display: flex; flex-wrap: wrap; gap: 6px 34px; margin: 14px 0 0; font-size: 13px; }
.extra div { display: flex; gap: 8px; align-items: baseline; }
.extra dt { font-size: 11px; letter-spacing: .07em; text-transform: uppercase; color: var(--faint); white-space: nowrap; }
.extra dd { margin: 0; color: var(--muted); }

.example { margin: 18px 0 0; }
pre.code {
    margin: 8px 0 0; padding: 14px 16px; overflow-x: auto;
    background: var(--code-bg); border: 1px solid var(--line-soft); border-radius: 9px;
    font-size: 12.5px; line-height: 1.7; box-shadow: var(--shadow);
}
pre.code code { white-space: pre; }
pre.code .hit { display: inline-block; width: 100%; background: var(--hit); }
pre.skeleton { opacity: .78; }
.src { margin: 7px 0 0; font-size: 12px; color: var(--faint); font-family: "IBM Plex Mono", monospace; }
.example .none { display: block; margin: 7px 0 0; font-size: 12px; }

@media (max-width: 900px) {
    .shell { grid-template-columns: 1fr; }
    .rail { position: static; height: auto; border-right: 0; border-bottom: 1px solid var(--line); }
    .rail-list { max-height: 236px; }
    .hero, .units, .tags-head, .tag { padding-left: 20px; padding-right: 20px; }
}
@media (prefers-reduced-motion: reduce) {
    * { scroll-behavior: auto !important; }
}
html { scroll-behavior: smooth; }
</style>

<div class="shell">
    <aside class="rail">
        <div class="rail-head">
            <div class="brand">
                <strong>액션 스크립트 태그</strong>
                <span>Tag Reference</span>
            </div>
            <div class="search">
                <input id="q" type="search" placeholder="태그 · 뜻 · 자리 검색" autocomplete="off" aria-label="태그 검색">
                <kbd>/</kbd>
            </div>
            <div class="count" id="count">태그 ${data.tagCount}개 · 조건 ${data.conditionCount}개</div>
        </div>
        <nav class="rail-list" id="rail">${data.rail}</nav>
    </aside>

    <main>
        <div class="hero">
            <h1>액션 스크립트 태그 사전</h1>
            <p>기획이 <code>.js</code> 파일에 적는 태그 전부다. 왼쪽에서 찾고, 오른쪽에서 쓰는 꼴과 실제 예시를 본다.
               예시는 지금 저장소에 있는 스크립트에서 그대로 뽑았다.</p>
            <div class="stats">
                <div class="stat"><b>${data.tagCount}</b><span>태그</span></div>
                <div class="stat"><b>${data.conditionCount}</b><span>조건 비교</span></div>
                <div class="stat"><b>${data.plannedCount}</b><span>런타임 대기</span></div>
                <div class="stat"><b>${data.fileCount}</b><span>예시를 뽑은 스크립트</span></div>
            </div>
        </div>

        <div class="units">
            <h2>단위</h2>
            <div class="scroll"><table><tbody>${data.unitRows}</tbody></table></div>
            <p>시간은 전부 <code>ms</code>, 각은 전부 도(degree)다. 라디안을 손으로 적을 일이 없다.
               <span class="dot" style="display:inline-block"></span> 표시가 붙은 태그는 문법은 되지만 아직 런타임이 없어 굽는 단계에서 걸린다.</p>
        </div>

        <div class="tags-head"><h2>태그</h2></div>
        <div id="list">${data.body}</div>
        <p class="empty" id="empty">찾는 태그가 없다. 검색어를 줄여 본다.</p>
    </main>
</div>

<script>
(function () {
    var input = document.getElementById('q');
    var rail = document.getElementById('rail');
    var count = document.getElementById('count');
    var empty = document.getElementById('empty');
    var sections = Array.prototype.slice.call(document.querySelectorAll('.tag'));
    var links = Array.prototype.slice.call(rail.querySelectorAll('a'));
    var groups = Array.prototype.slice.call(rail.querySelectorAll('.group'));
    var byKey = {};
    links.forEach(function (a) { byKey[a.getAttribute('data-key')] = a; });

    function filter() {
        var q = input.value.trim().toLowerCase();
        var shown = 0;
        sections.forEach(function (section) {
            var hit = q.length === 0 || section.getAttribute('data-search').indexOf(q) >= 0;
            section.classList.toggle('hide', !hit);
            var link = byKey[section.getAttribute('data-key')];
            if (link) { link.parentNode.classList.toggle('hide', !hit); }
            if (hit) { shown++; }
        });
        groups.forEach(function (group) {
            var any = group.querySelector('li:not(.hide)');
            group.classList.toggle('hide', !any);
        });
        empty.classList.toggle('show', shown === 0);
        count.textContent = q.length === 0
            ? '태그 ${data.tagCount}개 · 조건 ${data.conditionCount}개'
            : shown + '개 찾음';
    }

    input.addEventListener('input', filter);
    input.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') { input.value = ''; filter(); input.blur(); }
        if (e.key === 'Enter') {
            var first = document.querySelector('.tag:not(.hide)');
            if (first) { location.hash = '#' + first.id; }
        }
    });
    document.addEventListener('keydown', function (e) {
        if (e.key === '/' && document.activeElement !== input) { e.preventDefault(); input.focus(); }
    });

    if ('IntersectionObserver' in window) {
        var active = null;
        var observer = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (!entry.isIntersecting) { return; }
                var link = byKey[entry.target.getAttribute('data-key')];
                if (!link || link === active) { return; }
                if (active) { active.classList.remove('active'); }
                link.classList.add('active');
                active = link;
                var box = link.getBoundingClientRect();
                var frame = rail.querySelector('.rail-list') ? rail : rail;
                var fbox = frame.getBoundingClientRect();
                if (box.top < fbox.top + 40 || box.bottom > fbox.bottom - 40) {
                    link.scrollIntoView({ block: 'nearest' });
                }
            });
        }, { rootMargin: '-10% 0px -75% 0px' });
        sections.forEach(function (section) { observer.observe(section); });
    }
})();
</script>
`;
}

build();
