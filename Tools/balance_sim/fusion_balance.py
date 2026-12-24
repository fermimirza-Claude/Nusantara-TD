"""Opt-in paired comparison: baseline four tower types versus six-tower elemental AI."""
import argparse
import sim
import fusion_profiles as fp

def support_checks():
    """Deterministic branch checks; independent from AI purchase frequency."""
    for kind in ("Gamelan","Bambu"):
        for branch in (1,2):
            b=sim.Battle(sim.STAGES[99],1,[],1,hero_id="none",seed=2)
            b.spawn("pocong",0,2)
            e=b.pending.pop()
            e.hp=e.maxhp=10000
            b.enemies.append(e)
            t=sim.Tower(kind,e.pos)
            t.level=5; t.branch=branch; t.cd=0
            t.elements=[2,6]; t.profile=fp.profile(t.elements)
            b.tick_tower(t)
            if kind=="Gamelan" and branch==1:
                assert e.hp==10000 and sim.ev(t.L,"buff")>.25 and sim.ev(t.L,"buffSpd")>0
            else:
                assert 0<e.hp<10000 and e.slowT>0, (kind,branch,e.hp,e.slowT)
            if kind=="Bambu" and branch==1: assert e.poisonT>0 and e.poisonDps>0
    print("Support branches: 4/4 passed")

def expedition_checks():
    # Conservative smoke: no hero, no weather bonus, no mid-run blessings.
    wins=0
    for i in (0,9,19,29,39):
        for seed in range(3):
            stage=dict(sim.STAGES[i],waveCount=12,endless=False,bossStage=False,bossId=None,normalMul=1.0)
            b=sim.Battle(stage,1,sim.pusaka_for(i),1,hero_id="none",seed=seed,elements=True)
            b.lives=b.maxLives=15
            b.gold=round(b.gold*1.25)
            wins+=int(b.run())
    print(f"Expedition conservative smoke: {wins}/15")
    assert wins>=12, "Expedition pacing regression"

def main():
    expedition_checks()
    support_checks()
    parser=argparse.ArgumentParser()
    parser.add_argument("--stage",type=int,nargs="+",default=[9,29,49,69,89,99])
    parser.add_argument("--seeds",type=int,default=2)
    args=parser.parse_args()
    for recipe in fp.RECIPES:
        p=fp.profile(recipe)
        assert 1<=p.damage<=1.18 and 1<=p.speed<=1.14 and 1<=p.range<=1.13
        assert p.stun<=.12 and p.slow<=.22 and p.burn<=.12 and p.armor<=.12
    print("stage,seed,base_win,fusion_win,base_lives,fusion_lives,purchases,gold_spent")
    count=0
    special={"Gamelan":0,"Bambu":0}
    regressions=0
    for si in args.stage:
        for seed in range(args.seeds):
            outcomes=[]
            for elements in (False,True):
                b=sim.Battle(dict(sim.STAGES[si],normalMul=1.0),1,sim.pusaka_for(si),1,hero_id="none",seed=1000+seed,elements=elements)
                won=b.run()
                outcomes.append((won,b))
            (w0,b0),(w1,b1)=outcomes
            assert b1.element_purchases <= 2*len(b1.towers)
            assert b1.element_spent >= 0
            count+=b1.element_purchases
            for k in special: special[k]+=sum(1 for t in b1.towers if t.kind==k)
            regressions += int(w0 and not w1)
            print(f"{si+1},{seed},{int(w0)},{int(w1)},{max(0,b0.lives)},{max(0,b1.lives)},{b1.element_purchases},{b1.element_spent}",flush=True)
    print("Total purchases:",count,"Special towers:",special)
    if regressions: raise SystemExit(f"{regressions} baseline-win/fusion-loss regressions")
if __name__=="__main__":
    main()



