using System; using System.Collections.Generic; using NusantaraTD;
static class T {
  static int fails = 0;
  static void Ok(bool c, string n) { Console.WriteLine((c ? "LULUS " : "GAGAL ") + n); if (!c) fails++; }
  static SaveData D(int[] stars, int kepeng, long at) { var d = new SaveData { stars = stars, bestDiff = new int[stars.Length], kepeng = kepeng, savedAtUtc = at, saveCounter = (int)(at % 1000) }; for (int i=0;i<stars.Length;i++) d.bestDiff[i] = stars[i]>0?0:-1; return d; }
  static bool Valid(SaveData d) { int earned=0; foreach (var s in d.stars) earned+=s; return d.upgrades.Count <= earned; } // 1 bintang per pusaka (uji)
  static int Main() {
    // 1. Instal ulang: lokal baru (belum pernah sinkron) vs cloud berprogres -> progres & kepeng dari cloud
    var fresh = D(new int[9], 100, 900); fresh.sfx = false;
    var cloud = D(new[]{3,3,2,0,0,0,0,0,0}, 740, 500); cloud.unlockedStage = 3; cloud.heroes.Add("srikandi"); cloud.selectedHero="srikandi"; cloud.upgrades.Add("panah1"); cloud.syncId="c1"; cloud.sfx = true;
    var r = SaveMerge.Merge(fresh, cloud, Valid);
    Ok(r.stars[0]==3 && r.stars[2]==2 && r.unlockedStage==3, "instal ulang: bintang & stage dipulihkan");
    Ok(r.kepeng==740 && r.selectedHero=="srikandi" && r.heroes.Contains("srikandi"), "instal ulang: kepeng & hero dari cloud");
    Ok(r.sfx==false, "setelan perangkat tetap milik lokal");
    Ok(r.cloudDirty && r.lastSyncId=="c1", "hasil gabungan ditandai untuk dikirim");
    // 1b. Kirim gagal setelah gabung, pemain belanja, lalu dicoba lagi -> cloud tak berubah = fast-forward
    var r1 = r.Clone(); r1.kepeng = 40; r1.savedAtUtc = 950;
    Ok(ReferenceEquals(SaveMerge.Merge(r1, cloud, Valid), r1), "coba ulang setelah gagal kirim: belanja tidak tertimpa");
    // 2. Fast-forward: cloud belum berubah sejak sinkron terakhir -> lokal apa adanya (termasuk kepeng berkurang)
    var loc = D(new[]{3,3,3,1,0,0,0,0,0}, 200, 2000); loc.lastSyncId="c1";
    r = SaveMerge.Merge(loc, cloud, Valid);
    Ok(ReferenceEquals(r, loc), "fast-forward: lokal dipakai utuh (belanja offline tidak hilang)");
    // 3. Dua HP: keduanya maju sejak sinkron terakhir -> progres max, kepeng dari yang terbaru
    var a = D(new[]{3,2,0,0,0,0,0,0,0}, 300, 3000); a.lastSyncId="c0"; a.heroXpIds.Add("gatotkaca"); a.heroXp.Add(500); a.seen.Add("pocong");
    var b = D(new[]{1,3,3,0,0,0,0,0,0}, 900, 4000); b.syncId="c9"; b.heroXpIds.Add("gatotkaca"); b.heroXp.Add(300); b.heroXpIds.Add("pitung"); b.heroXp.Add(50); b.heroes.Add("pitung"); b.seen.Add("tuyul"); b.unlockedStage=3;
    r = SaveMerge.Merge(a, b, Valid);
    Ok(r.stars[0]==3 && r.stars[1]==3 && r.stars[2]==3, "dua HP: bintang per stage diambil terbesar");
    Ok(r.kepeng==900, "dua HP: kepeng dari simpanan terbaru (cloud)");
    Ok(r.heroXp[r.heroXpIds.IndexOf("gatotkaca")]==500 && r.heroXpIds.Contains("pitung"), "dua HP: XP hero terbesar per hero");
    Ok(r.seen.Contains("pocong") && r.seen.Contains("tuyul") && r.heroes.Contains("pitung"), "dua HP: bestiari & hero digabung");
    var a2 = a.Clone(); a2.savedAtUtc = 5000; r = SaveMerge.Merge(a2, b, Valid); Ok(r.kepeng==300, "dua HP: lokal lebih baru -> kepeng lokal");
    // 4. Pusaka: gabungan melebihi bintang -> pakai milik simpanan dominan
    var u1 = D(new[]{1,0,0,0,0,0,0,0,0}, 0, 6000); u1.lastSyncId="x"; u1.upgrades.Add("panah1");
    var u2 = D(new[]{1,0,0,0,0,0,0,0,0}, 0, 5000); u2.syncId="y"; u2.upgrades.Add("meriam1");
    r = SaveMerge.Merge(u1, u2, Valid);
    Ok(r.upgrades.Count==1 && r.upgrades[0]=="panah1", "Pusaka tidak sah setelah digabung -> milik simpanan terbaru");
    // 5. Reset (epoch): reset di HP ini menang atas progres lama di cloud; reset di HP lain juga berlaku di sini
    var reset = D(new int[9], 100, 7000); reset.epoch = 99; reset.lastSyncId="c1";
    r = SaveMerge.Merge(reset, cloud, Valid); Ok(ReferenceEquals(r, reset), "reset lokal menimpa cloud lama");
    var cloudReset = D(new int[9], 100, 100); cloudReset.epoch = 99; cloudReset.syncId="z";
    r = SaveMerge.Merge(loc, cloudReset, Valid); Ok(r.stars[0]==0 && r.epoch==99 && r.sfx==loc.sfx, "reset dari HP lain diterapkan, setelan tetap");
    // 6. Panjang array berbeda (stage baru ditambah di update)
    var shortC = D(new[]{3,3}, 0, 1); shortC.syncId="s";
    r = SaveMerge.Merge(D(new int[9], 0, 2), shortC, Valid); Ok(r.stars.Length==9 && r.bestDiff[8]==-1 && r.stars[1]==3, "jumlah stage berbeda aman");
    // 7. Codec
    string j = "{\"kepeng\":5}"; string enc = SaveCodec.Encode(j);
    Ok(SaveCodec.TryDecode(enc, out var o) && o==j, "codec: encode/decode");
    Ok(!SaveCodec.TryDecode(enc.Substring(0, enc.Length-2), out _), "codec: file terpotong ditolak");
    Ok(!SaveCodec.TryDecode(enc.Replace("5","6"), out _), "codec: isi berubah ditolak (checksum)");
    Ok(SaveCodec.TryDecode(j, out var o2) && o2==j, "codec: JSON lama PlayerPrefs diterima");
    // 8. Clone dalam
    var c0 = cloud.Clone(); c0.stars[0]=0; c0.heroes.Add("x"); Ok(cloud.stars[0]==3 && !cloud.heroes.Contains("x"), "Clone tidak berbagi array/list");
    // 9. v3: tantangan, penghitung, pencapaian, skin, masuk harian
    var va = D(new int[9], 100, 8000); va.lastSyncId="c0"; va.heroic=new[]{1,0}; va.statIds.Add("kill"); va.statVals.Add(500); va.achDone.Add("a1"); va.skins.Add("emas"); va.loginLast="2026-12-09"; va.loginStreak=4;
    var vb = D(new int[9], 100, 9000); vb.syncId="c7"; vb.iron=new[]{0,1,1}; vb.statIds.Add("kill"); vb.statVals.Add(300); vb.statIds.Add("relic:rencong"); vb.statVals.Add(2); vb.achDone.Add("a2"); vb.skins.Add("bayang"); vb.loginLast="2026-12-08"; vb.loginStreak=3;
    r = SaveMerge.Merge(va, vb, Valid);
    Ok(r.heroic[0]==1 && r.iron.Length==3 && r.iron[2]==1, "v3: Heroik/Besi digabung (terbesar)");
    Ok(r.statVals[r.statIds.IndexOf("kill")]==500 && r.statIds.Contains("relic:rencong"), "v3: penghitung terbesar per kunci");
    Ok(r.achDone.Contains("a1") && r.achDone.Contains("a2") && r.skins.Contains("emas") && r.skins.Contains("bayang"), "v3: pencapaian & skin digabung");
    Ok(r.loginLast=="2026-12-09" && r.loginStreak==4, "v3: masuk harian dari tanggal terbaru");
    var vc = va.Clone(); vc.statVals[0]=1; vc.skins.Add("x"); Ok(va.statVals[0]==500 && !va.skins.Contains("x"), "v3: Clone tidak berbagi list baru");
    Console.WriteLine(fails==0 ? "SEMUA LULUS" : fails+" GAGAL");
    return fails;
  }
}
