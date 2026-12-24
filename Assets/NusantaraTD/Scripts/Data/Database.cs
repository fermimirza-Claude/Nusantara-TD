using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Semua konten game ada di sini: menara, musuh, hero, tema, stage.
    /// Kampanye: 10 bab provinsi x 10 stage (stage ke-10 = Boss Stage), ditulis sebagai tabel teks ringkas
    /// (± 10 KB) yang juga dibaca simulator Tools/balance_sim.
    /// Untuk balancing cukup ubah angka-angka di file ini.
    /// </summary>
    public static class DB
    {
        public static readonly Dictionary<TowerKind, TowerDef> Towers = new Dictionary<TowerKind, TowerDef>();
        public static readonly Dictionary<string, EnemyDef> Enemies = new Dictionary<string, EnemyDef>();
        public static readonly List<EnemyDef> EnemyList = new List<EnemyDef>();
        public static readonly List<HeroDef> Heroes = new List<HeroDef>();
        public static readonly List<StageDef> Stages = new List<StageDef>();
        public static readonly List<ChapterDef> Chapters = new List<ChapterDef>();
        static bool inited;

        static Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        public static void Init()
        {
            if (inited) return;
            inited = true;
            InitTowers();
            InitEnemies();
            InitHeroes();
            InitStages();
            ChapterBiomeManager.ApplyAll();   // tekstur/cahaya/kabut/prop per bab
        }

        public static EnemyDef Enemy(string id) { return Enemies.TryGetValue(id, out var e) ? e : EnemyList[0]; }
        public static HeroDef Hero(string id) { foreach (var h in Heroes) if (h.id == id) return h; return Heroes[0]; }

        // ------------------------------------------------------------------ MENARA
        static void InitTowers()
        {
            Towers[TowerKind.Panah] = new TowerDef
            {
                kind = TowerKind.Panah, id = "panah", name = "Menara Panah",
                desc = "Serangan cepat, bisa menembak musuh terbang.",
                dmgType = DamageType.Fisik, hitsAir = true, color = C("#c98a4b"),
                baseLevels = new[] {
                    new TowerLevel { name = "Menara Panah", cost = 70, damage = 11, interval = 0.8f, range = 3.2f },
                    new TowerLevel { name = "Menara Panah II", cost = 90, damage = 18, interval = 0.75f, range = 3.4f },
                    new TowerLevel { name = "Menara Panah III", cost = 120, damage = 27, interval = 0.7f, range = 3.6f },
                },
                branchA = new[] {
                    new TowerLevel { name = "Menara Sumpit Beracun", desc = "Racun merusak terus-menerus dan menembus armor.", cost = 220, damage = 28, interval = 0.5f, range = 3.7f, poisonDps = 17, poisonDur = 3f },
                    new TowerLevel { name = "Sumpit Bisa Ular", desc = "Racun lebih ganas, memperlambat korban.", cost = 260, damage = 39, interval = 0.45f, range = 3.9f, poisonDps = 34, poisonDur = 3.5f, slow = 0.2f, slowDur = 1f },
                },
                branchB = new[] {
                    new TowerLevel { name = "Pemanah Garuda", desc = "Jarak sangat jauh dan serangan kritikal.", cost = 240, damage = 67, interval = 1.2f, range = 5.0f, critChance = 0.2f, critMult = 3f },
                    new TowerLevel { name = "Mata Garuda", desc = "Kritikal lebih sering dan mematikan.", cost = 280, damage = 101, interval = 1.1f, range = 5.6f, critChance = 0.32f, critMult = 3.5f },
                },
            };

            Towers[TowerKind.Meriam] = new TowerDef
            {
                kind = TowerKind.Meriam, id = "meriam", name = "Meriam Lela",
                desc = "Ledakan area, hanya mengenai musuh darat.",
                dmgType = DamageType.Fisik, hitsAir = false, color = C("#6b6f78"),
                baseLevels = new[] {
                    new TowerLevel { name = "Meriam Lela", cost = 110, damage = 25, interval = 2.2f, range = 3.0f, splash = 1.2f },
                    new TowerLevel { name = "Meriam Lela II", cost = 140, damage = 42, interval = 2.1f, range = 3.2f, splash = 1.3f },
                    new TowerLevel { name = "Meriam Lela III", cost = 190, damage = 64, interval = 2.0f, range = 3.4f, splash = 1.45f },
                },
                branchA = new[] {
                    new TowerLevel { name = "Meriam Si Jagur", desc = "Ledakan raksasa yang bisa membuat musuh pingsan.", cost = 320, damage = 154, interval = 2.8f, range = 3.8f, splash = 2.0f, stunChance = 0.3f, stunDur = 0.8f },
                    new TowerLevel { name = "Si Jagur Murka", desc = "Guncangan yang meruntuhkan barisan musuh.", cost = 380, damage = 238, interval = 2.7f, range = 4.0f, splash = 2.3f, stunChance = 0.45f, stunDur = 1.1f },
                },
                branchB = new[] {
                    new TowerLevel { name = "Lontar Api", desc = "Meninggalkan genangan api yang membakar.", cost = 300, damage = 70, interval = 1.8f, range = 3.6f, splash = 1.5f, burnDps = 35, burnDur = 3f },
                    new TowerLevel { name = "Lontar Api Neraka", desc = "Api lebih panas dan lebih lama.", cost = 350, damage = 98, interval = 1.6f, range = 3.8f, splash = 1.7f, burnDps = 63, burnDur = 4f },
                },
            };

            Towers[TowerKind.Dukun] = new TowerDef
            {
                kind = TowerKind.Dukun, id = "dukun", name = "Pondok Dukun",
                desc = "Damage magis, menembus armor tebal.",
                dmgType = DamageType.Magis, hitsAir = true, color = C("#7a4bb0"),
                baseLevels = new[] {
                    new TowerLevel { name = "Pondok Dukun", cost = 100, damage = 22, interval = 1.4f, range = 3.0f },
                    new TowerLevel { name = "Pondok Dukun II", cost = 130, damage = 39, interval = 1.35f, range = 3.2f },
                    new TowerLevel { name = "Pondok Dukun III", cost = 170, damage = 59, interval = 1.3f, range = 3.4f },
                },
                branchA = new[] {
                    new TowerLevel { name = "Dukun Petir", desc = "Petir berantai menyambar banyak musuh.", cost = 300, damage = 84, interval = 1.5f, range = 3.6f, chains = 4 },
                    new TowerLevel { name = "Dukun Petir Batara", desc = "Rantai petir lebih panjang dan kuat.", cost = 360, damage = 126, interval = 1.4f, range = 3.9f, chains = 6 },
                },
                branchB = new[] {
                    new TowerLevel { name = "Dukun Kabut", desc = "Memperlambat dan sesekali membekukan musuh.", cost = 280, damage = 56, interval = 1.1f, range = 3.6f, slow = 0.5f, slowDur = 2f, freezeEvery = 4, freezeDur = 1.2f, splash = 0.9f },
                    new TowerLevel { name = "Kabut Gaib", desc = "Kabut lebih pekat, bekuan lebih lama.", cost = 330, damage = 91, interval = 1.0f, range = 3.9f, slow = 0.6f, slowDur = 2.5f, freezeEvery = 3, freezeDur = 1.6f, splash = 1.1f },
                },
            };

            Towers[TowerKind.Pendekar] = new TowerDef
            {
                kind = TowerKind.Pendekar, id = "pendekar", name = "Padepokan Pendekar",
                desc = "Melatih pendekar silat yang menghadang musuh di jalan.",
                dmgType = DamageType.Fisik, hitsAir = false, color = C("#b5473a"),
                baseLevels = new[] {
                    new TowerLevel { name = "Padepokan", cost = 90, range = 2.6f, soldiers = 3, soldierHp = 60, soldierDmg = 7, soldierArmor = 0f, soldierInterval = 1f },
                    new TowerLevel { name = "Padepokan II", cost = 120, range = 2.6f, soldiers = 3, soldierHp = 100, soldierDmg = 11, soldierArmor = 0.1f, soldierInterval = 1f },
                    new TowerLevel { name = "Padepokan III", cost = 160, range = 2.8f, soldiers = 3, soldierHp = 150, soldierDmg = 17, soldierArmor = 0.2f, soldierInterval = 1f },
                },
                branchA = new[] {
                    new TowerLevel { name = "Jawara Betawi", desc = "Pendekar tangguh berarmor tebal.", cost = 300, range = 3f, soldiers = 3, soldierHp = 260, soldierDmg = 34, soldierArmor = 0.4f, soldierInterval = 1f, soldierRegen = 10 },
                    new TowerLevel { name = "Jawara Golok Sakti", desc = "Hampir tak terkalahkan.", cost = 360, range = 3.1f, soldiers = 3, soldierHp = 380, soldierDmg = 50, soldierArmor = 0.5f, soldierInterval = 0.9f, soldierRegen = 16 },
                },
                branchB = new[] {
                    new TowerLevel { name = "Pasukan Bambu Runcing", desc = "Lebih banyak prajurit dengan serangan cepat.", cost = 280, range = 3f, soldiers = 4, soldierHp = 170, soldierDmg = 22, soldierArmor = 0.2f, soldierInterval = 0.7f },
                    new TowerLevel { name = "Laskar Rakyat", desc = "Lima prajurit pemberani.", cost = 330, range = 3.2f, soldiers = 5, soldierHp = 220, soldierDmg = 31, soldierArmor = 0.25f, soldierInterval = 0.65f },
                },
            };

            // menara baru (konten jangka panjang): terbuka di tengah kampanye
            Towers[TowerKind.Gamelan] = new TowerDef
            {
                kind = TowerKind.Gamelan, id = "gamelan", name = "Pendopo Gamelan",
                desc = "Pendukung: irama gamelan memperkuat damage menara di sekitarnya.",
                dmgType = DamageType.Magis, hitsAir = false, hitsGround = false, color = C("#d9a441"),
                unlockStage = 30, unlockText = "Terbuka di Bab 4",
                baseLevels = new[] {
                    new TowerLevel { name = "Pendopo Gamelan", cost = 110, range = 2.4f, buff = 0.12f },
                    new TowerLevel { name = "Pendopo Gamelan II", cost = 140, range = 2.6f, buff = 0.18f },
                    new TowerLevel { name = "Pendopo Gamelan III", cost = 180, range = 2.8f, buff = 0.24f },
                },
                branchA = new[] {
                    new TowerLevel { name = "Gamelan Kebyar", desc = "Irama cepat: menara sekitar lebih kuat & lebih cepat menyerang.", cost = 230, range = 3.0f, buff = 0.32f, buffSpd = 0.10f },
                    new TowerLevel { name = "Kebyar Dewata", desc = "Irama Bali yang membakar semangat.", cost = 270, range = 3.2f, buff = 0.40f, buffSpd = 0.15f },
                },
                branchB = new[] {
                    new TowerLevel { name = "Gong Agung", desc = "Dentang gong melukai & memperlambat semua musuh di sekitar.", cost = 240, range = 2.9f, buff = 0.22f, damage = 30, interval = 4f, slow = 0.45f, slowDur = 1.6f },
                    new TowerLevel { name = "Gong Sekar Jagad", desc = "Gong pusaka: dentangnya bisa membuat musuh terpaku.", cost = 280, range = 3.1f, buff = 0.26f, damage = 60, interval = 3.5f, slow = 0.55f, slowDur = 2f, stunChance = 0.15f, stunDur = 0.8f },
                },
            };

            Towers[TowerKind.Bambu] = new TowerDef
            {
                kind = TowerKind.Bambu, id = "bambu", name = "Jebakan Bambu Runcing",
                desc = "Bambu runcing mencuat dari tanah: melukai & memperlambat musuh darat di area.",
                dmgType = DamageType.Fisik, hitsAir = false, color = C("#9bbf52"),
                unlockStage = 60, unlockText = "Terbuka di Bab 7",
                baseLevels = new[] {
                    new TowerLevel { name = "Jebakan Bambu Runcing", cost = 90, damage = 20, interval = 1.5f, range = 2.4f, splash = 0.9f, slow = 0.25f, slowDur = 1f },
                    new TowerLevel { name = "Jebakan Bambu II", cost = 110, damage = 34, interval = 1.45f, range = 2.5f, splash = 0.95f, slow = 0.28f, slowDur = 1.1f },
                    new TowerLevel { name = "Jebakan Bambu III", cost = 140, damage = 52, interval = 1.4f, range = 2.6f, splash = 1.0f, slow = 0.3f, slowDur = 1.2f },
                },
                branchA = new[] {
                    new TowerLevel { name = "Ranjau Bambu", desc = "Luka menganga: musuh terus berdarah.", cost = 220, damage = 70, interval = 1.3f, range = 2.7f, splash = 1.0f, slow = 0.3f, slowDur = 1.2f, poisonDps = 18, poisonDur = 3f },
                    new TowerLevel { name = "Ranjau Bambu Kuning", desc = "Bambu kuning bertuah, luka makin dalam.", cost = 260, damage = 105, interval = 1.25f, range = 2.8f, splash = 1.05f, slow = 0.3f, slowDur = 1.2f, poisonDps = 32, poisonDur = 3.5f },
                },
                branchB = new[] {
                    new TowerLevel { name = "Pagar Duri", desc = "Pagar bambu rapat: musuh tertahan & kadang terjerat.", cost = 230, damage = 55, interval = 1.2f, range = 2.7f, splash = 1.2f, slow = 0.5f, slowDur = 1.6f, stunChance = 0.12f, stunDur = 0.7f },
                    new TowerLevel { name = "Benteng Bambu", desc = "Benteng bambu berlapis yang sulit ditembus.", cost = 270, damage = 80, interval = 1.15f, range = 2.8f, splash = 1.3f, slow = 0.6f, slowDur = 1.8f, stunChance = 0.2f, stunDur = 0.9f },
                },
            };
        }

        // ------------------------------------------------------------------ MUSUH
        static void AddEnemy(EnemyDef e) { Enemies[e.id] = e; EnemyList.Add(e); }

        static void InitEnemies()
        {
            AddEnemy(new EnemyDef { id = "pocong", name = "Pocong", model = "pocong", hp = 90, speed = 1.35f, bounty = 8, threat = 8, meleeDmg = 4,
                lore = "Melompat-lompat tanpa lelah. Musuh paling umum, tapi jangan diremehkan saat bergerombol.", c1 = C("#efeae0"), c2 = C("#c9b99a") });
            AddEnemy(new EnemyDef { id = "tuyul", name = "Tuyul", model = "tuyul", hp = 45, speed = 2.5f, bounty = 6, threat = 6, size = 0.75f, dodge = 0.2f, stealGold = 10, meleeDmg = 2,
                lore = "Kecil, gesit, suka mencuri. Kalau lolos, emasmu ikut dibawa kabur. Bisa menghindar 20% serangan.", c1 = C("#9fb07a"), c2 = C("#6d7c4f") });
            AddEnemy(new EnemyDef { id = "kuntilanak", name = "Kuntilanak", model = "kunti", hp = 75, speed = 1.5f, mres = 0.3f, bounty = 10, threat = 10, flying = true,
                lore = "Melayang di udara, tidak bisa dihadang pendekar. Gunakan Menara Panah atau Pondok Dukun.", c1 = C("#f4f1ea"), c2 = C("#1c1a20") });
            AddEnemy(new EnemyDef { id = "babi_ngepet", name = "Babi Ngepet", model = "babi", hp = 170, speed = 2.1f, armor = 0.3f, bounty = 14, threat = 14, meleeDmg = 8, stealGold = 5,
                lore = "Lari kencang dan berkulit tebal. Ikut mencuri emas bila lolos.", c1 = C("#2d2a2e"), c2 = C("#8c5a5a") });
            AddEnemy(new EnemyDef { id = "genderuwo", name = "Genderuwo", model = "genderuwo", hp = 480, speed = 0.9f, armor = 0.5f, bounty = 26, threat = 30, lives = 2, size = 1.35f, meleeDmg = 18, meleeInterval = 1.4f,
                lore = "Raksasa berbulu dengan armor tebal. Lemah terhadap serangan magis.", c1 = C("#4a3628"), c2 = C("#c23b2a") });
            AddEnemy(new EnemyDef { id = "leak", name = "Leak", model = "leak", hp = 130, speed = 1.4f, mres = 0.5f, bounty = 20, threat = 26, flying = true, healAmount = 30, healRadius = 1.8f, healInterval = 3f,
                lore = "Kepala melayang dari Bali yang menyembuhkan teman di sekitarnya (tapi tidak sesama Leak). Prioritaskan!", c1 = C("#d9b38c"), c2 = C("#d23c3c") });
            AddEnemy(new EnemyDef { id = "api_kecil", name = "Percikan Banaspati", model = "api", hp = 30, speed = 2.4f, mres = 0.5f, bounty = 2, threat = 3, size = 0.55f, meleeDmg = 3,
                lore = "Pecahan api dari Banaspati yang tewas.", c1 = C("#ffb020"), c2 = C("#ff5a1f") });
            AddEnemy(new EnemyDef { id = "banaspati", name = "Banaspati", model = "api", hp = 150, speed = 1.9f, mres = 0.7f, bounty = 16, threat = 18, splitId = "api_kecil", splitCount = 3, meleeDmg = 10,
                lore = "Bola api hidup. Tahan sihir, dan pecah menjadi 3 percikan saat dikalahkan.", c1 = C("#ffcf3a"), c2 = C("#ff4a12") });
            AddEnemy(new EnemyDef { id = "jenglot", name = "Jenglot", model = "jenglot", hp = 220, speed = 1.2f, armor = 0.2f, regen = 10, bounty = 20, threat = 22, size = 0.85f, meleeDmg = 9,
                lore = "Makhluk kecil berambut panjang yang terus memulihkan diri. Habisi dengan cepat.", c1 = C("#5b3b2a"), c2 = C("#1a1210") });
            AddEnemy(new EnemyDef { id = "wewe_gombel", name = "Wewe Gombel", model = "wewe", hp = 340, speed = 1.1f, mres = 0.4f, shield = 90, shieldInterval = 6f, bounty = 28, threat = 30, size = 1.25f, meleeDmg = 14,
                lore = "Memasang perisai gaib setiap beberapa detik yang menyerap damage.", c1 = C("#6c7a5a"), c2 = C("#c9c2a8") });

            // MUSUH DAERAH: tiap bab memperkenalkan satu perilaku baru
            AddEnemy(new EnemyDef { id = "bunian", name = "Orang Bunian", model = "wewe", hp = 150, speed = 1.35f, mres = 0.25f, bounty = 16, threat = 17, size = 1.05f, meleeDmg = 7, hideEvery = 4.5f, hideDur = 1.6f,
                lore = "Makhluk halus rimba Minangkabau. Menghilang sebentar secara berkala: saat itu ia tak bisa dibidik, dihadang, atau dilukai.", c1 = C("#2f6f62"), c2 = C("#8fd6b8") });
            AddEnemy(new EnemyDef { id = "antu_banyu", name = "Antu Banyu", model = "genderuwo", hp = 270, speed = 1.15f, armor = 0.15f, bounty = 20, threat = 22, size = 1.1f, meleeDmg = 12, steadfast = true,
                lore = "Penunggu Sungai Musi berkulit licin. Kebal terhadap efek lambat, beku, dan pingsan. Andalkan damage murni.", c1 = C("#3f7f86"), c2 = C("#9fd0c0") });
            AddEnemy(new EnemyDef { id = "aul", name = "Aul", model = "babi", hp = 230, speed = 1.35f, armor = 0.1f, bounty = 19, threat = 21, size = 1.1f, meleeDmg = 13, enrageAt = 0.5f,
                lore = "Siluman anjing hutan dari tanah Sunda. Setelah HP-nya tinggal separuh ia mengamuk: lari jauh lebih cepat dan memukul lebih keras.", c1 = C("#5a5048"), c2 = C("#b0a088") });
            AddEnemy(new EnemyDef { id = "kemamang", name = "Kemamang", model = "api", hp = 160, speed = 1.6f, mres = 0.4f, bounty = 17, threat = 18, size = 1.05f, meleeDmg = 9, blastDmg = 45, blastRadius = 1.5f,
                lore = "Hantu api yang berkeliaran di sawah Jawa. Meledak saat mati: pendekar dan hero di dekatnya terluka dan pingsan sejenak.", c1 = C("#2a201c"), c2 = C("#ff7a1a") });
            AddEnemy(new EnemyDef { id = "celuluk", name = "Celuluk", model = "calon", hp = 300, speed = 1.1f, mres = 0.25f, bounty = 25, threat = 27, size = 1.15f, meleeDmg = 12, hasteAura = 0.3f, hasteRadius = 2.2f,
                lore = "Perwujudan leyak yang menari mengejek. Tariannya membuat musuh di sekitarnya berjalan 30% lebih cepat. Kalahkan lebih dulu!", c1 = C("#d07a4a"), c2 = C("#e8b83a") });
            AddEnemy(new EnemyDef { id = "kuyang", name = "Kuyang", model = "leak", hp = 190, speed = 1.6f, mres = 0.2f, bounty = 20, threat = 22, flying = true, landsAt = 0.45f, meleeDmg = 10,
                lore = "Kepala terbang dari Kalimantan yang melesat di atas pertahananmu. Saat terluka parah ia jatuh dan berjalan di tanah, sehingga bisa dihadang.", c1 = C("#e6cdb4"), c2 = C("#ff4a2a") });
            AddEnemy(new EnemyDef { id = "longga", name = "Longga", model = "genderuwo", hp = 620, speed = 0.8f, armor = 0.35f, bounty = 34, threat = 38, lives = 2, size = 1.6f, meleeDmg = 20, meleeInterval = 1.5f,
                stompDmg = 22, stompRadius = 1.6f, stompInterval = 7f, stompStun = 1.2f,
                lore = "Raksasa jangkung Sulawesi dengan jejak kaki di batu besar. Hentakannya melukai dan memingsankan pendekar serta hero.", c1 = C("#b8ab98"), c2 = C("#7a2430") });
            AddEnemy(new EnemyDef { id = "murid_suanggi", name = "Murid Suanggi", model = "calon", hp = 300, speed = 1.05f, mres = 0.35f, bounty = 28, threat = 32, size = 1.05f, meleeDmg = 9, spawnId = "api_kecil", spawnCount = 2, spawnInterval = 5f,
                lore = "Penyihir muda bertopeng tengkorak burung, pengikut Suanggi. Terus memanggil percikan api selama ia hidup.", c1 = C("#b08a4e"), c2 = C("#4affd0") });

            // BOSS khas provinsi (stage ke-10 tiap bab). Model memakai bentuk dasar yang ada, diwarnai & diperbesar;
            // diganti model HD Blender di tahap aset.
            AddEnemy(new EnemyDef { id = "begu_ganjang", name = "Begu Ganjang", model = "wewe", boss = true, hp = 2600, speed = 0.6f, armor = 0.15f, mres = 0.2f, bounty = 250, threat = 220, lives = 10, size = 2.6f,
                meleeDmg = 45, meleeInterval = 1.5f, spawnId = "pocong", spawnCount = 2, spawnInterval = 8f, enrageAt = 0.3f,
                lore = "Hantu jangkung dari tanah Batak yang makin tinggi bila dipandang. Memanggil pocong dan mengamuk saat terluka.", c1 = C("#22201e"), c2 = C("#8a7a66") });
            AddEnemy(new EnemyDef { id = "cindaku", name = "Cindaku", model = "babi", boss = true, hp = 4200, speed = 0.75f, armor = 0.35f, dodge = 0.12f, bounty = 320, threat = 280, lives = 12, size = 2.2f,
                meleeDmg = 60, meleeInterval = 1.3f, stompDmg = 60, stompRadius = 2f, stompInterval = 9f, stompStun = 1.5f, enrageAt = 0.4f,
                lore = "Manusia harimau penjaga rimba Kerinci. Gesit, kadang menghindar, dan terkamannya membuat pendekar pingsan.", c1 = C("#c8782a"), c2 = C("#2a1a10") });
            AddEnemy(new EnemyDef { id = "buaya_putih", name = "Siluman Buaya Putih", model = "babi", boss = true, hp = 6000, speed = 0.5f, armor = 0.55f, regen = 35, bounty = 380, threat = 320, lives = 14, size = 2.4f,
                meleeDmg = 90, meleeInterval = 1.6f,
                lore = "Penguasa muara Sungai Musi. Sisiknya sangat keras dan lukanya terus menutup. Gunakan sihir.", c1 = C("#e8e4d8"), c2 = C("#5a7a5a") });
            AddEnemy(new EnemyDef { id = "nyi_blorong", name = "Nyi Blorong", model = "calon", boss = true, hp = 7200, speed = 0.5f, mres = 0.5f, armor = 0.2f, shield = 350, shieldInterval = 8f, bounty = 420, threat = 360, lives = 15, size = 2.2f,
                meleeDmg = 70, meleeInterval = 1.4f, spawnId = "tuyul", spawnCount = 4, spawnInterval = 8f,
                lore = "Siluman ular bersisik emas. Memasang perisai gaib dan mengutus tuyul mencuri emasmu.", c1 = C("#2f7a4a"), c2 = C("#e0c04a") });
            AddEnemy(new EnemyDef { id = "buto_ijo", name = "Buto Ijo", model = "buto", boss = true, hp = 8800, speed = 0.55f, armor = 0.3f, bounty = 450, threat = 380, lives = 15, size = 2.3f,
                meleeDmg = 70, meleeInterval = 1.6f, stompDmg = 80, stompRadius = 2.2f, stompInterval = 8f, stompStun = 2f,
                lore = "Raksasa hijau penguasa Alas Roban. Hentakannya membuat pendekar dan hero pingsan.", c1 = C("#3f8f3a"), c2 = C("#e0c04a") });
            AddEnemy(new EnemyDef { id = "singa_barong", name = "Singa Barong", model = "buto", boss = true, hp = 14000, speed = 0.55f, armor = 0.4f, bounty = 500, threat = 420, lives = 16, size = 2.4f,
                meleeDmg = 80, meleeInterval = 1.5f, stompDmg = 90, stompRadius = 2.4f, stompInterval = 8f, stompStun = 2f, spawnId = "babi_ngepet", spawnCount = 2, spawnInterval = 9f, enrageAt = 0.3f,
                lore = "Raja hutan bermahkota merak dari Ponorogo. Hentakan, pasukan babi ngepet, dan amukan di akhir.", c1 = C("#a8322a"), c2 = C("#e8c040") });
            AddEnemy(new EnemyDef { id = "raja_genderuwo", name = "Raja Genderuwo", model = "genderuwo", boss = true, hp = 6500, speed = 0.5f, armor = 0.6f, bounty = 450, threat = 400, lives = 15, size = 2.5f,
                meleeDmg = 80, meleeInterval = 1.5f, spawnId = "pocong", spawnCount = 3, spawnInterval = 7f, enrageAt = 0.3f,
                lore = "Memanggil pasukan pocong dan mengamuk saat terluka parah. Muncul di Malam Satu Suro.", c1 = C("#2a1c14"), c2 = C("#ff3a1a") });
            AddEnemy(new EnemyDef { id = "calon_arang", name = "Calon Arang", model = "calon", boss = true, hp = 9500, speed = 0.5f, mres = 0.6f, armor = 0.3f, bounty = 650, threat = 600, lives = 18, size = 2.2f,
                meleeDmg = 100, meleeInterval = 1.4f, spawnId = "leak", spawnCount = 2, spawnInterval = 9f, healAmount = 120, healRadius = 3f, healInterval = 5f, enrageAt = 0.35f,
                stompDmg = 60, stompRadius = 2.4f, stompInterval = 10f, stompStun = 1.5f,
                lore = "Penyihir legendaris dari Bali. Memanggil Leak, menyembuhkan pasukan, dan mengamuk di akhir.", c1 = C("#2b1838"), c2 = C("#e8d6a0") });
            AddEnemy(new EnemyDef { id = "raja_kuyang", name = "Raja Kuyang", model = "leak", boss = true, hp = 10000, speed = 0.6f, mres = 0.6f, bounty = 650, threat = 600, lives = 18, size = 2.6f,
                meleeDmg = 90, meleeInterval = 1.4f, spawnId = "leak", spawnCount = 2, spawnInterval = 10f, healAmount = 100, healRadius = 3f, healInterval = 5f,
                lore = "Kepala melayang raksasa dari pedalaman Kalimantan. Memanggil kepala-kepala kecil dan menyembuhkan mereka.", c1 = C("#d9b38c"), c2 = C("#ff3a3a") });
            AddEnemy(new EnemyDef { id = "parakang", name = "Parakang", model = "genderuwo", boss = true, hp = 11500, speed = 0.7f, armor = 0.5f, regen = 50, dodge = 0.1f, bounty = 700, threat = 650, lives = 18, size = 2.5f,
                meleeDmg = 95, meleeInterval = 1.4f, stompDmg = 80, stompRadius = 2.2f, stompInterval = 9f, stompStun = 1.5f, enrageAt = 0.35f,
                lore = "Makhluk penyamar dari tanah Bugis-Makassar. Kulit tebal, pulih sendiri, dan menerjang semakin cepat.", c1 = C("#3a3a2a"), c2 = C("#e0e0a0") });
            AddEnemy(new EnemyDef { id = "suanggi", name = "Suanggi", model = "calon", boss = true, hp = 12500, speed = 0.5f, mres = 0.5f, armor = 0.35f, bounty = 900, threat = 750, lives = 20, size = 2.4f,
                meleeDmg = 110, meleeInterval = 1.4f, spawnId = "wewe_gombel", spawnCount = 1, spawnInterval = 10f, healAmount = 140, healRadius = 3f, healInterval = 5f,
                stompDmg = 70, stompRadius = 2.4f, stompInterval = 10f, stompStun = 1.5f, enrageAt = 0.35f,
                lore = "Roh jahat dari timur Nusantara, lawan terakhir. Memanggil Wewe Gombel, menyembuhkan, menghentak, dan mengamuk.", c1 = C("#15151f"), c2 = C("#d8d8d8") });
        }

        // ------------------------------------------------------------------ HERO
        static void InitHeroes()
        {
            // H(id, nama, gelar, daerah, bab asal, kepeng, peran jarak, look, warna1, warna2, lore)
            //   .Stat(hp, dmg, armor, jangkauan, jeda, kecepatan).Jurus(mekanik, nama, deskripsi, cooldown, power, radius, durasi, jumlah)
            // ---------------- tiga hero awal
            H("gatotkaca", "Gatotkaca", "Otot Kawat Tulang Besi", "Wayang Jawa", -1, 0, false, "", "#2c3f8f", "#e0b33a",
                "Ksatria perkasa yang tak tertembus senjata. Kuat menghadang di garis depan dan bisa terbang menghantam musuh udara.")
                .Stat(580, 28, 0.35f, 0.9f, 1f, 2.6f).Air(2.8f)
                .Jurus(HeroSkill.HantamanBumi, "Hantaman Bumi", "Menghantam tanah: {P} damage ke musuh dalam {R} petak & membuat mereka pingsan {D} detik.", 15, 157, 2.2f, 2f, 1);
            H("srikandi", "Srikandi", "Pemanah Sakti", "Wayang Jawa", -1, 600, true, "", "#b23a6a", "#f0d070",
                "Pemanah terbaik dari kisah pewayangan. Menembak dari jauh, termasuk musuh terbang.")
                .Stat(320, 16, 0.1f, 3.8f, 1.05f, 2.8f)
                .Jurus(HeroSkill.HujanPanah, "Hujan Panah", "Menghujani kerumunan musuh dengan {N} panah sakti, masing-masing {P} damage.", 15, 31, 1.1f, 0f, 10);
            H("pitung", "Si Pitung", "Jagoan Betawi", "Betawi", -1, 1200, false, "", "#1a1a1a", "#c8322a",
                "Jagoan lincah dengan golok. Serangan cepat dan bisa melesat menebas barisan musuh.")
                .Stat(320, 12, 0.2f, 0.9f, 0.6f, 3.4f)
                .Jurus(HeroSkill.GolokKilat, "Golok Kilat", "Melesat menebas hingga {N} musuh terdekat ({P} damage), lalu kembali ke pos.", 22, 56, 3.5f, 0f, 6);

            // ---------------- hero daerah (bisa direkrut setelah mencapai bab asalnya)
            H("cutnyak", "Cut Nyak Dhien", "Srikandi Tanah Rencong", "Aceh", 0, 600, false, "kerudung gaun rencong", "#2a2622", "#c8a040",
                "Panglima perang perempuan dari Aceh. Pekiknya membakar semangat setiap menara di sekitarnya.")
                .Stat(460, 19, 0.25f, 0.9f, 0.8f, 3f).Air(2f)
                .Jurus(HeroSkill.Semangat, "Pekik Perang", "Menara dalam radius {R} petak: damage +{P}% selama {D} detik.", 20, 50, 3.5f, 8f, 1);
            H("hangtuah", "Hang Tuah", "Laksamana Melayu", "Riau", 1, 700, false, "tanjak keris", "#c8a040", "#6a1a1a",
                "Laksamana legendaris dengan keris Taming Sari. Tikamannya menembus kulit sekeras apa pun.")
                .Stat(460, 22, 0.25f, 0.9f, 0.7f, 3.1f).Air(2f)
                .Jurus(HeroSkill.Tikaman, "Keris Taming Sari", "Tikaman murni {P} damage ke musuh ber-HP terbesar dalam {R} petak (abaikan armor).", 14, 600, 4f, 0f, 1);
            H("bundo", "Bundo Kanduang", "Bunda Minangkabau", "Sumatra Barat", 1, 700, true, "tingkuluak gaun tongkat", "#7a1a2a", "#e0c040",
                "Ratu bijak dari Pagaruyung. Sihirnya menembus perisai, petuahnya memulihkan para pejuang.")
                .Stat(360, 22, 0.1f, 3.5f, 1f, 2.6f).Magic()
                .Jurus(HeroSkill.Penyembuhan, "Petuah Bundo", "Memulihkan {P} HP semua prajurit & hero dalam radius {R} petak.", 12, 260, 3f, 0f, 1);
            H("pahitlidah", "Si Pahit Lidah", "Lidah Bertuah Palembang", "Sumatra Selatan", 2, 800, true, "ikat jubah tongkat", "#4a3a5a", "#b0b0b0",
                "Pengembara sakti dari tepian Musi. Apa pun yang ia kutuk berubah menjadi batu.")
                .Stat(340, 16, 0.1f, 3.4f, 1.1f, 2.6f).Magic()
                .Jurus(HeroSkill.Kutukan, "Kutukan Batu", "Musuh dalam radius {R} petak membatu {D} detik (boss lebih singkat) dan terkena {P} damage sihir.", 18, 80, 2.2f, 3f, 1);
            H("siliwangi", "Prabu Siliwangi", "Raja Pajajaran", "Jawa Barat", 3, 900, false, "mahkota jubah keris", "#e8e0d0", "#d8b030",
                "Raja agung Sunda yang dikawal harimau sakti. Memanggil maung penjaga ke medan laga.")
                .Stat(600, 30, 0.3f, 0.9f, 1f, 2.7f).Air(2f)
                .Jurus(HeroSkill.Panggil, "Maung Siliwangi", "Memanggil {N} harimau penjaga (HP {P}) selama {D} detik.", 22, 500, 1.2f, 15f, 2);
            H("kabayan", "Si Kabayan", "Jenaka dari Priangan", "Jawa Barat", 3, 600, true, "caping sarung ketapel", "#3a6a3a", "#d8c8a0",
                "Pemuda kocak yang selalu beruntung. Ketapelnya lemah, tapi rezekinya tak pernah putus.")
                .Stat(280, 9, 0.1f, 3.4f, 0.9f, 2.8f)
                .Jurus(HeroSkill.Rezeki, "Rezeki Kabayan", "Langsung mendapat {P} emas untuk membangun menara.", 28, 30, 0f, 0f, 1);
            H("timunmas", "Timun Mas", "Gadis Pemberani", "Jawa Tengah", 4, 800, true, "konde gaun kantong", "#e0b030", "#3a8a3a",
                "Gadis yang lolos dari Buto Ijo dengan bungkusan ajaib. Lumpur terasinya menjebak musuh.")
                .Stat(360, 22, 0.1f, 3.4f, 1f, 2.8f).Magic()
                .Jurus(HeroSkill.Perangkap, "Bungkusan Terasi", "Lautan lumpur {R} petak di jalur: musuh diperlambat 50% & terluka {P}/dtk selama {D} detik.", 16, 45, 2f, 7f, 1);
            H("diponegoro", "Pangeran Diponegoro", "Pangeran Berkuda", "DI Yogyakarta", 4, 1000, false, "sorban jubah kuda keris", "#f0ece0", "#2a6a3a",
                "Pangeran pemimpin Perang Jawa di atas kuda hitamnya. Serbuannya menerjang barisan musuh.")
                .Stat(440, 15, 0.25f, 0.9f, 0.8f, 3.4f)
                .Jurus(HeroSkill.GolokKilat, "Serbuan Berkuda", "Menerjang hingga {N} musuh berturut-turut ({P} damage), lalu kembali ke pos.", 20, 48, 3.8f, 0f, 8);
            H("gajahmada", "Gajah Mada", "Mahapatih Majapahit", "Jawa Timur", 5, 1000, false, "helm perisai tombak", "#8a3a1a", "#d8b030",
                "Mahapatih yang bersumpah menyatukan Nusantara. Kehadirannya menguatkan seluruh pertahanan.")
                .Stat(640, 32, 0.35f, 0.9f, 1f, 2.6f)
                .Jurus(HeroSkill.Semangat, "Sumpah Palapa", "Menara dalam radius {R} petak: damage +{P}% selama {D} detik.", 22, 45, 4f, 9f, 1);
            H("sakera", "Sakera", "Jagoan Madura", "Madura", 5, 900, false, "udeng celurit", "#1a1a1a", "#c83a2a",
                "Jagoan Madura bercelurit. Putaran celuritnya menyapu semua musuh di sekitarnya.")
                .Stat(480, 22, 0.25f, 0.9f, 0.7f, 3.2f).Air(2f)
                .Jurus(HeroSkill.Pusaran, "Celurit Berputar", "Berputar {D} detik: {P} damage tiap 0,3 detik ke musuh dalam radius {R} petak.", 16, 32, 1.6f, 3f, 1);
            H("barong", "Barong", "Pelindung Pulau Dewata", "Bali", 6, 1100, false, "barong", "#c8322a", "#e8c040",
                "Roh pelindung musuh bebuyutan Rangda. Tariannya memulihkan sekutu dan membakar roh jahat.")
                .Stat(640, 26, 0.3f, 0.9f, 1f, 2.6f).Magic()
                .Jurus(HeroSkill.Penyembuhan, "Tari Barong", "Memulihkan {P} HP sekutu & memberi {P} damage sihir ke musuh dalam radius {R} petak.", 16, 170, 3f, 0f, 2);
            H("mandalika", "Putri Mandalika", "Putri Nyale", "Lombok", 6, 1100, true, "mahkota gaun", "#2a7aa8", "#f0d8a0",
                "Putri Lombok yang menjelma nyale di laut. Memanggil gelombang yang menyapu musuh mundur.")
                .Stat(360, 22, 0.1f, 3.5f, 0.95f, 2.8f).Magic()
                .Jurus(HeroSkill.Ombak, "Gelombang Nyale", "Gelombang radius {R} petak mendorong musuh mundur {p} petak (boss separuh) dan memperlambatnya.", 18, 4, 2f, 2f, 1);
            H("panglimaburung", "Panglima Burung", "Penjaga Rimba Dayak", "Kalimantan", 7, 1200, true, "bulu sumpit", "#5a2a1a", "#e0d040",
                "Panglima gaib penjaga hutan Kalimantan. Sumpitnya beracun dan tak pernah meleset.")
                .Stat(340, 16, 0.1f, 3.8f, 0.95f, 3f)
                .Jurus(HeroSkill.Perangkap, "Racun Ipuh", "Kabut racun {R} petak di jalur: musuh diperlambat 50% & terluka {P}/dtk selama {D} detik.", 17, 35, 2.2f, 6f, 1);
            H("tambunbungai", "Tambun Bungai", "Dua Panglima Kahayan", "Kalimantan Tengah", 7, 1200, false, "bulu perisai mandau", "#2a1a1a", "#e8e0c8",
                "Panglima Dayak bersaudara dengan mandau dan perisai. Mengerahkan pasukan rimba.")
                .Stat(560, 28, 0.3f, 0.9f, 0.9f, 2.9f).Air(2f)
                .Jurus(HeroSkill.Panggil, "Pasukan Mandau", "Memanggil {N} prajurit Dayak (HP {P}) selama {D} detik.", 22, 380, 1.2f, 15f, 3);
            H("sawerigading", "Sawerigading", "Pelaut La Galigo", "Sulawesi Selatan", 8, 1300, false, "tanjak badik", "#1f4f8a", "#e8c860",
                "Pelaut gagah dari epos La Galigo. Badiknya mencari tiga lawan terkuat sekaligus.")
                .Stat(460, 22, 0.25f, 0.9f, 0.7f, 3.2f).Air(2f)
                .Jurus(HeroSkill.Tikaman, "Badik Pusaka", "Tikaman murni {P} damage ke {N} musuh ber-HP terbesar dalam {R} petak.", 16, 260, 4f, 0f, 3);
            H("pattimura", "Kapitan Pattimura", "Kapitan Saparua", "Maluku", 9, 1300, false, "ikat parang perisai", "#a8221a", "#e8e0c8",
                "Kapitan pemberani dari Saparua dengan parang dan salawaku. Tak gentar menahan gempuran.")
                .Stat(640, 32, 0.35f, 0.9f, 0.9f, 2.7f).Air(2f)
                .Jurus(HeroSkill.Tameng, "Salawaku Baja", "Kebal {D} detik, serangan 2x, dan musuh dalam {R} petak diperlambat 60%.", 18, 0, 2f, 6f, 1);
            H("biwar", "Biwar", "Penakluk Naga Papua", "Papua", 9, 1400, true, "bulu tombak rok", "#6a3a1a", "#f0e0a0",
                "Pemuda Mimika yang menaklukkan naga. Lemparan tombaknya menghujani musuh.")
                .Stat(330, 17, 0.15f, 3.6f, 1.15f, 2.9f)
                .Jurus(HeroSkill.HujanPanah, "Hujan Tombak", "Melempar {N} tombak besar ({P} damage) ke kerumunan musuh.", 15, 58, 1.3f, 0f, 6);

            // ---------------- hero khusus (Toko Premium): kekuatan setara hero gratis, cek `sim.py --heroes`
            H("hanoman", "Hanoman", "Senapati Kera Putih", "Wayang Jawa", -1, 0, false, "mahkota gada", "#e9e4d8", "#e0b030",
                "Senapati kera putih yang membakar Alengka. Melompat lincah, dan gadanya menyapu siapa pun di dekatnya.")
                .Paid().Stat(470, 22, 0.25f, 0.9f, 0.7f, 3.4f).Air(2.6f)
                .Jurus(HeroSkill.Pusaran, "Gada Rujakpala", "Gada berputar {D} detik: {P} damage tiap 0,3 detik ke musuh dalam radius {R} petak.", 16, 27, 1.65f, 3f, 1);
            H("candrakirana", "Candra Kirana", "Putri Keong Mas", "Panji Jawa Timur", -1, 0, true, "mahkota gaun tongkat", "#d8a02a", "#a8324a",
                "Putri Kediri yang dikutuk menjadi keong emas. Kini kutukan itu menjadi senjatanya.")
                .Paid().Stat(350, 17, 0.1f, 3.5f, 1.05f, 2.7f).Magic()
                .Jurus(HeroSkill.Kutukan, "Kutuk Keong Mas", "Musuh dalam radius {R} petak terkurung cangkang {D} detik (boss lebih singkat) dan terkena {P} damage sihir.", 18, 85, 2.1f, 2.8f, 1);
            H("lembuswana", "Lembuswana", "Penjaga Sungai Mahakam", "Kutai", -1, 0, false, "barong", "#1f6f78", "#e8b83a",
                "Makhluk Kutai berbelalai gajah, bersayap garuda, dan bermahkota raja. Hentakannya mengguncang tepian Mahakam.")
                .Paid().Stat(610, 28, 0.33f, 0.9f, 1f, 2.7f).Air(2.4f)
                .Jurus(HeroSkill.HantamanBumi, "Hentakan Mahakam", "Menghentak tanah: {P} damage ke musuh dalam {R} petak & membuat mereka pingsan {D} detik.", 16, 150, 2.4f, 1.8f, 1);
        }

        /// <summary>Pembuat HeroDef ringkas (lihat InitHeroes).</summary>
        static HeroDef H(string id, string name, string title, string region, int chapter, int cost, bool ranged, string look, string c1, string c2, string lore)
        {
            var h = new HeroDef { id = id, name = name, title = title, region = region, chapter = chapter, unlockCost = cost, ranged = ranged, look = look, c1 = C(c1), c2 = C(c2), lore = lore };
            Heroes.Add(h);
            return h;
        }

        // ------------------------------------------------------------------ TEMA
        /// <summary>
        /// Bioma ringkas: warna = 9 hex "rumputA rumputB jalur tepiJalur air langit kabut cahaya tanah",
        /// props = "id:bobot ...", iconic = prop landmark khas provinsi (lihat Visual/Landmarks.cs).
        /// </summary>
        static Theme Bio(string name, string colors, float waterGlow, float fogMul, string props, float density, string iconic)
        {
            var c = colors.Split(' ');
            var pp = props.Split(' ');
            var t = new Theme { name = name, grassA = C(c[0]), grassB = C(c[1]), path = C(c[2]), pathEdge = C(c[3]), water = C(c[4]), sky = C(c[5]), fog = C(c[6]), light = C(c[7]), earth = C(c[8]),
                waterGlow = waterGlow, fogMul = fogMul, propDensity = density, iconic = iconic.Split(' '), props = new string[pp.Length], propWeights = new float[pp.Length] };
            for (int i = 0; i < pp.Length; i++)
            {
                var kv = pp[i].Split(':');
                t.props[i] = kv[0];
                t.propWeights[i] = kv.Length > 1 ? F(kv[1]) : 1f;
            }
            return t;
        }

        static float F(string v) => float.Parse(v, CultureInfo.InvariantCulture);

        static Theme TSuro() => new Theme { name = "Satu Suro", grassA = C("#2f3a3a"), grassB = C("#283232"), path = C("#5a5048"), pathEdge = C("#433a34"), water = C("#2a5a6a"), waterGlow = 0.6f, sky = C("#141824"), fog = C("#202838"), light = C("#9fb8ff"), earth = C("#12100e"),
            props = new[] { "nisan", "pohon_mati", "lentera", "bambu" }, propWeights = new[] { 3f, 2f, 1.2f, 1f }, propDensity = 0.35f, iconic = new[] { "gunung" }, fogMul = 0.8f };

        // ------------------------------------------------------------------ STAGE: 10 BAB PROVINSI x 10 STAGE
        // tata letak peta 22x13: "jumlah titik bangun | jalur (titik dipisah spasi, jalur dipisah ;) | air x,y,w,h (dipisah ;)"
        // kode tata letak di stage = nomor + varian: a asli, x cermin kiri-kanan, y cermin atas-bawah, r putar 180°
        static readonly string[] Layouts =
        {
            "12|-1,9 6,9 6,3 14,3 14,9 22,9|", // 0
            "13|-1,2 4,2 4,10 10,10 10,4 16,4 16,10 19,10 19,6 22,6|", // 1
            "14|-1,10 7,10 7,6 13,6 13,2 22,2;-1,2 5,2 5,6 13,6 13,2 22,2|", // 2
            "14|10,-1 10,4 3,4 3,9 15,9 15,4 22,4|0,11,22,2;19,7,3,4", // 3
            "16|-1,11 18,11 18,7 3,7 3,3 18,3 18,-1|", // 4
            "16|-1,10 8,10 8,5 11,5 11,-1;22,10 14,10 14,5 11,5 11,-1|9,8,4,5", // 5
            "17|-1,6 4,6 4,11 9,11 9,1 14,1 14,11 18,11 18,6 22,6|0,0,3,3;19,0,3,3;11,4,2,4", // 6
            "18|-1,11 10,11 10,6 22,6;-1,1 10,1 10,6 22,6|14,9,8,4;15,0,7,3", // 7
            "18|-1,9 5,9 5,3 11,3 11,9 17,9 17,3 22,3;11,13 11,9 17,9 17,3 22,3|", // 8
            "18|-1,2 8,2 8,10 14,10 14,2 22,2;-1,10 4,10 4,6 8,6 8,10 14,10 14,2 22,2|", // 9
            "15|-1,6 5,6 5,1 11,1 11,11 17,11 17,6 22,6|", // 10
            "14|4,-1 4,8 9,8 9,3 15,3 15,10 22,10|0,11,3,2", // 11
            "16|-1,2 8,2 8,4 14,4 14,2 22,2;-1,10 8,10 8,8 14,8 14,10 22,10|", // 12
            "16|4,-1 4,4 12,4 12,6 22,6;4,13 4,8 12,8 12,6 22,6|17,0,5,3;17,10,5,3", // 13
            "18|-1,2 9,2 9,6 22,6;-1,6 22,6;-1,10 9,10 9,6 22,6|", // 14
            "17|-1,11 20,11 20,7 2,7 2,3 22,3|", // 15
        };

        static void InitStages()
        {
            // Stage: "Nama | tata letak | gelombang | emas awal | tier | hpMul | budgetMul | jumlah jenis musuh | HP Normal | HP Neraka"
            // hpMul = dasar (dipakai Santai & mode tantangan); dua kolom terakhir mengalikannya untuk Normal dan Neraka.
            // Kolom itu disetel per stage dengan Tools/balance_sim/tune.py, jangan diubah tanpa menjalankan sim.py --kpi.
            // tier = kesulitan anggaran gelombang (setara indeks stage lama); stage ke-10 tiap bab = Boss Stage.
            Ch("aceh", "Aceh & Sumatra Utara", "begu_ganjang",
                "Dari Serambi Mekkah sampai tepian Danau Toba, makhluk gaib mulai keluar dari hutan. Bangun pertahanan pertamamu!",
                Bio("Hutan Hujan Leuser", "#6aa857 #5f9a4c #c4a06a #a07f4e #3a86b8 #a8d8ee #cfe8f2 #fff3da #5e4430", 0f, 1.05f, "pohon:3 pohon2:2 semak:2 batu:1 padi:1.5", 0.36f, "masjid_kubah rumah_bolon sigale"),
                "pocong tuyul kuntilanak babi_ngepet genderuwo",
                "Gerbang Serambi Mekkah|0a|6|390|0|0.99|0.96|2|1.58|1.70",
                "Pantai Lampuuk|1x|6|420|0.5|0.95|0.92|2|1.31|1.31",
                "Kebun Kopi Gayo|0y|6|460|1|0.88|0.88|3|1.56|1.67",
                "Hutan Leuser|10r|7|480|1.5|1.03|0.92|5|1.49|1.50",
                "Danau Laut Tawar|4a|8|520|2|1.03|0.96|5|1.48|1.67",
                "Lembah Alas|8x|8|550|2.5|0.95|0.85|5|1.04|1.04",
                "Air Terjun Sipiso-piso|6y|9|600|3|1.03|0.92|5|1.33|1.42",
                "Bukit Lawang|2r|9|630|3.5|0.79|0.81|5|1.71|1.74",
                "Pulau Samosir|15a|10|670|4|0.99|0.88|5|1.51|1.51",
                "Huta Begu Ganjang|2x|11|730|4.5|0.73|0.78|5|1.59|1.59");
            Ch("minang", "Sumatra Barat, Riau & Jambi", "cindaku",
                "Ngarai, rumah gadang, dan rawa gambut. Harimau jadi-jadian mengintai dari hutan Kerinci.",
                Bio("Ngarai & Rawa Gambut", "#73a455 #67984b #b98f5f #94704a #4f7f6a #b8d9c8 #d4e6da #f8f0d8 #4e3a2a", 0f, 0.9f, "pohon:3 padi:2.5 bambu:2 batu:1.5 semak:1", 0.38f, "rumah_gadang jam_gadang stupa"),
                "pocong tuyul bunian babi_ngepet kuntilanak jenglot genderuwo",
                "Ngarai Sianok|10x|8|520|2|1.06|0.61|3|1.84|1.82",
                "Lembah Harau|11y|8|550|2.4|1.61|0.75|3|1.61|1.64",
                "Danau Maninjau|4r|9|590|2.8|1.5|0.81|4|1.30|1.16",
                "Pasar Bukittinggi|6a|9|600|3.2|1.41|0.69|5|1.79|1.68",
                "Istana Pagaruyung|15x|10|660|3.6|1.05|0.63|7|1.90|1.70",
                "Sungai Siak|9y|10|670|4|1.03|0.75|7|1.89|1.69",
                "Rawa Gambut Riau|1r|11|710|4.4|1.19|0.66|7|1.88|1.71",
                "Candi Muaro Jambi|5a|11|740|4.8|0.99|0.78|7|1.63|1.47",
                "Kaki Gunung Kerinci|10x|12|780|5.2|1.69|0.69|7|1.27|1.13",
                "Rimba Cindaku|5y|13|840|5.6|1.03|0.88|7|1.36|1.40");
            Ch("musi", "Sumsel, Bengkulu, Lampung & Babel", "buaya_putih",
                "Sungai Musi yang lebar, pesisir barat, dan tambang timah. Sesuatu yang putih dan besar menunggu di muara.",
                Bio("Sungai Musi & Pesisir Timah", "#8fb55e #82a853 #cfae78 #a98a58 #3a8fb0 #9fd6ea #cdeaf3 #fff4dc #6e5236", 0f, 1.1f, "palem:3 semak:2 pohon:2 batu:1.5", 0.32f, "rumah_limas menara_ampera gajah"),
                "pocong babi_ngepet antu_banyu kuntilanak jenglot wewe_gombel genderuwo",
                "Tepian Sungai Musi|6y|10|640|3.5|0.96|0.69|3|2.00|1.79",
                "Pulau Kemaro|15r|10|670|3.9|1.51|0.75|3|1.67|1.49",
                "Bukit Siguntang|0a|11|710|4.3|1.02|0.69|4|1.64|1.47",
                "Benteng Marlborough|1x|11|740|4.7|1.05|0.66|5|1.67|1.58",
                "Pantai Panjang|3y|12|780|5.1|1.11|0.61|7|1.66|1.62",
                "Way Kambas|2r|12|810|5.5|0.88|0.66|7|1.81|1.62",
                "Teluk Kiluan|11a|13|850|5.9|1.3|0.63|7|1.90|1.70",
                "Tambang Timah Bangka|12x|13|880|6.3|0.61|0.69|7|1.56|1.39",
                "Pantai Tanjung Tinggi|6y|14|940|6.7|1.1|0.61|7|1.88|1.92",
                "Muara Buaya Putih|12r|15|990|7.1|0.85|0.69|7|1.38|1.26");
            Ch("pasundan", "DKI Jakarta, Banten & Jawa Barat", "nyi_blorong",
                "Kota tua Batavia, ujung barat Jawa, dan kebun teh di pegunungan Sunda. Tuyul berkeliaran di kota.",
                Bio("Kota Tua & Pegunungan Sunda", "#6fae58 #63a24d #bfa07a #97795a #3f8ac0 #a5d2ec #d0e6f1 #fff1d8 #5a4636", 0f, 1f, "pohon:3 padi:2 rumah:1 bambu:2 semak:1", 0.34f, "monas ondel_ondel rumah_julang"),
                "tuyul pocong aul kuntilanak wewe_gombel babi_ngepet jenglot genderuwo",
                "Kota Tua Batavia|1r|10|700|4.5|1.46|0.85|3|1.93|1.93",
                "Pelabuhan Sunda Kelapa|3a|10|730|4.9|1.16|0.81|4|1.92|2.09",
                "Setu Babakan|10x|11|770|5.3|1.12|0.72|5|2.59|2.31",
                "Benteng Speelwijk|11y|11|800|5.7|1.14|0.75|7|1.94|1.93",
                "Pantai Anyer|4r|12|840|6.1|1.32|0.81|8|2.12|1.95",
                "Ujung Kulon|5a|12|870|6.5|1.01|0.85|8|1.85|2.24",
                "Kebun Teh Puncak|15x|13|920|6.9|1.52|0.78|8|1.70|1.98",
                "Kawah Putih Ciwidey|13y|13|940|7.3|1.14|0.69|8|1.90|2.10",
                "Tangkuban Parahu|1r|14|990|7.7|1.35|0.66|8|1.81|1.92",
                "Keraton Nyi Blorong|13a|15|1050|8.1|1.76|1.00|8|1.26|1.46");
            Ch("mataram", "Jawa Tengah & DI Yogyakarta", "buto_ijo",
                "Tanah candi dan keraton. Genderuwo dan Banaspati berkeliaran di lereng Merapi.",
                Bio("Candi & Lereng Merapi", "#7cb85a #6fab50 #c9a46b #a9844f #3f8fc9 #f1d6a8 #f5e2c0 #ffe6b8 #5a4a3a", 0f, 1f, "padi:3 pohon:2.5 reruntuhan:1.2 batu:1.5 pohon2:1", 0.33f, "prambanan joglo stupa"),
                "pocong genderuwo banaspati kuntilanak jenglot wewe_gombel aul",
                "Sawah Magelang|11a|10|760|5.5|1.28|0.92|3|1.39|1.24",
                "Hutan Jati Blora|4x|10|770|5.9|1.16|0.69|4|1.92|1.79",
                "Candi Borobudur|6y|11|830|6.3|1.4|0.69|5|1.70|1.52",
                "Dataran Tinggi Dieng|15r|11|850|6.7|1.15|0.63|7|2.23|2.09",
                "Kota Lama Semarang|0a|12|900|7.1|0.79|0.51|7|2.72|2.90",
                "Pantai Parangtritis|12x|12|920|7.5|0.67|0.61|7|1.54|1.38",
                "Candi Prambanan|3y|13|980|7.9|1.15|0.72|7|1.92|1.76",
                "Lereng Merapi|7r|13|1010|8.3|0.93|0.56|7|2.03|1.81",
                "Gua Jomblang|11a|14|1060|8.7|1.13|0.58|7|1.91|1.70",
                "Alas Roban|7x|15|1120|9.1|1.2|0.69|7|1.95|2.07");
            Ch("majapahit", "Jawa Timur & Madura", "singa_barong",
                "Lautan pasir Bromo, api biru Ijen, dan ladang garam Madura. Reog raksasa menanti di Ponorogo.",
                Bio("Kaldera Bromo & Ladang Garam", "#8a8a62 #7f7f58 #b0946c #8c7252 #5aa0c8 #d6c2a8 #e6d6c2 #ffe0c0 #4a3c30", 0f, 0.85f, "batu:3 semak:2 pohon_mati:1.5 pohon:1.5 batu_api:0.6", 0.32f, "gunung tugu_pahlawan sapi_karapan"),
                "pocong babi_ngepet kemamang genderuwo kuntilanak banaspati jenglot wewe_gombel",
                "Jembatan Merah|15x|10|780|6|1.06|0.61|3|2.78|2.76",
                "Pelabuhan Kalimas|0y|10|800|6.4|1.06|0.51|4|2.07|1.85",
                "Kebun Apel Batu|1r|11|850|6.8|0.97|0.58|5|2.53|2.60",
                "Lautan Pasir Bromo|3a|11|880|7.2|0.98|0.53|7|2.67|2.39",
                "Kawah Ijen|10x|12|920|7.6|0.91|0.51|8|2.53|2.28",
                "Jembatan Suramadu|13y|12|950|8|0.78|0.66|8|1.95|1.77",
                "Ladang Garam Madura|4r|13|1010|8.4|0.92|0.53|8|3.19|2.90",
                "Alas Purwo|8a|13|1040|8.8|1.16|0.72|8|1.65|1.47",
                "Candi Penataran|15x|14|1090|9.2|1.16|0.58|8|2.33|2.24",
                "Alun-alun Ponorogo|8y|15|1150|9.6|0.85|0.53|8|1.69|1.85");
            Ch("dewata", "Bali & Nusa Tenggara", "calon_arang",
                "Sawah bertingkat, pura di tebing, sabana Sumba, dan pulau komodo. Leak beterbangan saat malam.",
                Bio("Pura & Sabana", "#86b25c #79a650 #a8968a #86766a #2fa6c9 #f5c39a #f8dcc0 #ffd8a8 #5a4434", 0f, 1.05f, "palem:3 semak:2 batu:1.5 lentera:1 pohon:1.5", 0.32f, "pura komodo mbaru_niang"),
                "pocong leak celuluk babi_ngepet banaspati jenglot kuntilanak genderuwo",
                "Sawah Jatiluwih|3y|10|810|6.5|1.05|0.81|3|2.95|2.90",
                "Pesisir Kuta|10r|10|830|6.9|0.83|0.78|4|2.27|2.68",
                "Pura Ulun Danu|11a|11|880|7.3|0.95|0.66|5|2.36|2.30",
                "Kawah Batur|4x|11|910|7.7|1.12|0.72|7|2.13|2.35",
                "Pantai Senggigi|6y|12|950|8.1|0.9|0.72|8|2.38|2.69",
                "Gunung Rinjani|7r|12|980|8.5|1.16|0.63|8|2.11|1.94",
                "Sabana Sumba|0a|13|1040|8.9|0.94|0.69|8|2.06|2.19",
                "Pulau Komodo|9x|13|1060|9.3|1.12|0.63|8|2.04|1.94",
                "Danau Kelimutu|3y|14|1120|9.7|1.19|0.69|8|1.80|2.32",
                "Setra Calon Arang|14r|15|1180|10.1|0.89|0.66|8|1.27|1.26");
            Ch("borneo", "Kalimantan", "raja_kuyang",
                "Sungai besar, pasar terapung, dan rimba lebat. Kepala-kepala terbang Kuyang memburu di kegelapan.",
                Bio("Rimba & Sungai Kapuas", "#4f8f46 #45833d #a68a62 #82684a #6a6a3a #a8c8b0 #bcd4c0 #e8f4d8 #4a3424", 0f, 0.8f, "pohon2:3 pohon:3 semak:2 pohon_mati:1", 0.44f, "rumah_betang sapundu enggang"),
                "tuyul kuyang jenglot leak bunian babi_ngepet wewe_gombel genderuwo banaspati",
                "Pasar Terapung|4r|10|840|7|1.49|0.92|3|1.47|1.60",
                "Sungai Kapuas|6a|10|850|7.4|1.02|0.78|4|2.15|2.30",
                "Tugu Khatulistiwa|15x|11|910|7.8|1.33|0.78|5|2.06|2.27",
                "Tanjung Puting|0y|11|940|8.2|1.27|0.75|7|2.01|2.10",
                "Kampung Betang|1r|12|990|8.6|1|0.72|8|2.07|2.28",
                "Bukit Raya|8a|12|1010|9|1.32|0.78|9|1.88|1.98",
                "Pulau Derawan|10x|13|1060|9.4|1.3|0.81|9|1.67|1.99",
                "Rawa Sebangau|2y|13|1090|9.8|1.35|0.75|9|1.87|2.05",
                "Gua Sangkulirang|4r|14|1150|10.2|1.27|0.75|9|2.14|2.32",
                "Sarang Raja Kuyang|14a|15|1220|10.6|0.91|0.61|9|1.90|2.42");
            Ch("celebes", "Sulawesi", "parakang",
                "Pinisi di pantai Bira, tongkonan di Toraja, dan laut Bunaken. Parakang menyamar di antara warga.",
                Bio("Toraja & Teluk Biru", "#79a85a #6c9b4f #b49a7a #8e7658 #2a9ac0 #b0dcef #d6ecf4 #fff2dc #5a4232", 0f, 1.05f, "batu:2.5 pohon:2.5 padi:2 palem:1.5", 0.33f, "tongkonan pinisi"),
                "pocong babi_ngepet longga leak wewe_gombel kemamang banaspati jenglot kuyang",
                "Pantai Losari|0a|10|870|7.5|1.01|0.78|3|2.07|1.85",
                "Benteng Rotterdam|1x|10|880|7.9|0.98|0.69|4|2.27|2.03",
                "Galangan Pinisi Bira|3y|11|940|8.3|1.03|0.75|5|2.15|2.20",
                "Lembah Toraja|10r|11|970|8.7|0.96|0.63|7|2.76|2.90",
                "Danau Poso|11a|12|1020|9.1|1.18|0.75|8|2.18|2.05",
                "Lembah Bada|9x|12|1040|9.5|0.86|0.69|9|2.82|2.64",
                "Taman Laut Bunaken|6y|13|1090|9.9|1.14|0.78|9|1.97|2.08",
                "Danau Tondano|5r|13|1120|10.3|1.08|0.75|9|2.02|1.80",
                "Wakatobi|0a|14|1180|10.7|1.33|0.63|9|2.30|2.06",
                "Kampung Parakang|14x|15|1250|11.1|0.85|0.56|9|1.90|1.93");
            Ch("timur", "Maluku & Papua", "suanggi",
                "Pulau rempah, Raja Ampat, sampai puncak Jayawijaya. Ujian terakhir melawan Suanggi.",
                Bio("Rempah & Pegunungan Jayawijaya", "#5f9e52 #549247 #b08c66 #8a6c4c #1f9fc4 #9fdcef #c8eef7 #f4fbe4 #4a3426", 0f, 0.95f, "palem:2.5 pohon2:2.5 semak:2 batu:1.5 pohon:1", 0.38f, "honai cengkeh benteng"),
                "pocong leak murid_suanggi wewe_gombel banaspati longga antu_banyu celuluk kuyang aul",
                "Benteng Belgica|10x|10|900|8|1|0.85|3|2.15|2.73",
                "Kebun Cengkeh Ternate|11y|10|910|8.4|1.28|0.81|4|2.34|2.63",
                "Pantai Ora|4r|11|970|8.8|0.95|0.72|5|2.62|2.90",
                "Teluk Ambon|6a|11|990|9.2|1.04|0.81|8|2.12|2.21",
                "Raja Ampat|15x|12|1050|9.6|1.1|0.66|9|1.87|2.44",
                "Danau Sentani|2y|12|1060|10|1.16|0.81|10|1.69|2.62",
                "Teluk Cenderawasih|1r|13|1130|10.4|1.1|0.66|10|2.12|2.87",
                "Lembah Baliem|12a|13|1150|10.8|0.76|0.75|10|1.52|2.90",
                "Puncak Jayawijaya|10x|14|1220|11.2|1.28|0.66|10|1.88|1.94",
                "Hutan Suanggi|14y|15|1270|11.6|0.7|0.56|10|2.46|2.90");

            // Mode tanpa akhir (setelah 100 stage kampanye)
            var e = new StageDef { name = "Malam Satu Suro", chapter = "Mode Tanpa Akhir", theme = TSuro(), seed = 1010, startGold = 500, waveCount = 9999, hpMul = 1f, endless = true,
                desc = "Gelombang tanpa akhir. Boss dari seluruh Nusantara datang tiap 10 gelombang. Bertahanlah selama mungkin!",
                pool = new[] { "pocong", "tuyul", "kuntilanak", "babi_ngepet", "genderuwo", "leak", "banaspati", "jenglot", "wewe_gombel", "bunian", "antu_banyu", "aul", "kemamang", "celuluk", "kuyang", "longga", "murid_suanggi" } };
            ApplyLayout(e, "9a");
            Add(e);
        }

        static void Ch(string id, string region, string bossId, string intro, Theme theme, string pool, params string[] stages)
        {
            var c = new ChapterDef { index = Chapters.Count, id = id, region = region, intro = intro, bossId = bossId, theme = theme, pool = pool.Split(' '), firstStage = Stages.Count };
            c.name = "Bab " + (c.index + 1) + " · " + region;
            Chapters.Add(c);
            for (int k = 0; k < stages.Length; k++)
            {
                var f = stages[k].Split('|');
                int n = Mathf.Clamp(int.Parse(f[7]), 1, c.pool.Length);
                var pl = new string[n];
                System.Array.Copy(c.pool, pl, n);
                var s = new StageDef
                {
                    name = f[0], chapter = c.name, chapterIndex = c.index, stageInChapter = k, theme = theme,
                    waveCount = int.Parse(f[2]), startGold = int.Parse(f[3]), tier = F(f[4]), hpMul = F(f[5]), budgetMul = F(f[6]),
                    normalMul = f.Length > 8 ? F(f[8]) : 1f, nerakaMul = f.Length > 9 ? F(f[9]) : 1.5f,
                    pool = pl, seed = (c.index + 1) * 100 + k + 1, bossStage = k == stages.Length - 1
                };
                if (s.bossStage) s.bossId = bossId;
                ApplyLayout(s, f[1]);
                s.desc = Describe(c, s);
                Add(s);
            }
        }

        /// <summary>Pasang tata letak (jalur, air, jumlah titik bangun) dari Layouts dengan varian cermin/putar.</summary>
        static void ApplyLayout(StageDef s, string code)
        {
            s.layout = code;
            char v = code[code.Length - 1];
            int id = int.Parse(char.IsLetter(v) ? code.Substring(0, code.Length - 1) : code);
            bool fx = v == 'x' || v == 'r', fz = v == 'y' || v == 'r';
            var part = Layouts[id].Split('|');
            s.spotCount = int.Parse(part[0]);
            foreach (var path in part[1].Split(';'))
            {
                var pts = path.Split(' ');
                var arr = new Vector2Int[pts.Length];
                for (int i = 0; i < pts.Length; i++)
                {
                    var xy = pts[i].Split(',');
                    int x = int.Parse(xy[0]), z = int.Parse(xy[1]);
                    arr[i] = V(fx ? s.w - 1 - x : x, fz ? s.h - 1 - z : z);
                }
                s.paths.Add(arr);
            }
            if (part.Length > 2 && part[2].Length > 0)
                foreach (var r in part[2].Split(';'))
                {
                    var q = r.Split(',');
                    int x = int.Parse(q[0]), y = int.Parse(q[1]), w = int.Parse(q[2]), h = int.Parse(q[3]);
                    s.water.Add(new RectInt(fx ? s.w - x - w : x, fz ? s.h - y - h : y, w, h));
                }
        }

        static string Describe(ChapterDef c, StageDef s)
        {
            if (s.stageInChapter == 0) return c.intro;
            if (s.bossStage) return "BOSS " + Enemy(c.bossId).name + "! " + Enemy(c.bossId).lore;
            string a = Enemy(s.pool[s.pool.Length - 1]).name;
            string b = s.pool.Length > 1 ? Enemy(s.pool[s.pool.Length - 2]).name : null;
            string t = "Pertahankan " + s.name + " dari serbuan " + (b != null ? b + " dan " + a : a) + ".";
            if (s.paths.Count > 1) t += " Musuh datang dari " + s.paths.Count + " arah!";
            return t;
        }

        static Vector2Int V(int x, int y) => new Vector2Int(x, y);

        static void Add(StageDef s) { s.index = Stages.Count; Stages.Add(s); }

        public static int CampaignStageCount { get { int n = 0; foreach (var s in Stages) if (!s.endless) n++; return n; } }

        // ------------------------------------------------------------------ GENERATOR GELOMBANG
        /// <summary>
        /// Membuat gelombang ke-<paramref name="w"/> (mulai 0) berdasarkan "anggaran ancaman".
        /// Deterministik per stage sehingga setiap main terasa konsisten.
        /// </summary>
        // Kurva gelombang. Disetel dengan simulator Tools/balance_sim (sim.py: WAVE = ...). Ubah keduanya bersamaan.
        const float WaveBase = 40f, WaveLin = 22f, WaveQuad = 1f, StageK = 0.12f, EndlessK = 0.10f;
        const double PickBias = 0.85;
        const float IntroShare = 0.6f, TwinShare = 0.35f;
        const float BossWaveShare = 0.75f;           // gelombang boss: anggaran pengiring dikurangi
        public const float NerakaBudget = 1.25f;     // Neraka: butuh hero, mantra & cabang yang tepat
        const float SantaiHp = 0.8f;                 // Santai: bisa dimenangkan dengan menara saja
        const float NerakaStart = 0.75f;             // Neraka: porsi HP di gelombang 1, penuh sejak gelombang 6
        public const float BossHpMul = 0.5f;         // HP boss kampanye (agar bisa dikalahkan dengan menara saja)
        const float AirShare = 0.8f;                 // grup terbang lebih kecil (hanya Panah, Dukun & hero jarak jauh yang bisa menyerang)
        const float GroupGapMul = 0.7f, GroupGapAdd = 3f; // jeda antar-grup dalam satu gelombang

        /// <summary>Urutan boss mode tanpa akhir (tiap 10 gelombang), dari yang paling ringan.</summary>
        public static readonly string[] EndlessBosses = { "begu_ganjang", "cindaku", "raja_genderuwo", "buaya_putih", "nyi_blorong", "buto_ijo", "singa_barong", "calon_arang", "raja_kuyang", "parakang", "suanggi" };

        public static WaveDef MakeWave(StageDef st, int w, Difficulty diff)
        {
            var rng = new System.Random(st.seed * 1000 + w * 17 + 3);
            var wave = new WaveDef();
            int pathCount = st.paths.Count;

            // musuh baru diperkenalkan berkala; gelombang perkenalan dibuat lebih ringan
            int introEvery = st.endless ? 2 : Mathf.Max(2, (st.waveCount - 2) / Mathf.Max(1, st.pool.Length));
            int unlocked = Mathf.Clamp(1 + w / introEvery, 1, st.pool.Length);
            if (w > 0 && w % introEvery == 0 && (w / introEvery) < st.pool.Length)
                wave.newEnemy = st.pool[unlocked - 1];

            float diffMul = diff == Difficulty.Santai ? 0.8f : diff == Difficulty.Neraka ? NerakaBudget : 1f;
            float stageMul = st.endless ? 1f + EndlessK * w : 1f + StageK * st.tier;
            float budget = (WaveBase + WaveLin * w + WaveQuad * w * w) * stageMul * st.budgetMul * diffMul;
            bool lastWave = !st.endless && w == st.waveCount - 1;
            bool endlessBoss = st.endless && w > 0 && (w + 1) % 10 == 0;
            bool bossWave = (lastWave && st.bossId != null) || endlessBoss;
            if (bossWave) budget *= BossWaveShare;

            int groupsN = w < 2 ? 1 : (w < 6 ? 2 : 3);
            float delay = 0f;
            string prev = null;
            bool airUsed = false;
            for (int g = 0; g < groupsN; g++)
            {
                float share = budget / groupsN;
                string id;
                if (g == 0 && wave.newEnemy != null)
                {
                    id = wave.newEnemy;
                    share *= IntroShare;
                }
                else
                {
                    // sedikit condong ke musuh yang lebih baru
                    double r = rng.NextDouble();
                    int idx = (int)(System.Math.Pow(r, PickBias) * unlocked);
                    idx = Mathf.Clamp(idx, 0, unlocked - 1);
                    id = st.pool[idx];
                    if (id == prev && unlocked > 1) // hindari gelombang yang seragam
                        id = st.pool[(idx + 1 + (int)(rng.NextDouble() * (unlocked - 1))) % unlocked];
                    // maksimal satu grup terbang per gelombang: ganti dengan musuh darat terbaru
                    if (airUsed && Enemy(id).flying)
                        for (int k = unlocked - 1; k >= 0; k--)
                            if (!Enemy(st.pool[k]).flying) { id = st.pool[k]; break; }
                }
                if (Enemy(id).flying) airUsed = true;
                prev = id;
                var ed = Enemy(id);
                if (ed.flying) share *= AirShare;
                bool twin = pathCount > 1 && g == 0 && w >= 3;
                float mainShare = twin ? share * (1f - TwinShare) : share;
                int count = Mathf.Min(Mathf.Max(1, Mathf.RoundToInt(mainShare / ed.threat)), 40);
                float interval = Mathf.Clamp(1.2f / ed.speed, 0.35f, 1.4f) * (ed.threat >= 25 ? 2.2f : 1f);
                wave.groups.Add(new SpawnGroup { enemyId = id, count = count, interval = interval, delay = delay, path = (g + w) % pathCount });
                // sebagian grup dikirim lewat jalur lain pada peta berjalur ganda
                if (twin)
                    wave.groups.Add(new SpawnGroup { enemyId = id, count = Mathf.Max(1, Mathf.RoundToInt(share * TwinShare / ed.threat)), interval = interval, delay = delay + 1.5f, path = (g + w + 1) % pathCount });
                delay += count * interval * GroupGapMul + GroupGapAdd;
            }

            if (bossWave)
            {
                string bossId = st.bossId;
                if (endlessBoss)
                {
                    bossId = EndlessBosses[((w + 1) / 10 - 1) % EndlessBosses.Length];
                }
                wave.hasBoss = true;
                wave.groups.Add(new SpawnGroup { enemyId = bossId, count = 1, interval = 1f, delay = delay + 2f, path = 0 });
            }
            return wave;
        }

        public static float EnemyHpMul(StageDef st, int w, Difficulty diff)
        {
            float d = diff == Difficulty.Santai ? SantaiHp
                : diff == Difficulty.Neraka ? st.nerakaMul * Mathf.Lerp(NerakaStart, 1f, w / 5f)
                : st.normalMul;
            if (st.endless) return d * (1f + 0.06f * w + 0.003f * w * w);
            return d * st.hpMul * (1f + 0.025f * w);
        }
    }
}
