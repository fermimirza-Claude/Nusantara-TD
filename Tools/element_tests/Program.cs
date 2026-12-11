using System;
using System.Linq;
using NusantaraTD;

int count = 0;
void Check(bool ok, string label) { if (!ok) throw new Exception(label); count++; }
Check(ElementCatalog.All.Count == 60, "60 recipes");
Check(ElementCatalog.All.Count(x => x.IsFusion) == 36, "36 fusions");
Check(ElementCatalog.All.Select(x => x.Id).Distinct().Count() == 60, "Unique IDs");
foreach (var x in ElementCatalog.All) {
    Check(ElementCatalog.TryGet(x.TowerId, x.First, x.Second, out var f) && f == x, "Canonical lookup");
    Check(ElementCatalog.TryGet(x.TowerId, x.Second, x.First, out var reverse) && reverse == x, "Symmetry");
    Check(ElementCatalog.DiscoveryKey(x) == "element:" + x.Id, "Discovery");
    var p = new ElementProfile(x.First,x.Second);
    var q = new ElementProfile(x.Second,x.First);
    Check(p.Equals(q), "Profile symmetry");
    Check(p.Damage >= 1f && p.Damage <= 1.16f && p.Speed >= 1f && p.Speed <= 1.14f && p.Range <= 1.12f, "Stat budget");
    Check(p.Stun <= .12f && p.Slow <= .18f && p.Burn <= .12f && p.Armor <= .10f, "Effect budget");
}
Check(!ElementCatalog.TryGet("panah", TowerElement.Fire, TowerElement.Fire, out _), "No duplicate elements");
Check(!ElementCatalog.TryGet("invalid", TowerElement.Fire, TowerElement.Water, out _), "No unknown tower");
Check(!ElementCatalog.TryGet("panah", (TowerElement)99, TowerElement.Water, out _), "No invalid enum");
Check(ElementProfile.Cost(70,false)==52 && ElementProfile.Cost(70,true)==88,"Banker rounding");
Console.WriteLine($"{count} element catalogue assertions passed");
