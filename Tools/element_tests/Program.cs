using System;
using System.Linq;
using NusantaraTD;

int count = 0;
void Check(bool ok, string label) { if (!ok) throw new Exception(label); count++; }
Check(ElementCatalog.All.Count == 216, "216 recipes");
Check(ElementCatalog.All.Count(x => x.IsFusion) == 168, "168 fusions");
Check(ElementCatalog.All.Select(x => x.Id).Distinct().Count() == 216, "Unique IDs");
foreach (var x in ElementCatalog.All) {
    Check(ElementCatalog.TryGet(x.TowerId, x.First, x.Second, out var f) && f == x, "Canonical lookup");
    Check(ElementCatalog.TryGet(x.TowerId, x.Second, x.First, out var reverse) && reverse == x, "Symmetry");
    Check(ElementCatalog.DiscoveryKey(x) == "element:" + x.Id, "Discovery");
    var p = new ElementProfile(x.First,x.Second);
    var q = new ElementProfile(x.Second,x.First);
    Check(p.Equals(q), "Profile symmetry");
    Check(p.Damage >= 1f && p.Damage <= 1.18f && p.Speed >= 1f && p.Speed <= 1.14f && p.Range <= 1.13f, "Stat budget");
    Check(p.Stun <= .12f && p.Slow <= .22f && p.Burn <= .12f && p.Shock <= .10f && p.Purify <= .16f && p.Curse <= .10f && p.Armor <= .12f, "Effect budget");
}
Check(!ElementCatalog.TryGet("panah", TowerElement.Fire, TowerElement.Fire, out _), "No duplicate elements");
Check(!ElementCatalog.TryGet("invalid", TowerElement.Fire, TowerElement.Water, out _), "No unknown tower");
Check(!ElementCatalog.TryGet("panah", (TowerElement)99, TowerElement.Water, out _), "No invalid enum");
Check(ElementProfile.Cost(70,false)==52 && ElementProfile.Cost(70,true)==88,"Banker rounding");
Check(ElementCatalog.TryGet("panah",TowerElement.Fire,TowerElement.Water,out var old) && old.Id=="panah:1:2" && old.TitleId=="Panah Uap", "Legacy key and name");
Check(ElementCatalog.TryGet("meriam",TowerElement.Light,TowerElement.Dark,out var eclipse)&&eclipse.TitleId=="Meriam Gerhana","Eclipse");
for(int found=0;found<=36;found++) for(int branch=0;branch<3;branch++) for(int tier=0;tier<=3;tier++){
    int rank=TowerMastery.Rank(found,branch,tier);
    Check(rank>=0 && rank<=tier && (rank==0||found>=TowerMastery.Required(branch,rank)), "Mastery rank bounds");
    Check(TowerMastery.Multiplier(rank)>=1 && TowerMastery.Multiplier(rank)<=1.03f, "Mastery power budget");
    Check(TowerMastery.CanUnlock(found,branch,rank)==(rank<3&&found>=TowerMastery.Required(branch,rank+1)), "Mastery unlock");
}
Check(!TowerMastery.CanUnlock(36,99,0),"Invalid mastery branch");
for(int i=0;i<ReplayMilestones.Count;i++){
    Check(!ReplayMilestones.Eligible(ReplayMilestones.Target(i)-1,i,0),"Milestone not early");
    Check(ReplayMilestones.Eligible(ReplayMilestones.Target(i),i,0),"Milestone exact");
    Check(!ReplayMilestones.Eligible(999,i,1),"No duplicate milestone");
}
Check(ReplayMilestones.Key("week",0)=="weekbonus:week","Legacy reward key");
Check(BossPhaseRules.Phase(.66f,1)==2&&BossPhaseRules.Phase(.33f,2)==3&&BossPhaseRules.Phase(.9f,3)==3,"Boss thresholds");
foreach(var recipe in ElementCatalog.All) Check(PusakaLore.Recipe(recipe,false).Length>0&&PusakaLore.Recipe(recipe,true).Length>0,"Lore bilingual");
foreach(var pair in new[]{(1,6),(2,5),(7,8),(3,4)}){
    int a=ElementReaction.Mask((TowerElement)pair.Item1,TowerElement.None),b=ElementReaction.Mask((TowerElement)pair.Item2,TowerElement.None);
    Check(ElementReaction.Kind(a,b)>0&&ElementReaction.Kind(a,b)==ElementReaction.Kind(b,a),"Symmetric reaction");
    Check(ElementReaction.Kind(a,a)==0,"No self element reaction");
}
var bosses=new[]{"begu_ganjang","cindaku","buaya_putih","nyi_blorong","buto_ijo","singa_barong","raja_genderuwo","calon_arang","raja_kuyang","parakang","suanggi"};
Check(bosses.Select(x=>BossSignature.For(x).NameId).Distinct().Count()==bosses.Length,"Unique signatures");
foreach(var id in bosses){var sig=BossSignature.For(id);Check(sig.Shield<=.035f&&sig.Heal<=.02f&&sig.Haste<=.065f,"Boss budget");}
int triples=0;
for(int a=1;a<=8;a++)for(int b=a+1;b<=8;b++)for(int c=b+1;c<=8;c++){
    int x=LegendaryFusion.Kind((TowerElement)a,(TowerElement)b,(TowerElement)c);
    Check(x==LegendaryFusion.Kind((TowerElement)c,(TowerElement)a,(TowerElement)b),"Legendary order");
    if(x>0)triples++;
}
Check(triples==4,"Only four legendary recipes");
Check(LegendaryFusion.Kind(TowerElement.Fire,TowerElement.Fire,TowerElement.Earth)==0,"No duplicate triple");
for(int w=0;w<=4;w++)for(int m=0;m<512;m++)Check(ElementWeather.Damage(w,m)>=1f&&ElementWeather.Damage(w,m)<=1.05f,"Weather budget");
for(int choice=0;choice<3;choice++)foreach(bool wild in new[]{false,true}){
    string code=ExpeditionCode.Encode("2028-02-29",choice,wild);
    Check(ExpeditionCode.TryDecode(code,out var day,out var decoded,out var route)&&day=="2028-02-29"&&decoded==choice&&route==wild,"Replay round trip");
}
foreach(string invalid in new[]{"NTD2-20280229-1","NTD1-20270229-1","NTD1-20280229-7","NTD1-20280229-03",""})
    Check(!ExpeditionCode.TryDecode(invalid,out _,out _,out _),"Invalid replay rejected");
Console.WriteLine($"{count} element catalogue assertions passed");


