using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    public enum DamageType { Fisik, Magis, Murni }
    public enum TowerKind { Panah, Meriam, Dukun, Pendekar, Gamelan, Bambu }
    public enum TargetMode { Pertama, Terakhir, Terkuat, Terdekat }
    /// <summary>Mekanik jurus hero. Angka tiap hero: skillPower, skillRadius, skillDuration, skillCount (lihat Hero.UseSkill).</summary>
    public enum HeroSkill
    {
        HantamanBumi,   // damage area + pingsan
        HujanPanah,     // hujan proyektil di kerumunan terpadat
        GolokKilat,     // melesat menebas beberapa musuh lalu kembali ke pos
        Semangat,       // menara dalam radius: damage +skillPower% selama durasi
        Penyembuhan,    // pulihkan HP prajurit & hero dalam radius (skillCount 2: juga melukai musuh dengan sihir)
        Kutukan,        // semua musuh dalam radius membatu (pingsan) + damage sihir
        Panggil,        // memanggil skillCount sekutu (HP = skillPower) selama durasi
        Rezeki,         // langsung mendapat emas = skillPower
        Perangkap,      // zona di jalur: perlambat 50% + racun skillPower/dtk
        Tameng,         // kebal selama durasi, serangan x2, musuh di sekitar diperlambat
        Pusaran,        // berputar: damage skillPower tiap 0,3 dtk ke musuh dalam radius
        Ombak,          // gelombang mendorong musuh mundur skillPower petak sepanjang jalur
        Tikaman         // tikaman murni ke skillCount musuh ber-HP terbesar dalam radius
    }
    public enum Difficulty { Santai = 0, Normal = 1, Neraka = 2 }

    /// <summary>Statistik satu level menara. Level 1-3 = jalur dasar, level 4-5 = cabang A atau B.</summary>
    public class TowerLevel
    {
        public string name;
        public string desc;
        public int cost;
        public float damage;
        public float interval = 1f;
        public float range = 3f;
        public float splash;        // radius ledakan (meriam)
        public int chains;          // jumlah lompatan petir
        public float slow;          // 0..1 pengurangan kecepatan
        public float slowDur;
        public float poisonDps;
        public float poisonDur;
        public float critChance;
        public float critMult = 1f;
        public float burnDps;       // genangan api di tanah
        public float burnDur;
        public float stunChance;
        public float stunDur;
        public int freezeEvery;     // setiap serangan ke-N membekukan target
        public float freezeDur;
        // Padepokan (barak)
        public int soldiers;
        public float soldierHp;
        public float soldierDmg;
        public float soldierArmor;
        public float soldierInterval = 1f;
        public float soldierRegen = 4f;
        // Gamelan (pendukung): aura untuk menara lain di jangkauan
        public float buff;          // +damage (pecahan)
        public float buffSpd;       // +kecepatan serang (pecahan)
    }

    public class TowerDef
    {
        public TowerKind kind;
        public string id;
        public string name;
        public string desc;
        public DamageType dmgType;
        public bool hitsAir;
        public bool hitsGround = true;
        public int unlockStage;           // menara baru: terbuka setelah stage ini tercapai (Meta.Data.unlockedStage)
        public string unlockText;
        public TowerLevel[] baseLevels;   // 3 level
        public TowerLevel[] branchA;      // 2 level
        public TowerLevel[] branchB;      // 2 level
        public Color color;

        /// <summary>Menara baru terkunci sampai pemain mencapai stage tertentu.</summary>
        public bool Unlocked => unlockStage <= 0 || (Meta.Data != null && Meta.Data.unlockedStage >= unlockStage);

        public TowerLevel Get(int level, int branch)
        {
            if (level <= 3) return baseLevels[Mathf.Clamp(level - 1, 0, 2)];
            var b = branch == 2 ? branchB : branchA;
            return b[Mathf.Clamp(level - 4, 0, 1)];
        }
    }

    public class EnemyDef
    {
        public string id;
        public string name;
        public string lore;
        public string model;
        public float hp = 100;
        public float speed = 1.4f;
        public float armor;          // 0..0.9 mengurangi damage fisik
        public float mres;           // 0..0.9 mengurangi damage magis
        public int bounty = 8;
        public int lives = 1;
        public int threat = 8;
        public bool flying;
        public bool boss;
        public float size = 1f;
        public float meleeDmg = 4;
        public float meleeInterval = 1f;
        // kemampuan khusus
        public float healAmount, healRadius, healInterval;
        public string spawnId; public int spawnCount; public float spawnInterval;
        public float regen;
        public string splitId; public int splitCount;
        public float dodge;
        public float shield, shieldInterval;
        public float enrageAt;       // persentase HP saat mengamuk (lebih cepat)
        public float stompDmg, stompRadius, stompInterval, stompStun;
        public int stealGold;
        // perilaku musuh daerah (Tools/balance_sim memodelkan semuanya)
        public float hideEvery, hideDur;          // Orang Bunian: menghilang berkala, tak bisa dibidik, dihadang, atau dilukai
        public bool steadfast;                    // Antu Banyu: kebal lambat & pingsan
        public float blastDmg, blastRadius;       // Kemamang: meledak saat mati, melukai & memingsankan pendekar/hero
        public float hasteAura, hasteRadius;      // Celuluk: kawan di sekitarnya berjalan lebih cepat (tidak menumpuk)
        public float landsAt;                     // Kuyang: jatuh ke tanah saat HP di bawah porsi ini
        public Color c1 = Color.white, c2 = Color.gray;
    }

    public class HeroDef
    {
        public string id;
        public string name;
        public string title;
        public string lore;
        public float hp;
        public float dmg;
        public float armor;
        public float range;
        public float interval;
        public float speed;
        public bool ranged;
        public HeroSkill skill;
        public string skillName;
        public string skillDesc;
        public float skillCd;
        /// <summary>Damage dasar jurus per sasaran (dikali 1 + 12% per level hero).</summary>
        public float skillPower = 100f;
        /// <summary>Hero jarak dekat yang bisa melompat/terbang menyerang musuh terbang dalam radius ini (0 = tidak bisa).</summary>
        public float antiAir;
        public float skillRadius = 2.2f, skillDuration = 2f;
        public int skillCount = 1;
        /// <summary>Serangan biasa berupa sihir (abaikan armor fisik, kena resistensi sihir).</summary>
        public bool magic;
        /// <summary>Daerah asal (indeks bab): bisa direkrut setelah pemain mencapai bab ini. -1 = sejak awal.</summary>
        public int chapter = -1;
        public string region = "";
        /// <summary>Penampilan model prosedural: kata kunci dipisah spasi (lihat Visual/HeroModels.cs).</summary>
        public string look = "";
        public int unlockCost;
        public Color c1, c2;

        // ---- pembuat ringkas untuk Database.InitHeroes (dibaca juga oleh Tools/balance_sim/dbparse.py)
        public HeroDef Stat(float hp, float dmg, float armor, float range, float interval, float speed)
        {
            this.hp = hp; this.dmg = dmg; this.armor = armor; this.range = range; this.interval = interval; this.speed = speed;
            return this;
        }

        /// <summary>Hero khusus Toko Premium (PaidStore): tidak bisa direkrut dengan kepeng.</summary>
        public bool paid;
        public HeroDef Paid() { paid = true; return this; }

        /// <summary>Nama pendek untuk kartu kecil (nama lengkap tidak muat pada ukuran teks yang terbaca).</summary>
        public string ShortName
        {
            get
            {
                switch (id)
                {
                    case "cutnyak": return "Cut Nyak";
                    case "bundo": return "Bundo";
                    case "pahitlidah": return "Pahit Lidah";
                    case "siliwangi": return "Siliwangi";
                    case "diponegoro": return "Diponegoro";
                    case "gajahmada": return "Gajah Mada";
                    case "mandalika": return "Mandalika";
                    case "panglimaburung": return "P. Burung";
                    case "tambunbungai": return "T. Bungai";
                    case "pattimura": return "Pattimura";
                    case "candrakirana": return "C. Kirana";
                    default: return name;
                }
            }
        }

        public HeroDef Air(float radius) { antiAir = radius; return this; }

        /// <summary>
        /// Deskripsi jurus dengan angka asli pada level hero: {P} power x skala level, {p} power tanpa skala,
        /// {R} radius, {D} durasi, {N} jumlah. Angka tidak basi saat balancing mengubah data.
        /// </summary>
        public string SkillText(int level)
        {
            float m = 1f + 0.12f * (Mathf.Max(1, level) - 1);
            return skillDesc
                .Replace("{P}", Mathf.RoundToInt(skillPower * m).ToString())
                .Replace("{p}", Dec(skillPower))
                .Replace("{R}", Dec(skillRadius))
                .Replace("{D}", Dec(skillDuration))
                .Replace("{N}", skillCount.ToString());
        }

        static string Dec(float v) => v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', Loc.Dec);
        public HeroDef Magic() { magic = true; return this; }

        public HeroDef Jurus(HeroSkill s, string name, string desc, float cd, float power, float radius, float duration, int count)
        {
            skill = s; skillName = name; skillDesc = desc; skillCd = cd; skillPower = power; skillRadius = radius; skillDuration = duration; skillCount = count;
            return this;
        }
    }

    /// <summary>Bioma/tema visual: warna tanah & atmosfer + prop umum dan prop ikonik provinsi.</summary>
    public class Theme
    {
        public string name;
        public Color grassA, grassB, path, pathEdge, water, sky, fog, light, earth;
        public float waterGlow;
        public string[] props;
        public float[] propWeights;
        public float propDensity = 0.35f;
        /// <summary>Prop ikonik provinsi (landmark), ditaruh di sekeliling peta dan sesekali di dalam peta.</summary>
        public string[] iconic = new string[0];
        public float iconicChance = 0.04f;
        /// <summary>Atmosfer: &lt;1 kabut lebih pekat/dekat, &gt;1 udara lebih jernih.</summary>
        public float fogMul = 1f;
        public float sunIntensity = 1.15f;
    }

    /// <summary>Satu bab = satu wilayah provinsi berisi 10 stage; stage ke-10 adalah Boss Stage khas wilayah itu.</summary>
    public class ChapterDef
    {
        public int index;
        public string id, name, region, intro, bossId;
        public Theme theme;
        public string[] pool;
        public int firstStage;
    }

    public class StageDef
    {
        public int index;
        public string name;
        public string chapter;
        public int chapterIndex = -1;
        public int stageInChapter;
        public bool bossStage;
        /// <summary>Tingkat kesulitan kampanye (setara indeks stage lama 0..8): anggaran gelombang x (1 + StageK*tier).</summary>
        public float tier;
        public string layout;
        public string desc;
        /// <summary>Skala mantra & Bala Bantuan: mengikuti tier kampanye (bukan nomor stage), tanpa akhir = 9.</summary>
        public float SpellPower => endless ? 9f : tier;
        public Theme theme;
        public int w = 22, h = 13;
        public List<Vector2Int[]> paths = new List<Vector2Int[]>();
        public List<RectInt> water = new List<RectInt>();
        public int spotCount = 12;
        public int seed = 1;
        public int startGold = 260;
        public int lives = 20;
        public int waveCount = 8;
        public float hpMul = 1f;
        public float budgetMul = 1f;
        /// <summary>Pengali HP tambahan untuk kesulitan Normal / Neraka (mode tantangan memakai normalMul = 1).</summary>
        public float normalMul = 1f, nerakaMul = 1.5f;
        public string[] pool;
        public string bossId;
        public bool endless;

        /// <summary>Salinan dangkal (untuk mode tantangan/mingguan/event yang mengubah aturan tanpa menyentuh data asli).</summary>
        public StageDef Copy() => (StageDef)MemberwiseClone();
    }

    /// <summary>Mode permainan sebuah battle.</summary>
    public enum PlayMode { Normal, Heroik, Besi, Mingguan, Event, Ekspedisi, LatihanFusi, UjiPerforma, TanpaAkhir, CobaHero }   // angka ikut tersimpan (BattleSave): tambahkan hanya di akhir

    /// <summary>
    /// Aturan tambahan battle (mode tantangan, tantangan mingguan, event). Normal = semua nilai bawaan.
    /// </summary>
    public class BattleRules
    {
        public PlayMode mode = PlayMode.Normal;
        public string title = "";          // nama aturan (ditampilkan di layar persiapan & spanduk)
        public string desc = "";
        public string weekId, eventId;     // kunci rekor mingguan / event
        public float enemySpeed = 1f;      // pengali kecepatan musuh
        public float goldMul = 1f;         // pengali emas awal
        public int elementalWeather;
        public bool expeditionRisk, expeditionReplay, expeditionFeatured;
        public int expeditionBlessing;
        public int expeditionReferenceScore=-1;
        public int lives = -1;             // >= 0: nyawa tetap (mengabaikan Pusaka/jimat/tingkat kesulitan)
        public bool noSpells;              // mantra Petir & Bala Bantuan dimatikan
        public List<TowerKind> allowed;    // null = semua menara boleh

        public bool Allows(TowerKind k) => allowed == null || allowed.Contains(k);
        public bool IsNormal => mode == PlayMode.Normal;
        /// <summary>Latihan & uji performa: tanpa hadiah dan tanpa mengubah statistik pemain.</summary>
        public bool Practice => mode == PlayMode.LatihanFusi || mode == PlayMode.UjiPerforma || mode == PlayMode.CobaHero;
    }

    public class SpawnGroup
    {
        public string enemyId;
        public int count;
        public float interval;
        public float delay;
        public int path;
    }

    public class WaveDef
    {
        public List<SpawnGroup> groups = new List<SpawnGroup>();
        public string newEnemy;     // musuh baru yang diperkenalkan pada gelombang ini
        public bool hasBoss;
    }
}
