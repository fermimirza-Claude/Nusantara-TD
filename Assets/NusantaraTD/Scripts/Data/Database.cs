using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Semua konten game ada di sini: menara, musuh, hero, tema, stage.
    /// Untuk balancing cukup ubah angka-angka di file ini.
    /// </summary>
    public static class DB
    {
        public static readonly Dictionary<TowerKind, TowerDef> Towers = new Dictionary<TowerKind, TowerDef>();
        public static readonly Dictionary<string, EnemyDef> Enemies = new Dictionary<string, EnemyDef>();
        public static readonly List<EnemyDef> EnemyList = new List<EnemyDef>();
        public static readonly List<HeroDef> Heroes = new List<HeroDef>();
        public static readonly List<StageDef> Stages = new List<StageDef>();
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
                    new TowerLevel { name = "Menara Panah", cost = 70, damage = 8, interval = 0.8f, range = 3.2f },
                    new TowerLevel { name = "Menara Panah II", cost = 90, damage = 13, interval = 0.75f, range = 3.4f },
                    new TowerLevel { name = "Menara Panah III", cost = 120, damage = 19, interval = 0.7f, range = 3.6f },
                },
                branchA = new[] {
                    new TowerLevel { name = "Menara Sumpit Beracun", desc = "Racun merusak terus-menerus dan menembus armor.", cost = 220, damage = 20, interval = 0.5f, range = 3.7f, poisonDps = 12, poisonDur = 3f },
                    new TowerLevel { name = "Sumpit Bisa Ular", desc = "Racun lebih ganas, memperlambat korban.", cost = 260, damage = 28, interval = 0.45f, range = 3.9f, poisonDps = 24, poisonDur = 3.5f, slow = 0.2f, slowDur = 1f },
                },
                branchB = new[] {
                    new TowerLevel { name = "Pemanah Garuda", desc = "Jarak sangat jauh dan serangan kritikal.", cost = 240, damage = 48, interval = 1.2f, range = 5.0f, critChance = 0.2f, critMult = 3f },
                    new TowerLevel { name = "Mata Garuda", desc = "Kritikal lebih sering dan mematikan.", cost = 280, damage = 72, interval = 1.1f, range = 5.6f, critChance = 0.32f, critMult = 3.5f },
                },
            };

            Towers[TowerKind.Meriam] = new TowerDef
            {
                kind = TowerKind.Meriam, id = "meriam", name = "Meriam Lela",
                desc = "Ledakan area, hanya mengenai musuh darat.",
                dmgType = DamageType.Fisik, hitsAir = false, color = C("#6b6f78"),
                baseLevels = new[] {
                    new TowerLevel { name = "Meriam Lela", cost = 110, damage = 18, interval = 2.2f, range = 3.0f, splash = 1.2f },
                    new TowerLevel { name = "Meriam Lela II", cost = 140, damage = 30, interval = 2.1f, range = 3.2f, splash = 1.3f },
                    new TowerLevel { name = "Meriam Lela III", cost = 190, damage = 46, interval = 2.0f, range = 3.4f, splash = 1.45f },
                },
                branchA = new[] {
                    new TowerLevel { name = "Meriam Si Jagur", desc = "Ledakan raksasa yang bisa membuat musuh pingsan.", cost = 320, damage = 110, interval = 2.8f, range = 3.8f, splash = 2.0f, stunChance = 0.3f, stunDur = 0.8f },
                    new TowerLevel { name = "Si Jagur Murka", desc = "Guncangan yang meruntuhkan barisan musuh.", cost = 380, damage = 170, interval = 2.7f, range = 4.0f, splash = 2.3f, stunChance = 0.45f, stunDur = 1.1f },
                },
                branchB = new[] {
                    new TowerLevel { name = "Lontar Api", desc = "Meninggalkan genangan api yang membakar.", cost = 300, damage = 50, interval = 1.8f, range = 3.6f, splash = 1.5f, burnDps = 25, burnDur = 3f },
                    new TowerLevel { name = "Lontar Api Neraka", desc = "Api lebih panas dan lebih lama.", cost = 350, damage = 70, interval = 1.6f, range = 3.8f, splash = 1.7f, burnDps = 45, burnDur = 4f },
                },
            };

            Towers[TowerKind.Dukun] = new TowerDef
            {
                kind = TowerKind.Dukun, id = "dukun", name = "Pondok Dukun",
                desc = "Damage magis, menembus armor tebal.",
                dmgType = DamageType.Magis, hitsAir = true, color = C("#7a4bb0"),
                baseLevels = new[] {
                    new TowerLevel { name = "Pondok Dukun", cost = 100, damage = 16, interval = 1.4f, range = 3.0f },
                    new TowerLevel { name = "Pondok Dukun II", cost = 130, damage = 28, interval = 1.35f, range = 3.2f },
                    new TowerLevel { name = "Pondok Dukun III", cost = 170, damage = 42, interval = 1.3f, range = 3.4f },
                },
                branchA = new[] {
                    new TowerLevel { name = "Dukun Petir", desc = "Petir berantai menyambar banyak musuh.", cost = 300, damage = 60, interval = 1.5f, range = 3.6f, chains = 4 },
                    new TowerLevel { name = "Dukun Petir Batara", desc = "Rantai petir lebih panjang dan kuat.", cost = 360, damage = 90, interval = 1.4f, range = 3.9f, chains = 6 },
                },
                branchB = new[] {
                    new TowerLevel { name = "Dukun Kabut", desc = "Memperlambat dan sesekali membekukan musuh.", cost = 280, damage = 40, interval = 1.1f, range = 3.6f, slow = 0.5f, slowDur = 2f, freezeEvery = 4, freezeDur = 1.2f, splash = 0.9f },
                    new TowerLevel { name = "Kabut Gaib", desc = "Kabut lebih pekat, bekuan lebih lama.", cost = 330, damage = 65, interval = 1.0f, range = 3.9f, slow = 0.6f, slowDur = 2.5f, freezeEvery = 3, freezeDur = 1.6f, splash = 1.1f },
                },
            };

            Towers[TowerKind.Pendekar] = new TowerDef
            {
                kind = TowerKind.Pendekar, id = "pendekar", name = "Padepokan Pendekar",
                desc = "Melatih pendekar silat yang menghadang musuh di jalan.",
                dmgType = DamageType.Fisik, hitsAir = false, color = C("#b5473a"),
                baseLevels = new[] {
                    new TowerLevel { name = "Padepokan", cost = 90, range = 2.6f, soldiers = 3, soldierHp = 60, soldierDmg = 5, soldierArmor = 0f, soldierInterval = 1f },
                    new TowerLevel { name = "Padepokan II", cost = 120, range = 2.6f, soldiers = 3, soldierHp = 100, soldierDmg = 8, soldierArmor = 0.1f, soldierInterval = 1f },
                    new TowerLevel { name = "Padepokan III", cost = 160, range = 2.8f, soldiers = 3, soldierHp = 150, soldierDmg = 12, soldierArmor = 0.2f, soldierInterval = 1f },
                },
                branchA = new[] {
                    new TowerLevel { name = "Jawara Betawi", desc = "Pendekar tangguh berarmor tebal.", cost = 300, range = 3f, soldiers = 3, soldierHp = 260, soldierDmg = 24, soldierArmor = 0.4f, soldierInterval = 1f, soldierRegen = 10 },
                    new TowerLevel { name = "Jawara Golok Sakti", desc = "Hampir tak terkalahkan.", cost = 360, range = 3.1f, soldiers = 3, soldierHp = 380, soldierDmg = 36, soldierArmor = 0.5f, soldierInterval = 0.9f, soldierRegen = 16 },
                },
                branchB = new[] {
                    new TowerLevel { name = "Pasukan Bambu Runcing", desc = "Lebih banyak prajurit dengan serangan cepat.", cost = 280, range = 3f, soldiers = 4, soldierHp = 170, soldierDmg = 16, soldierArmor = 0.2f, soldierInterval = 0.7f },
                    new TowerLevel { name = "Laskar Rakyat", desc = "Lima prajurit pemberani.", cost = 330, range = 3.2f, soldiers = 5, soldierHp = 220, soldierDmg = 22, soldierArmor = 0.25f, soldierInterval = 0.65f },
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

            // BOSS
            AddEnemy(new EnemyDef { id = "buto_ijo", name = "Buto Ijo", model = "buto", boss = true, hp = 3000, speed = 0.55f, armor = 0.3f, bounty = 300, threat = 250, lives = 10, size = 2.3f,
                meleeDmg = 60, meleeInterval = 1.6f, stompDmg = 80, stompRadius = 2.2f, stompInterval = 8f, stompStun = 2f,
                lore = "Raksasa hijau penguasa hutan. Hentakannya membuat pendekar dan hero pingsan.", c1 = C("#3f8f3a"), c2 = C("#e0c04a") });
            AddEnemy(new EnemyDef { id = "raja_genderuwo", name = "Raja Genderuwo", model = "genderuwo", boss = true, hp = 6500, speed = 0.5f, armor = 0.6f, bounty = 450, threat = 400, lives = 15, size = 2.5f,
                meleeDmg = 80, meleeInterval = 1.5f, spawnId = "pocong", spawnCount = 3, spawnInterval = 7f, enrageAt = 0.3f,
                lore = "Memanggil pasukan pocong dan mengamuk saat terluka parah.", c1 = C("#2a1c14"), c2 = C("#ff3a1a") });
            AddEnemy(new EnemyDef { id = "calon_arang", name = "Calon Arang", model = "calon", boss = true, hp = 11000, speed = 0.5f, mres = 0.6f, armor = 0.3f, bounty = 800, threat = 700, lives = 20, size = 2.2f,
                meleeDmg = 100, meleeInterval = 1.4f, spawnId = "leak", spawnCount = 2, spawnInterval = 9f, healAmount = 120, healRadius = 3f, healInterval = 5f, enrageAt = 0.35f,
                stompDmg = 60, stompRadius = 2.4f, stompInterval = 10f, stompStun = 1.5f,
                lore = "Penyihir legendaris penguasa ilmu hitam. Memanggil Leak, menyembuhkan pasukan, dan mengamuk di akhir.", c1 = C("#2b1838"), c2 = C("#e8d6a0") });
        }

        // ------------------------------------------------------------------ HERO
        static void InitHeroes()
        {
            Heroes.Add(new HeroDef { id = "gatotkaca", name = "Gatotkaca", title = "Otot Kawat Tulang Besi",
                lore = "Ksatria perkasa yang tak tertembus senjata. Kuat menghadang musuh di garis depan.",
                hp = 520, dmg = 24, armor = 0.35f, range = 0.9f, interval = 1f, speed = 2.6f, ranged = false,
                skill = HeroSkill.HantamanBumi, skillName = "Hantaman Bumi", skillDesc = "Menghantam tanah: damage besar & membuat musuh di sekitar pingsan 2 detik.", skillCd = 18f,
                unlockCost = 0, c1 = C("#2c3f8f"), c2 = C("#e0b33a") });
            Heroes.Add(new HeroDef { id = "srikandi", name = "Srikandi", title = "Pemanah Sakti",
                lore = "Pemanah terbaik dari kisah pewayangan. Menembak dari jauh, termasuk musuh terbang.",
                hp = 320, dmg = 20, armor = 0.1f, range = 4.2f, interval = 0.9f, speed = 2.8f, ranged = true,
                skill = HeroSkill.HujanPanah, skillName = "Hujan Panah", skillDesc = "Menghujani area dengan 10 panah sakti.", skillCd = 15f,
                unlockCost = 600, c1 = C("#b23a6a"), c2 = C("#f0d070") });
            Heroes.Add(new HeroDef { id = "pitung", name = "Si Pitung", title = "Jagoan Betawi",
                lore = "Jagoan lincah dengan golok. Serangan cepat dan bisa melesat menebas barisan musuh.",
                hp = 420, dmg = 18, armor = 0.2f, range = 0.9f, interval = 0.55f, speed = 3.4f, ranged = false,
                skill = HeroSkill.GolokKilat, skillName = "Golok Kilat", skillDesc = "Melesat menebas hingga 6 musuh terdekat dengan damage besar.", skillCd = 14f,
                unlockCost = 1200, c1 = C("#1a1a1a"), c2 = C("#c8322a") });
        }

        // ------------------------------------------------------------------ TEMA
        static Theme TJawa() => new Theme { name = "Sawah", grassA = C("#7cb85a"), grassB = C("#6fab50"), path = C("#c9a46b"), pathEdge = C("#a9844f"), water = C("#3f8fc9"), sky = C("#9fd3f0"), fog = C("#cfe8f5"), light = C("#fff1d6"), earth = C("#6b4a2f"),
            props = new[] { "pohon", "padi", "rumah", "batu", "pohon2" }, propWeights = new[] { 3f, 4f, 0.7f, 1f, 2f }, propDensity = 0.33f };
        static Theme TBambu() => new Theme { name = "Bambu", grassA = C("#5f9e4c"), grassB = C("#54913f"), path = C("#b89366"), pathEdge = C("#93714b"), water = C("#3a7fa8"), sky = C("#bfe0c0"), fog = C("#d5ebd3"), light = C("#f6ffe0"), earth = C("#5a3e28"),
            props = new[] { "bambu", "pohon", "batu", "semak" }, propWeights = new[] { 5f, 1.5f, 1f, 2f }, propDensity = 0.45f };
        static Theme TCandi() => new Theme { name = "Candi", grassA = C("#8fae62"), grassB = C("#82a156"), path = C("#9c958a"), pathEdge = C("#7a746a"), water = C("#3f8fc9"), sky = C("#f1d6a8"), fog = C("#f5e2c0"), light = C("#ffe2b0"), earth = C("#5a4a3a"),
            props = new[] { "stupa", "batu", "pohon", "reruntuhan" }, propWeights = new[] { 1.5f, 2f, 2f, 1.5f }, propDensity = 0.3f };
        static Theme TPantai() => new Theme { name = "Pesisir", grassA = C("#e3cf96"), grassB = C("#d8c286"), path = C("#b98c5a"), pathEdge = C("#99703f"), water = C("#2fa6c9"), sky = C("#8fd8f2"), fog = C("#c9f0fb"), light = C("#fff6e0"), earth = C("#8a6a40"),
            props = new[] { "palem", "batu", "semak", "pura" }, propWeights = new[] { 4f, 2f, 1.5f, 0.6f }, propDensity = 0.3f };
        static Theme TPura() => new Theme { name = "Pura", grassA = C("#6aa65a"), grassB = C("#5f9a50"), path = C("#8d8078"), pathEdge = C("#6b6058"), water = C("#3f8fc9"), sky = C("#f5c39a"), fog = C("#f8dcc0"), light = C("#ffd8a8"), earth = C("#4a3a30"),
            props = new[] { "pura", "pohon", "palem", "batu", "lentera" }, propWeights = new[] { 1.5f, 2f, 2f, 1f, 1f }, propDensity = 0.32f };
        static Theme TKawah() => new Theme { name = "Kawah", grassA = C("#5c4f48"), grassB = C("#52463f"), path = C("#8a6c55"), pathEdge = C("#6a4f3d"), water = C("#ff6a1a"), waterGlow = 1.2f, sky = C("#5b3a3a"), fog = C("#7a4a40"), light = C("#ffb98a"), earth = C("#2e2420"),
            props = new[] { "batu", "batu_api", "pohon_mati" }, propWeights = new[] { 3f, 1.5f, 2f }, propDensity = 0.3f };
        static Theme TRawa() => new Theme { name = "Rawa", grassA = C("#4f6b4a"), grassB = C("#465f42"), path = C("#6f6650"), pathEdge = C("#55503e"), water = C("#3d5a52"), sky = C("#5d6e6a"), fog = C("#7d8c88"), light = C("#c8e0d8"), earth = C("#2f2a22"),
            props = new[] { "pohon_mati", "semak", "nisan", "bambu" }, propWeights = new[] { 3f, 2f, 1.5f, 1f }, propDensity = 0.38f };
        static Theme TMerapi() => new Theme { name = "Merapi", grassA = C("#6b6a55"), grassB = C("#616050"), path = C("#9a8a70"), pathEdge = C("#7a6a52"), water = C("#ff5a10"), waterGlow = 1.2f, sky = C("#8a7a7a"), fog = C("#a08f88"), light = C("#ffd0b0"), earth = C("#3a3028"),
            props = new[] { "batu", "pohon_mati", "batu_api", "pohon" }, propWeights = new[] { 3f, 2f, 1f, 1f }, propDensity = 0.32f };
        static Theme TKeraton() => new Theme { name = "Keraton", grassA = C("#3f4a5e"), grassB = C("#384256"), path = C("#7a6f8a"), pathEdge = C("#5c526c"), water = C("#5a3a8a"), waterGlow = 0.8f, sky = C("#2a2340"), fog = C("#3a3058"), light = C("#b8a8ff"), earth = C("#1e1a2a"),
            props = new[] { "lentera", "nisan", "pohon_mati", "reruntuhan", "pura" }, propWeights = new[] { 1.5f, 2f, 2f, 1.5f, 1f }, propDensity = 0.3f };
        static Theme TSuro() => new Theme { name = "Satu Suro", grassA = C("#2f3a3a"), grassB = C("#283232"), path = C("#5a5048"), pathEdge = C("#433a34"), water = C("#2a5a6a"), waterGlow = 0.6f, sky = C("#141824"), fog = C("#202838"), light = C("#9fb8ff"), earth = C("#12100e"),
            props = new[] { "nisan", "pohon_mati", "lentera", "bambu" }, propWeights = new[] { 3f, 2f, 1.2f, 1f }, propDensity = 0.35f };

        static Vector2Int V(int x, int y) => new Vector2Int(x, y);

        // ------------------------------------------------------------------ STAGE
        static void InitStages()
        {
            const string ch1 = "Bab 1 - Tanah Jawa";
            const string ch2 = "Bab 2 - Pulau Dewata";
            const string ch3 = "Bab 3 - Keraton Gaib";

            var s = new StageDef { name = "Desa Sawah", chapter = ch1, theme = TJawa(), seed = 11, spotCount = 12, startGold = 280, waveCount = 6, hpMul = 1f, budgetMul = 0.9f,
                desc = "Pocong dan tuyul mulai mengganggu desa. Bangun pertahanan pertamamu!", pool = new[] { "pocong", "tuyul" } };
            s.paths.Add(new[] { V(-1, 9), V(6, 9), V(6, 3), V(14, 3), V(14, 9), V(22, 9) });
            Add(s);

            s = new StageDef { name = "Hutan Bambu", chapter = ch1, theme = TBambu(), seed = 22, spotCount = 13, startGold = 300, waveCount = 8, hpMul = 1.03f,
                desc = "Kuntilanak berterbangan di antara rimbunnya bambu. Siapkan pertahanan udara.", pool = new[] { "pocong", "tuyul", "kuntilanak" } };
            s.paths.Add(new[] { V(-1, 2), V(4, 2), V(4, 10), V(10, 10), V(10, 4), V(16, 4), V(16, 10), V(19, 10), V(19, 6), V(22, 6) });
            Add(s);

            s = new StageDef { name = "Candi Terlupa", chapter = ch1, theme = TCandi(), seed = 33, spotCount = 14, startGold = 370, waveCount = 10, hpMul = 1.0f, budgetMul = 0.65f,
                desc = "Dua jalur bertemu di pelataran candi. Buto Ijo menunggu di gelombang terakhir!", pool = new[] { "pocong", "tuyul", "kuntilanak", "genderuwo" }, bossId = "buto_ijo" };
            s.paths.Add(new[] { V(-1, 10), V(7, 10), V(7, 6), V(13, 6), V(13, 2), V(22, 2) });
            s.paths.Add(new[] { V(-1, 2), V(5, 2), V(5, 6), V(13, 6), V(13, 2), V(22, 2) });
            Add(s);

            s = new StageDef { name = "Pesisir Karang", chapter = ch2, theme = TPantai(), seed = 44, spotCount = 14, startGold = 360, waveCount = 10, hpMul = 1.2f, budgetMul = 1.15f,
                desc = "Babi Ngepet datang dari laut bersama Leak yang menyembuhkan.", pool = new[] { "pocong", "babi_ngepet", "kuntilanak", "leak", "tuyul" } };
            s.paths.Add(new[] { V(10, -1), V(10, 4), V(3, 4), V(3, 9), V(15, 9), V(15, 4), V(22, 4) });
            s.water.Add(new RectInt(0, 11, 22, 2));
            s.water.Add(new RectInt(19, 7, 3, 4));
            Add(s);

            s = new StageDef { name = "Pura di Tebing", chapter = ch2, theme = TPura(), seed = 55, spotCount = 16, startGold = 380, waveCount = 12, hpMul = 1.3f, budgetMul = 1.15f,
                desc = "Jalan berliku menuju pura. Banaspati dan Jenglot menguji pertahananmu.", pool = new[] { "pocong", "babi_ngepet", "banaspati", "jenglot", "leak", "kuntilanak" } };
            s.paths.Add(new[] { V(-1, 11), V(18, 11), V(18, 7), V(3, 7), V(3, 3), V(18, 3), V(18, -1) });
            Add(s);

            s = new StageDef { name = "Kawah Batur", chapter = ch2, theme = TKawah(), seed = 66, spotCount = 16, startGold = 420, waveCount = 12, hpMul = 1.35f, budgetMul = 1.2f,
                desc = "Dua barisan bertemu di mulut kawah. Raja Genderuwo memimpin pasukannya!", pool = new[] { "pocong", "genderuwo", "banaspati", "babi_ngepet", "leak", "jenglot" }, bossId = "raja_genderuwo" };
            s.paths.Add(new[] { V(-1, 10), V(8, 10), V(8, 5), V(11, 5), V(11, -1) });
            s.paths.Add(new[] { V(22, 10), V(14, 10), V(14, 5), V(11, 5), V(11, -1) });
            s.water.Add(new RectInt(9, 8, 4, 5));
            Add(s);

            s = new StageDef { name = "Rawa Kabut", chapter = ch3, theme = TRawa(), seed = 77, spotCount = 17, startGold = 440, waveCount = 14, hpMul = 1.4f, budgetMul = 1.25f,
                desc = "Kabut tebal menyelimuti rawa. Wewe Gombel datang dengan perisai gaibnya.", pool = new[] { "pocong", "wewe_gombel", "jenglot", "kuntilanak", "tuyul", "leak" } };
            s.paths.Add(new[] { V(-1, 6), V(4, 6), V(4, 11), V(9, 11), V(9, 1), V(14, 1), V(14, 11), V(18, 11), V(18, 6), V(22, 6) });
            s.water.Add(new RectInt(0, 0, 3, 3));
            s.water.Add(new RectInt(19, 0, 3, 3));
            s.water.Add(new RectInt(11, 4, 2, 4));
            Add(s);

            s = new StageDef { name = "Lereng Merapi", chapter = ch3, theme = TMerapi(), seed = 88, spotCount = 18, startGold = 480, waveCount = 15, hpMul = 1.45f,
                desc = "Lava mengalir di lereng gunung. Semua makhluk gaib bersatu menyerang.", pool = new[] { "pocong", "genderuwo", "banaspati", "wewe_gombel", "babi_ngepet", "leak", "jenglot", "kuntilanak" }, bossId = "buto_ijo" };
            s.paths.Add(new[] { V(-1, 11), V(10, 11), V(10, 6), V(22, 6) });
            s.paths.Add(new[] { V(-1, 1), V(10, 1), V(10, 6), V(22, 6) });
            s.water.Add(new RectInt(14, 9, 8, 4));
            s.water.Add(new RectInt(15, 0, 7, 3));
            Add(s);

            s = new StageDef { name = "Keraton Calon Arang", chapter = ch3, theme = TKeraton(), seed = 99, spotCount = 18, startGold = 520, waveCount = 16, hpMul = 1.3f, budgetMul = 0.85f,
                desc = "Pertarungan terakhir melawan penyihir Calon Arang di keratonnya.", pool = new[] { "pocong", "leak", "wewe_gombel", "genderuwo", "banaspati", "jenglot", "kuntilanak", "babi_ngepet" }, bossId = "calon_arang" };
            s.paths.Add(new[] { V(-1, 9), V(5, 9), V(5, 3), V(11, 3), V(11, 9), V(17, 9), V(17, 3), V(22, 3) });
            s.paths.Add(new[] { V(11, 13), V(11, 9), V(17, 9), V(17, 3), V(22, 3) });
            Add(s);

            s = new StageDef { name = "Malam Satu Suro", chapter = "Mode Tanpa Akhir", theme = TSuro(), seed = 1010, spotCount = 18, startGold = 500, waveCount = 9999, hpMul = 1f, endless = true,
                desc = "Gelombang tanpa akhir. Bertahanlah selama mungkin dan pecahkan rekormu!", pool = new[] { "pocong", "tuyul", "kuntilanak", "babi_ngepet", "genderuwo", "leak", "banaspati", "jenglot", "wewe_gombel" } };
            s.paths.Add(new[] { V(-1, 2), V(8, 2), V(8, 10), V(14, 10), V(14, 2), V(22, 2) });
            s.paths.Add(new[] { V(-1, 10), V(4, 10), V(4, 6), V(8, 6), V(8, 10), V(14, 10), V(14, 2), V(22, 2) });
            Add(s);
        }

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
        const float GroupGapMul = 0.7f, GroupGapAdd = 3f; // jeda antar-grup dalam satu gelombang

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

            float diffMul = diff == Difficulty.Santai ? 0.8f : diff == Difficulty.Neraka ? 1.1f : 1f;
            float stageMul = st.endless ? 1f + EndlessK * w : 1f + StageK * st.index;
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
                    string[] bosses = { "buto_ijo", "raja_genderuwo", "calon_arang" };
                    bossId = bosses[((w + 1) / 10 - 1) % bosses.Length];
                }
                wave.hasBoss = true;
                wave.groups.Add(new SpawnGroup { enemyId = bossId, count = 1, interval = 1f, delay = delay + 2f, path = 0 });
            }
            return wave;
        }

        public static float EnemyHpMul(StageDef st, int w, Difficulty diff)
        {
            float d = diff == Difficulty.Santai ? 0.8f : diff == Difficulty.Neraka ? 1.2f : 1f;
            if (st.endless) return d * (1f + 0.06f * w + 0.003f * w * w);
            return d * st.hpMul * (1f + 0.025f * w);
        }
    }
}
