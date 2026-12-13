import datetime
import json
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import 도감굽기 as bake
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '게이트'))
import 도감검사

WATCH = [
    (bake.VAULT, ('.md',)),
    (bake.GAMEDATA, ('.json',)),
    (bake.ART, ('.png', '.meta')),
    (os.path.join(bake.PROJECT, 'Assets', 'Prefabs'), ('.prefab',)),
]
POLL = 5
QUIET = 4


def scan(root, exts):
    count, newest, stack = 0, 0.0, [root]
    while stack:
        try:
            with os.scandir(stack.pop()) as it:
                for e in it:
                    if e.is_dir(follow_symlinks=False):
                        stack.append(e.path)
                    elif e.name.endswith(exts):
                        count += 1
                        newest = max(newest, e.stat().st_mtime)
        except OSError:
            pass
    return count, newest


def stamp():
    total, newest = 0, 0.0
    for root, exts in WATCH:
        c, n = scan(root, exts)
        total += c
        newest = max(newest, n)
    return total, newest


def bar(done, total, label):
    width = 24
    fill = width * done // total
    print('\r  [' + '#' * fill + '.' * (width - fill) + '] ' + str(done) + '/' + str(total) + ' ' + label + ' ' * 12, end='', flush=True)


def run():
    start = time.time()
    steps = [
        ('기획서 글', lambda d: d.update(md=bake.md_files())),
        ('그림 목록', lambda d: d.update(art=bake.art_files())),
        ('엘피스 데이터', lambda d: d.update(elpis=bake.load('ElpisData.json'), attack=bake.load('ElpisAttackData.json'))),
        ('스테이지', lambda d: d.update(stage=bake.stage_pack())),
        ('엘피스 SD 조립', lambda d: d.update(sd=bake.sd_pack(d['elpis']))),
        ('스킬 데이터', lambda d: d.update(skill=bake.skill_pack())),
        ('파일 쓰기', None),
    ]
    data = {'at': datetime.datetime.now().strftime('%Y-%m-%d %H:%M')}
    for i, (label, fn) in enumerate(steps):
        bar(i, len(steps), label)
        if fn:
            fn(data)
    blob = json.dumps(data, ensure_ascii=False, separators=(',', ':')).replace('</', '<\\/')
    tag = '<script id="bake" type="application/json">' + blob + '</script>'
    with open(bake.PAGE, encoding='utf-8') as f:
        s = f.read()
    with open(bake.PAGE, 'w', encoding='utf-8', newline='') as f:
        f.write(bake.inject(s, tag))
    bar(len(steps), len(steps), '끝')
    errs = 도감검사.check(data)
    for e in errs:
        print('\n도감 깨짐:', e, end='')
    print('\n' + time.strftime('%H:%M:%S'), '도감 검사', ('오류 ' + str(len(errs)) + '건, 위 줄을 고쳐야 도감이 제대로 뜬다') if errs else '통과', flush=True)
    print(time.strftime('%H:%M:%S'), '구움 글', len(data['md']), '그림', len(data['art']), '(' + str(round(time.time() - start, 1)) + '초)', flush=True)


def main():
    print('보관함, 게임 데이터, 그림, 프리팹이 바뀔 때마다 CuteDragon.html 을 다시 굽는다. 창을 닫으면 멈춘다.', flush=True)
    run()
    last = stamp()
    print('감시 중. 바뀌면 여기에 진행이 뜬다.', flush=True)
    while True:
        time.sleep(POLL)
        now = stamp()
        if now == last:
            continue
        print('\n' + time.strftime('%H:%M:%S'), '변경 감지. 변경이 멈추길 기다린다.', flush=True)
        waited = 0
        while True:
            time.sleep(QUIET)
            waited += QUIET
            again = stamp()
            print('\r  기다리는 중 ' + str(waited) + '초' + ' ' * 10, end='', flush=True)
            if again == now:
                break
            now = again
        print()
        try:
            run()
        except Exception as e:
            print('\n' + time.strftime('%H:%M:%S'), '굽기 실패', e, flush=True)
        last = stamp()
        print('감시 중.', flush=True)


if __name__ == '__main__':
    main()
