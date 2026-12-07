'use strict';

function comparatorName(list, op) {
    for (const item of list.comparators || []) {
        if (item.op === op) {
            return item.name;
        }
    }
    return op;
}


// 어휘 원장에서 기획용 문법서를 뽑는다. **문법서를 손으로 쓰지 않는다** —
// 태그가 늘면 C# 카탈로그 → 원장 → 이 문서까지 자동으로 이어진다.
//
//   node Tools/gen-docs.js

const fs = require('fs');
const path = require('path');

const root = path.join(__dirname, '..', '..');
const vocabulary = path.join(__dirname, '..', 'Vocabulary');
const target = path.join(root, '문법서.md');

const ORDER = ['common', 'weapon', 'move'];
const TITLE = {
    common: '공통 — 국면 · 순서 · 조건',
    weapon: '무기 — 어떻게 쏘나',
    move: '이동식 항 — 어떻게 나아가나',
};

function load() {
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

function argText(arg) {
    const bits = [arg.name];
    const type = arg.unit ? arg.type + ' ' + arg.unit : arg.type;
    bits.push('`' + type + '`');
    if (arg.required !== true) {
        bits.push(arg.default === undefined ? '(선택)' : '(기본 ' + arg.default + ')');
    }
    if (arg.enum) {
        bits.push('— ' + arg.enum.join(' · '));
    }
    if (arg.keywords) {
        bits.push('— ' + arg.keywords.join(' · '));
    }
    return bits.join(' ');
}

function tagRow(tag) {
    const usage = '`[' + tag.name + ']`' + (tag.suffix === 'free' ? ' `<이름>`' : '');
    const args = (tag.args || []).map(argText).join('<br>') || '—';
    const where = (tag.in || []).join(' · ');
    const closes = tag.kind === 'block' ? '닫는다' : '';
    const note = [tag.summary || ''];
    if (tag.deprecated === true) {
        note.push('⚠ 없어질 태그다');
    }
    if (tag.planned === true) {
        note.push('⚠ **아직 런타임에 없다** — 쓰면 굽는 단계에서 걸린다');
    }
    return '| ' + usage + ' | ' + where + ' | ' + closes + ' | ' + args + ' | ' + note.join(' ') + ' |';
}

function main() {
    const lists = load();
    const out = [];

    out.push('# 태그 액션 스크립트 — 기획용 문법서');
    out.push('');
    out.push('**자동 생성 문서다. 직접 고치지 않는다** — `node Tools/gen-docs.js` 가 어휘 원장에서 뽑는다.');
    out.push('원장의 진실 소스는 C# 태그 카탈로그이고, 태그를 늘리는 것은 클라가 한다.');
    out.push('');
    out.push('여기는 **어떤 태그가 있나**만 적는다.');
    out.push('');

    const units = (lists.find(l => l.units) || {}).units || {};
    out.push('## 단위');
    out.push('');
    out.push('| 단위 | 뜻 |');
    out.push('|---|---|');
    for (const key of Object.keys(units)) {
        out.push('| `' + key + '` | ' + units[key] + ' |');
    }
    out.push('');
    out.push('시간은 **전부 ms**, 각은 **전부 도(degree)** 다. 라디안을 손으로 적을 일이 없다.');
    out.push('');

    for (const list of lists) {
        out.push('## ' + (TITLE[list.category] || list.category));
        out.push('');
        out.push('| 태그 | 올 수 있는 곳 | 몸통 | 인자 | 뜻 |');
        out.push('|---|---|---|---|---|');
        for (const tag of list.tags) {
            out.push(tagRow(tag));
        }
        out.push('');
        if (list.rules && list.rules.exclusive) {
            out.push('⚠ ' + list.rules.exclusiveMessage + ' — ' + list.rules.exclusive.map(x => '`' + x + '`').join(' · '));
            out.push('');
            out.push('⚠ ' + list.rules.requiresLinear.map(x => '`' + x + '`').join(' · ') + ' 는 '
                + list.rules.requiresLinearMessage);
            out.push('');
        }
        if ((list.conditionMap || []).length > 0) {
            out.push('### 조건 — `[if]` · `[else if]` · `[when]` 안에서만 쓴다');
            out.push('');
            out.push('**대상 · 속성 · 비교 · 값** 으로 적는다. 비교도 태그다 — 기호는 못 쓴다.');
            out.push('');
            out.push('| 쓰는 꼴 | 뜻 |');
            out.push('|---|---|');
            for (const item of list.conditionMap) {
                const mod = item.modifier ? ' `[' + item.modifier + ']` 값' : '';
                out.push('| `[' + item.subject + ']`' + mod + ' `[' + item.property + ']` `['
                    + comparatorName(list, item.op) + ']` 값 | ' + (item.summary || '') + ' |');
            }
            out.push('');
            out.push('| 대상 | 뜻 |');
            out.push('|---|---|');
            for (const item of list.subjects || []) {
                out.push('| `[' + item.name + ']` | ' + (item.summary || '')
                    + (item.planned === true ? ' ⚠ **아직 런타임에 없다**' : '') + ' |');
            }
            out.push('');
            out.push('| 속성 | 단위 | 뜻 |');
            out.push('|---|---|---|');
            for (const item of list.properties || []) {
                out.push('| `[' + item.name + ']` | `' + (item.unit || '') + '` | ' + (item.summary || '') + ' |');
            }
            out.push('');
            out.push('`&&` `||` 로 묶는다. 퍼센트는 `55%` 처럼 적어도 되고 `55` 로 적어도 같다.');
            out.push('**여기 없는 비교는 못 쓴다** — 필요하면 프로그래머에게 요청한다.');
            out.push('');
        }
    }

    let total = 0;
    for (const list of lists) {
        total += list.tags.length;
    }
    out.push('---');
    out.push('');
    out.push('태그 ' + total + '개 · 조건 비교 '
        + lists.reduce((sum, l) => sum + (l.conditionMap || []).length, 0) + '가지.');
    fs.writeFileSync(target, out.join('\n') + '\n', 'utf8');
    console.log('문법서 -> ' + path.basename(target) + ' (태그 ' + total + '개)');
}

main();
