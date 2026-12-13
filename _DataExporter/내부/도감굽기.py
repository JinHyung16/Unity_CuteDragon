import datetime
import json
import math
import os
import re
import struct

def _vault():
    p = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'CLAUDE.md')
    with open(p, encoding='utf-8-sig') as f:
        m = re.search(r'^볼트 경로:[ \t]*(\S.*?)[ \t]*$', f.read(), re.M)
    return os.path.join(m.group(1).strip('`"'), '10 프로젝트', 'CuteDragon') if m else ''


VAULT = _vault()
if not VAULT:
    raise SystemExit('CLAUDE.md 의 「볼트 경로:」 가 비어 있다')

PROJECT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
PAGE = os.path.join(VAULT, '첨부', 'CuteDragon.html')
ART = os.path.join(PROJECT, 'Assets', '_Art')
GAMEDATA = os.path.join(PROJECT, 'Assets', 'GameData')
MD_DIRS = ['기획/엘피스/엘피스 목록', '기획/몬스터']
BAKE_PAT = re.compile(r'<script id="bake" type="application/json">.*?</script>', re.S)


def md_files():
    md = {}
    for d in MD_DIRS:
        root = os.path.join(VAULT, d.replace('/', os.sep))
        for base, _, names in os.walk(root):
            for n in names:
                if n.endswith('.md'):
                    rel = os.path.relpath(os.path.join(base, n), VAULT).replace(os.sep, '/')
                    with open(os.path.join(base, n), encoding='utf-8-sig') as f:
                        md[rel] = f.read()
    return md


def art_files():
    art = []
    for base, _, names in os.walk(ART):
        for n in names:
            if n.endswith('.png'):
                p = os.path.join(base, n)
                art.append([os.path.relpath(p, ART).replace(os.sep, '/'), os.path.getsize(p)])
    art.sort()
    return art


def load(name):
    with open(os.path.join(GAMEDATA, name), encoding='utf-8-sig') as f:
        return json.load(f)


def pick(name, keys):
    return [{k: r.get(k) for k in keys} for r in load(name)]


def stage_pack():
    return {
        'stage': pick('StageData.json', ['Id', 'FormationColumns', 'FormationGapX', 'FormationGapY', 'LegionBossId', 'MinPlayerHealthFraction']),
        'phase': pick('StagePhaseData.json', ['Id', 'StageId', 'PhaseNumber', 'PhaseType', 'Size', 'GroupSize', 'GroupIntervalMinSeconds', 'GroupIntervalMaxSeconds', 'HpMultiplier', 'FormationType', 'DivisionBossCount']),
        'form': load('FormationData.json'),
        'fcfg': load('FormationConfigData.json')[0],
        'ecfg': pick('EnemyConfigData.json', ['BulletSpeed'])[0],
        'far': load('MeteorConfigData.json')[0]['BackgroundFarSeconds'],
        'floor': load('StageMapData.json')[0]['FloorScroll'],
        'zone': pick('ZoneData.json', ['Id', 'HpMultiplier', 'BossHpMultiplier', 'PlayerBodyMaxHealthFraction']),
        'pdmg': pick('CombatConfigData.json', ['PlayerShotDamageBase', 'PlayerShotDamageGrowthPerStage', 'PlayerBodyDamageMultiplier', 'PlayerApostleDamageMultiplier', 'PlayerHitInvulnerableSeconds'])[0],
        'legion': pick('LegionBossData.json', ['Id', 'HpMultiplier']),
        'wave': pick('WaveConfigData.json', ['MaxActiveGroupCount', 'RedescendDelaySeconds'])[0],
        'show': load('StageConfigData.json')[0]['RemainingEnemyShowCount'],
        'weight': pick('StagePhaseEnemyWeightData.json', ['StagePhaseId', 'EnemyType', 'Weight']),
        'stat': pick('EnemyStatData.json', ['EnemyType', 'Radius', 'Speed', 'Hp']),
        'enemy': pick('EnemyData.json', ['EnemyType', 'StatEnemyType', 'AttackId', 'MoveType', 'PrefabPath']),
        'attack': pick('EnemyAttackData.json', ['Id', 'FireIntervalMin', 'FireIntervalMax']),
        'scale': load('StageScalingConfigData.json')[0],
    }


DOC_PAT = re.compile(r'^--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=^--- !u!|\Z)', re.S | re.M)
PIVOTS = {0: (.5, .5), 1: (0, 1), 2: (.5, 1), 3: (1, 1), 4: (0, .5), 5: (1, .5), 6: (0, 0), 7: (.5, 0), 8: (1, 0)}


def vec(body, key):
    m = re.search(key + r': \{([^}]*)\}', body)
    return {k.strip(): float(v) for k, v in (p.split(':') for p in m.group(1).split(','))} if m else {}


def ref(body, key):
    m = re.search(key + r': \{fileID: (-?\d+)', body)
    return m.group(1) if m else '0'


def sprite_index():
    index = {}
    for base, _, names in os.walk(ART):
        for n in names:
            if n.endswith('.png.meta'):
                with open(os.path.join(base, n), encoding='utf-8') as f:
                    meta = f.read()
                guid = re.search(r'^guid: (\w+)', meta, re.M)
                if guid:
                    index[guid.group(1)] = (os.path.join(base, n[:-5]), meta)
    return index


def sd_parts(prefab, index):
    # shortcut: 쉬는 자세의 Single 스프라이트만 조립한다(본 변형과 Multiple 은 건너뜀), 자세가 어긋나 보이면 유니티에서 구운 그림으로 바꾼다
    with open(prefab, encoding='utf-8') as f:
        docs = {fid: (cls, body) for cls, fid, body in DOC_PAT.findall(f.read())}
    tf = {ref(b, 'm_GameObject'): b for c, b in docs.values() if c == '4'}
    by_id = {fid: b for fid, (c, b) in docs.items() if c == '4'}

    def world(go):
        mat, body, live = (1, 0, 0, 1, 0, 0), tf.get(go), True
        while body:
            owner = docs.get(ref(body, 'm_GameObject'), ('', ''))[1]
            live = live and 'm_IsActive: 1' in owner
            q, p, s = vec(body, 'm_LocalRotation'), vec(body, 'm_LocalPosition'), vec(body, 'm_LocalScale')
            ang = 2 * math.atan2(q.get('z', 0), q.get('w', 1))
            co, si, sx, sy = math.cos(ang), math.sin(ang), s.get('x', 1), s.get('y', 1)
            a, b, c, d, e, f2 = co * sx, si * sx, -si * sy, co * sy, p.get('x', 0), p.get('y', 0)
            m = mat
            mat = (a * m[0] + c * m[1], b * m[0] + d * m[1], a * m[2] + c * m[3], b * m[2] + d * m[3], a * m[4] + c * m[5] + e, b * m[4] + d * m[5] + f2)
            body = by_id.get(ref(body, 'm_Father'))
        return mat, live

    parts = []
    for seq, (cls, body) in enumerate(docs.values()):
        if cls != '212' or 'm_Enabled: 1' not in body:
            continue
        guid = re.search(r'm_Sprite: \{fileID: (-?\d+), guid: (\w+)', body)
        hit = index.get(guid.group(2)) if guid else None
        if not hit:
            continue
        (a, b, c, d, e, f2), live = world(ref(body, 'm_GameObject'))
        if not live:
            continue
        with open(hit[0], 'rb') as f:
            tw, th = struct.unpack('>II', f.read(24)[16:24])
        cut = re.search(r'rect:\s+serializedVersion: \d+\s+x: ([\d.]+)\s+y: ([\d.]+)\s+width: ([\d.]+)\s+height: ([\d.]+)\s+alignment: (\d+)\s+pivot: \{([^}]*)\}(?:(?!rect:).)*?internalID: ' + guid.group(1) + r'\n', hit[1], re.S)
        if cut:
            sx, w, h, align = float(cut.group(1)), float(cut.group(3)), float(cut.group(4)), int(cut.group(5))
            sy, custom = th - float(cut.group(2)) - h, 'pivot: {' + cut.group(6) + '}'
        elif 'spriteMode: 1' in hit[1]:
            sx, sy, w, h, align, custom = 0, 0, tw, th, int(re.search(r'^  alignment: (\d+)', hit[1], re.M).group(1)), hit[1].replace('spritePivot', 'pivot')
        else:
            continue
        pv = vec(custom, 'pivot') if align == 9 else dict(zip('xy', PIVOTS.get(align, (.5, .5))))
        ppu = float(re.search(r'spritePixelsToUnits: ([\d.]+)', hit[1]).group(1))
        if 'm_FlipX: 1' in body:
            a, b = -a, -b
        px, py = pv['x'] * w, pv['y'] * h
        order = int(re.search(r'm_SortingOrder: (-?\d+)', body).group(1))
        mat = [a / ppu, -b / ppu, -c / ppu, d / ppu, (-a * px + c * (h - py)) / ppu + e, -((-b * px + d * (h - py)) / ppu + f2)]
        parts.append((order, seq, [os.path.relpath(hit[0], ART).replace(os.sep, '/'), sx, sy, w, h] + [round(v, 5) for v in mat]))
    return [p[2] for p in sorted(parts, key=lambda p: p[:2])]


def sd_pack(elpis):
    index, out = sprite_index(), {}
    for e in elpis:
        prefab = os.path.join(PROJECT, 'Assets', 'Prefabs', *((e.get('PrefabPath') or '').split('/'))) + '.prefab'
        if os.path.isfile(prefab):
            out[e['Id']] = sd_parts(prefab, index)
    return out


def skill_pack():
    up = {u['Id']: u['AugmentKindType'] for u in load('SkillUpgradeData.json')}
    bt_vals = load('SkillBreakthroughValueData.json')
    stat, cfg = load('ElpisStatConfigData.json')[0], load('AugmentConfigData.json')[0]
    return {
        'skills': pick('SkillData.json', ['Id', 'Name', 'MethodPath', 'SkillGradeType', 'ColorType', 'IconPath']),
        'values': pick('SkillValueData.json', ['SkillId', 'AugmentValueType', 'Value']),
        'up': [[up.get(v['SkillUpgradeId']), v['AugmentValueType'], v['ValueOperationType'], v['Value']] for v in load('SkillUpgradeValueData.json')],
        'bt': [{'kind': b['AugmentKindType'], 'name': b['Name'], 'vals': [[v['AugmentValueType'], v['ValueOperationType'], v['Value']] for v in bt_vals if v['SkillBreakthroughType'] == b['SkillBreakthroughType']]}
               for b in load('SkillBreakthroughData.json') if not b.get('UnlockLevel') and b.get('BreakthroughStep') == 1],
        'own': pick('AugmentSkillData.json', ['SkillId', 'FirstClearStageNumber']),
        'excl': pick('ExclusiveWeaponData.json', ['ElpisId', 'SkillId']),
        'aug': pick('AugmentValueData.json', ['AugmentKindType', 'AugmentValueType', 'BaseValue', 'StageValue']),
        'cfg': {k: cfg.get(k) for k in ['FirstWaveLevelUps', 'LevelUpsPerWave', 'SkillSlotCount', 'StartSkillSlotCount', 'SkillSlotUnlockLevelStep', 'SkillWeight', 'SkillUpgradeWeight', 'UtilAugmentWeight', 'SubAugmentWeight', 'UtilAugmentCount', 'SubAugmentCount', 'FirstWaveLevelUpKillFraction']},
        'atk': stat['BaseFirepower'] * stat['DamagePerFirepower'] / stat['BaseShotsPerSecond'],
        'sps': stat['BaseShotsPerSecond'],
        'hp': stat['BaseMaxHp'],
    }


def bake_tag():
    data = {'at': datetime.datetime.now().strftime('%Y-%m-%d %H:%M'), 'elpis': load('ElpisData.json'), 'md': md_files(), 'art': art_files(), 'attack': load('ElpisAttackData.json'), 'stage': stage_pack()}
    data['sd'] = sd_pack(data['elpis'])
    data['skill'] = skill_pack()
    blob = json.dumps(data, ensure_ascii=False, separators=(',', ':')).replace('</', '<\\/')
    return '<script id="bake" type="application/json">' + blob + '</script>', data


def inject(html, tag):
    if BAKE_PAT.search(html):
        return BAKE_PAT.sub(lambda m: tag, html, count=1)
    return html.replace('<template id="page-chars">', tag + '\n<template id="page-chars">', 1)


if __name__ == '__main__':
    tag, data = bake_tag()
    with open(PAGE, encoding='utf-8') as f:
        s = f.read()
    with open(PAGE, 'w', encoding='utf-8', newline='') as f:
        f.write(inject(s, tag))
    print('구움', data['at'], '글', len(data['md']), '그림', len(data['art']))
