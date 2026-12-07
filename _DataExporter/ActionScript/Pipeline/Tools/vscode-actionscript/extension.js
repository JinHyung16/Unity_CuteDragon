'use strict';

const vscode = require('vscode');

// 어휘 원장이 태그 목록의 진실 소스다. 이 확장은 목록을 읽어서 보여주기만 한다 —
// 태그를 여기에 적어 두지 않는다 (적어 두면 원장과 어긋난다).
const ledger = {
    tags: new Map(),
    aliases: new Map(),
    subjects: new Map(),
    properties: new Map(),
    comparators: new Map(),
    subjectModifiers: new Map(),
    conditionMap: [],
    comment: '#',
};

async function loadLedger() {
    const glob = vscode.workspace.getConfiguration('actionscript').get('vocabularyGlob');
    const files = await vscode.workspace.findFiles(glob);

    ledger.tags.clear();
    ledger.aliases.clear();
    ledger.subjects.clear();
    ledger.properties.clear();
    ledger.comparators.clear();
    ledger.subjectModifiers.clear();
    ledger.conditionMap.length = 0;

    for (const file of files) {
        let parsed = null;
        try {
            const bytes = await vscode.workspace.fs.readFile(file);
            parsed = JSON.parse(Buffer.from(bytes).toString('utf8'));
        } catch (e) {
            vscode.window.showErrorMessage('어휘 원장을 못 읽었다 — ' + file.fsPath + ' : ' + e.message);
            continue;
        }
        if (parsed.comment) {
            ledger.comment = parsed.comment;
        }
        for (const key of Object.keys(parsed.scopeAliases || {})) {
            ledger.aliases.set(key, parsed.scopeAliases[key]);
        }
        for (const tag of parsed.tags || []) {
            if (ledger.tags.has(tag.name) === false) {
                ledger.tags.set(tag.name, []);
            }
            ledger.tags.get(tag.name).push(tag);
        }
        for (const item of parsed.subjects || []) {
            ledger.subjects.set(item.name, item);
        }
        for (const item of parsed.comparators || []) {
            ledger.comparators.set(item.name, item);
        }
        for (const item of parsed.properties || []) {
            ledger.properties.set(item.name, item);
        }
        for (const item of parsed.subjectModifiers || []) {
            ledger.subjectModifiers.set(item.name, item);
        }
        ledger.conditionMap.push(...(parsed.conditionMap || []));
    }
    return files.length;
}

function expandScopes(list) {
    const out = [];
    for (const name of list || []) {
        if (ledger.aliases.has(name)) {
            out.push(...ledger.aliases.get(name));
            continue;
        }
        out.push(name);
    }
    return out;
}

function allowedIn(tag, scope) {
    const scopes = expandScopes(tag.in);
    return scopes.indexOf(scope) >= 0 || scopes.indexOf('*') >= 0;
}

// 같은 이름이 계통마다 뜻이 다르다 (fire 의 origin 은 Muzzle, spawn 의 origin 은 Top).
// 그래서 이름만으로 고르지 않고 지금 열린 스코프로 고른다.
function pick(name, scope) {
    const list = ledger.tags.get(name) || [];
    for (const tag of list) {
        if (allowedIn(tag, scope)) {
            return tag;
        }
    }
    return list[0] || null;
}

function* eachTag() {
    for (const list of ledger.tags.values()) {
        for (const tag of list) {
            yield tag;
        }
    }
}

// 커서 위쪽을 훑어 지금 열려 있는 스코프를 낸다. 여는 태그가 블록이면 밀고 [/태그] 면 뺀다.
function scopeAt(document, position) {
    const stack = [];
    const text = document.getText(new vscode.Range(new vscode.Position(0, 0), position));

    for (const raw of text.split(/\r?\n/)) {
        const line = stripComment(raw);
        const found = line.match(/\[[^\]]*\]/g) || [];
        for (const token of found) {
            const name = token.slice(1, -1).trim();
            if (name.startsWith('/')) {
                const closing = name.slice(1).trim();
                for (let i = stack.length - 1; i >= 0; i--) {
                    if (stack[i].tag === closing) {
                        stack.length = i;
                        break;
                    }
                }
                continue;
            }
            const here = stack.length === 0 ? 'root' : stack[stack.length - 1].scope;
            const tag = pick(name, here);
            if (tag == null || tag.kind !== 'block') {
                continue;
            }
            if (tag.closesPrevious === true && stack.length > 0) {
                stack.pop();
            }
            stack.push({ tag: name, scope: tag.opens || name });
        }
    }
    return stack.length === 0 ? 'root' : stack[stack.length - 1].scope;
}

function stripComment(line) {
    const at = line.indexOf(ledger.comment);
    return at < 0 ? line : line.slice(0, at);
}

function argHint(item) {
    const unit = item.unit ? ' ' + item.unit : '';
    const tail = item.required === true ? '' : (item.default === undefined ? '?' : ' = ' + item.default);
    return item.name + '(' + item.type + unit + ')' + tail;
}

function signature(entry) {
    const args = (entry.args || []).map(argHint).join(' ');
    return args.length === 0 ? '[' + entry.name + ']' : '[' + entry.name + '] ' + args;
}

function detailLines(entry) {
    const lines = [signature(entry)];
    if (entry.summary) {
        lines.push(entry.summary);
    }
    for (const arg of entry.args || []) {
        const bits = [];
        if (arg.enum) {
            bits.push(arg.enum.join(' / '));
        }
        if (arg.keywords) {
            bits.push(arg.keywords.join(' / '));
        }
        if (arg.hint) {
            bits.push(arg.hint);
        }
        if (bits.length > 0) {
            lines.push('- ' + arg.name + ' : ' + bits.join(' · '));
        }
    }
    if (entry.csharp) {
        lines.push('C# : ' + entry.csharp);
    }
    return lines;
}

// 블록이면 닫는 태그까지 같이 넣는다. 한 줄·값 태그는 인자 자리만 잡아 준다.
function insertFor(entry, isBlock) {
    const args = (entry.args || []).map((arg, i) => '${' + (i + 1) + ':' + arg.name + '}');
    const head = entry.name + ']' + (args.length === 0 ? '' : ' ' + args.join(' '));
    if (isBlock !== true) {
        return new vscode.SnippetString(head);
    }
    return new vscode.SnippetString(head + '\n\t$0\n[/' + entry.name + ']');
}

function completionFor(entry, kind, range, isBlock) {
    const item = new vscode.CompletionItem(entry.name, kind);
    item.filterText = entry.name;
    item.range = range;
    item.detail = signature(entry);
    item.documentation = new vscode.MarkdownString(detailLines(entry).slice(1).join('\n\n'));
    item.insertText = insertFor(entry, isBlock);
    item.sortText = (isBlock === true ? '1' : '2') + entry.name;
    return item;
}

// 조건 자리에서 지금까지 뭐가 적혔나 — 대상 · 수식어 · 속성 순으로 읽는다
function openSubject(head) {
    const at = head.search(/\[(if|else if|when)\]/);
    if (at < 0) {
        return null;
    }
    const names = (head.slice(at).match(/\[([^\]/]+)\]/g) || [])
        .map(t => t.slice(1, -1).trim())
        .filter(name => ['if', 'else if', 'when'].indexOf(name) < 0);
    let subject = null;
    let modifier = null;
    let property = null;
    for (const name of names) {
        if (ledger.subjects.has(name)) { subject = name; modifier = null; property = null; continue; }
        if (ledger.subjectModifiers.has(name)) { modifier = name; continue; }
        if (ledger.properties.has(name)) { property = name; continue; }
    }
    return subject == null ? null : { subject: subject, modifier: modifier, property: property };
}

function comparatorName(op) {
    for (const item of ledger.comparators.values()) {
        if (item.op === op) {
            return item.name;
        }
    }
    return op;
}

function conditionItem(label, insert, detail, range, planned) {
    const item = new vscode.CompletionItem(label, vscode.CompletionItemKind.Function);
    item.filterText = insert;
    item.range = range;
    item.detail = detail;
    item.insertText = new vscode.SnippetString(insert + ']');
    item.sortText = (planned === true ? '9' : '0') + insert;
    return item;
}

const provider = {
    provideCompletionItems(document, position) {
        const line = document.lineAt(position.line).text;
        const head = line.slice(0, position.character);
        const open = head.lastIndexOf('[');
        if (open < 0 || head.indexOf(']', open) >= 0) {
            return undefined;
        }

        const typed = head.slice(open + 1);
        const range = new vscode.Range(position.line, open + 1, position.line, position.character);
        const scope = scopeAt(document, new vscode.Position(position.line, open));
        const items = [];

        // 값 태그(random · arg)는 인자 자리에서만 뜬다 — 앞에 이미 닫힌 태그가 있어야 그 자리다
        const inArgument = /\]\s*[^\[\]]*$/.test(head.slice(0, open));

        // 수식어(when)는 자기를 담는 태그 뒤에서만 뜬다. 원장의 in 이 그 태그 이름을 든다
        const owners = (head.slice(0, open).match(/\[([^\]/]+)\]/g) || [])
            .map(t => t.slice(1, -1).trim());
        const owner = owners.length > 0 ? owners[owners.length - 1] : null;

        // 조건 줄에서는 비교식만 낸다 — 그 자리에 문장 태그가 섞이면 방해다
        const inCondition = /\[(if|else if|when)\]/.test(head);

        const offered = new Set();
        for (const tag of (inCondition ? [] : eachTag())) {
            if (offered.has(tag.name)) {
                continue;
            }
            if (tag.kind === 'value') {
                const scopes = expandScopes(tag.in);
                const fits = scopes.indexOf('@value') >= 0 || scopes.indexOf(owner) >= 0;
                if (inArgument === true && fits) {
                    offered.add(tag.name);
                    items.push(completionFor(tag, vscode.CompletionItemKind.Value, range, false));
                }
                continue;
            }
            if (allowedIn(tag, scope) === false) {
                continue;
            }
            offered.add(tag.name);
            items.push(completionFor(tag, vscode.CompletionItemKind.Keyword, range, tag.kind === 'block'));
        }

        // 조건 자리 — 「대상 · 속성 · 비교 · 값」이라 뜨는 것이 위치마다 다르다
        if (inCondition) {
            const opened = openSubject(head);
            if (opened == null) {
                for (const subject of ledger.subjects.values()) {
                    items.push(conditionItem('[' + subject.name + ']', subject.name,
                        subject.summary + (subject.planned === true ? '  (아직 런타임 없음)' : ''),
                        range, subject.planned === true));
                }
            } else {
                for (const item of ledger.conditionMap) {
                    if (item.subject !== opened.subject) {
                        continue;
                    }
                    if (opened.property == null) {
                        if (item.modifier != null && opened.modifier == null) {
                            const mod = ledger.subjectModifiers.get(item.modifier) || {};
                            items.push(conditionItem('[' + item.modifier + ']', item.modifier,
                                mod.summary || '', range, false));
                        }
                        if (item.modifier == null || opened.modifier === item.modifier) {
                            const property = ledger.properties.get(item.property) || {};
                            items.push(conditionItem('[' + item.property + '] [' + comparatorName(item.op) + ']',
                                item.property, (property.summary || '') + ' — ' + (item.summary || ''),
                                range, false));
                        }
                        continue;
                    }
                    if (item.property === opened.property) {
                        items.push(conditionItem('[' + comparatorName(item.op) + '] 값',
                            comparatorName(item.op), item.summary || '', range, false));
                    }
                }
            }
        }

        // 닫는 태그도 후보로 낸다. `[/` 까지 친 순간이 바로 이것이 필요한 때다
        if (scope !== 'root') {
            const close = new vscode.CompletionItem('/' + scope, vscode.CompletionItemKind.Snippet);
            close.range = range;
            close.insertText = '/' + scope + ']';
            close.detail = '이 블록을 닫는다';
            close.sortText = '0';
            items.push(close);
        }
        return items;
    },
};

const hover = {
    provideHover(document, position) {
        const range = document.getWordRangeAtPosition(position, /\[[^\]]+\]/);
        if (range == null) {
            return undefined;
        }
        const name = document.getText(range).slice(1, -1).trim().replace(/^\//, '');
        const scope = scopeAt(document, range.start);
        if (ledger.subjects.has(name)) {
            const subject = ledger.subjects.get(name);
            const shapes = ledger.conditionMap.filter(m => m.subject === name)
                .map(m => '`[' + m.subject + ']`' + (m.modifier ? ' `[' + m.modifier + ']` 값' : '')
                    + ' `[' + m.property + ']` `[' + comparatorName(m.op) + ']` 값');
            return new vscode.Hover(new vscode.MarkdownString(
                '조건 대상 — ' + subject.summary + '\n\n' + shapes.join('\n\n')));
        }
        if (ledger.properties.has(name)) {
            const property = ledger.properties.get(name);
            return new vscode.Hover(new vscode.MarkdownString(
                '조건 속성 — ' + property.summary + ' (`' + (property.unit || '') + '`)'));
        }
        const entry = pick(name, scope);
        if (entry == null) {
            return new vscode.Hover('원장에 없는 태그다 — ' + name);
        }
        return new vscode.Hover(new vscode.MarkdownString(detailLines(entry).join('\n\n')));
    },
};

function activate(context) {
    loadLedger().then(count => {
        if (count === 0) {
            vscode.window.showWarningMessage('어휘 원장을 못 찾았다 — _DataExporter/ActionScript/Pipeline/Vocabulary/*.tags.json');
        }
    });

    const watcher = vscode.workspace.createFileSystemWatcher('**/*.tags.json');
    watcher.onDidChange(() => loadLedger());
    watcher.onDidCreate(() => loadLedger());
    watcher.onDidDelete(() => loadLedger());

    context.subscriptions.push(
        watcher,
        vscode.languages.registerCompletionItemProvider('actionscript', provider, '[', '/'),
        vscode.languages.registerHoverProvider('actionscript', hover),
        vscode.commands.registerCommand('actionscript.reloadVocabulary', async () => {
            const count = await loadLedger();
            let total = 0;
            for (const list of ledger.tags.values()) {
                total += list.length;
            }
            vscode.window.showInformationMessage('어휘 원장 ' + count + '개 · 태그 ' + total
                + '개 · 조건 비교 ' + ledger.conditionMap.length + '가지를 읽었다');
        })
    );
}

function deactivate() { }

module.exports = { activate, deactivate };
