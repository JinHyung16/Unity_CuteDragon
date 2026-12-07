# -*- coding: utf-8 -*-
import os
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
os.chdir(ROOT)
if not os.path.isdir('Library/GameData_Sheet'):
    raise SystemExit('Library/GameData_Sheet 가 없다. Unity 에서 Ctrl+G 로 Drive 시트를 먼저 받는다.')
import openpyxl, glob, os, re, io
CHECK={'Cd','Cdr','Dmg','Dps','Mul','Mult','Frac','Spd','Sec','Amp','Sup','Rof','Emp','Grav','Int','Orb',
       'Lv','Xp','Def','Bhole','Escf','Msl','Cnt','Idx','Num','Val','Cfg','Btn','Img','Vfx','Sfx','Prev','Cur','Tmp','Var','Obj','Elem','W','N','R'}
EXCL_PREFIX = ('_', '~', '#')
def words(n): return re.findall(r'[A-Z][a-z0-9]*|[a-z0-9]+', n)
low=[]; snake=[]; abbr=[]
for q in glob.glob('Library/GameData_Sheet/**/*.xlsx',recursive=True):
    b=os.path.basename(q)
    if b.startswith(EXCL_PREFIX): continue
    try: wb=openpyxl.load_workbook(q,read_only=True); ws=wb.active
    except Exception: continue
    t=ws.title
    it=ws.iter_rows(values_only=True)
    try: h=[str(x) if x else '' for x in next(it)]
    except StopIteration: continue
    for c in h:
        if not c or c.startswith(EXCL_PREFIX): continue
        if c[0].islower(): low.append(t+'.'+c)
        elif '_' in c: snake.append(t+'.'+c)
        for w in words(c):
            if w in CHECK: abbr.append(t+'.'+c+' <'+w+'>')
    wb.close()
for name,items in [('소문자 컬럼',low),('snake 컬럼',snake),('줄임말 컬럼',abbr)]:
    print('## %s %d' % (name,len(set(items))))
    for x in sorted(set(items)): print('   '+x)
