"""Opt-in paired comparison: existing AI supports four tower types; Gamelan/Bambu only analytic profiles."""
import argparse
import sim
import fusion_profiles as fp

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--stage",type=int,nargs="+",default=[9,29,49,69,89,99])
    parser.add_argument("--seeds",type=int,default=2)
    args=parser.parse_args()
    for recipe in fp.RECIPES:
        p=fp.profile(recipe)
        assert 1<=p.damage<=1.16 and 1<=p.speed<=1.14 and 1<=p.range<=1.12
        assert p.stun<=.12 and p.slow<=.18 and p.burn<=.12 and p.armor<=.10
    print("stage,seed,base_win,fusion_win,base_lives,fusion_lives,purchases,gold_spent")
    count=0
    regressions=0
    for si in args.stage:
        for seed in range(args.seeds):
            outcomes=[]
            for elements in (False,True):
                b=sim.Battle(sim.STAGES[si],1,sim.pusaka_for(si),1,hero_id="none",seed=1000+seed,elements=elements)
                won=b.run()
                outcomes.append((won,b))
            (w0,b0),(w1,b1)=outcomes
            assert b1.element_purchases <= 2*len(b1.towers)
            assert b1.element_spent >= 0
            count+=b1.element_purchases
            regressions += int(w0 and not w1)
            print(f"{si+1},{seed},{int(w0)},{int(w1)},{max(0,b0.lives)},{max(0,b1.lives)},{b1.element_purchases},{b1.element_spent}",flush=True)
    print("Total purchases:",count)
    if regressions: raise SystemExit(f"{regressions} baseline-win/fusion-loss regressions")
if __name__=="__main__":
    main()
