import csv,collections,statistics as st,sys
t=sys.argv[1]
rows=list(csv.DictReader(open('run/out/%s_waves.tsv'%t,encoding='utf8'),delimiter='\t'))
d=collections.defaultdict(list)
for r in rows: d[int(r['wave'])].append(float(r['duration']))
print({k:round(st.mean(v),1) for k,v in sorted(d.items())})
runs=list(csv.DictReader(open('run/out/%s_runs.tsv'%t,encoding='utf8'),delimiter='\t'))
print('total',round(st.mean(float(r['seconds']) for r in runs),1),len(runs))
