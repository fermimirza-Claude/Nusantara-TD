"""Uji mode tantangan (Event, Heroik, Besi) dengan simulator: python3 Tools/balance_sim/modes.py
Aturan harus sama dengan Live.Prepare / Live.EventStage. Lulus: tidak ada stage yang selalu kalah."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import sim, multiprocessing as mp, re
PAIR=[("Panah","Meriam"),("Panah","Pendekar"),("Dukun","Pendekar"),("Dukun","Meriam"),("Panah","Dukun")]
src=open(os.path.join(HERE,'../../Assets/NusantaraTD/Scripts/Meta/Live.cs'),encoding='utf-8').read()
EV=[(m[0],int(m[1]),re.findall(r'"(\w+)"',m[2])) for m in re.findall(r'new EventDef \{ id = "(\w+)".*?stage = (\d+), waves = 12,\s*pool = new\[\] \{([^}]*)\}',src,re.S)]
def j(a):
    mode,i,seed=a
    if mode=='event': _,si,pool=EV[i]
    else: si=i
    st=dict(sim.STAGES[si],normalMul=1.0)
    if mode=='event': st.update(pool=[p for p in pool],bossId=None,bossStage=False,waveCount=12); lives=20
    if mode=='heroik': st.update(waveCount=st['waveCount']+2,budgetMul=st['budgetMul']*1.15);lives=3
    if mode=='besi':
        lives=5; pr=PAIR[abs(((si//10+1)*100+si%10+1)*31+si)%5]
        st['normalMul']=.5 if si%10==9 and pr==('Panah','Dukun') else .85
    b=sim.Battle(st,1,sim.pusaka_for(max(si,15)),0 if mode=='event' else 1,hero_id=sim.hero_for(max(si,30),seed),seed=seed)
    b.lives=b.maxLives=lives
    if mode=='besi':
        b.petirT=b.balaT=1e9
        def ck(self=b):
            c={k:sum(t.kind==k for t in b.towers) for k in pr}
            if 'Pendekar' in pr: return 'Pendekar' if c['Pendekar']<len(b.lvl.paths)+1 and c['Pendekar']*2<len(b.towers) else [k for k in pr if k!='Pendekar'][0]
            return min(pr,key=c.get)
        b.choose_kind=ck
    w=b.run(); return a,w,max(0,b.lives)/lives
if __name__=='__main__':
    J=[('event',i,s) for i in range(len(EV)) for s in range(4)]+[(m,i,s) for m in('heroik','besi') for i in range(100) for s in range(3)]
    with mp.Pool() as p: R=p.map(j,J,chunksize=4)
    d={}
    for a,w,l in R: d.setdefault(a[:2],[]).append((w,l))
    for i,e in enumerate(EV): print(e[0],[ (int(w),round(l*100)) for w,l in d[('event',i)]])
    for m in('heroik','besi'):
        print(m,'menang/3 per stage'); 
        for c in range(10): print('  bab',c+1,[sum(w for w,_ in d[(m,c*10+k)]) for k in range(10)])
    kalah=[k for k,v in d.items() if not any(w for w,_ in v)]
    print('LULUS' if not kalah else 'GAGAL: selalu kalah di %s'%kalah); sys.exit(bool(kalah))
