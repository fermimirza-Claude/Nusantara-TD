using UnityEngine;

namespace NusantaraTD
{
    public enum GameScreen { Loading, Menu, Peta, Persiapan, Battle, Pusaka, Hero, Misi, Toko, Bestiari, Setelan, Pencapaian, Tantangan, Endless }

    /// <summary>
    /// Pengendali utama: membuat kamera/lampu, berpindah layar, memulai battle, dan meneruskan input ke UI.
    /// Game membangun dirinya sendiri dari kode (lihat Bootstrap), jadi tidak butuh prefab atau scene khusus.
    /// </summary>
    public class Game : MonoBehaviour
    {
        public static Game I;

        public GameScreen screen = GameScreen.Loading;
        public CameraRig rig;
        public Light sun;
        public Battle battle;
        public UI ui;

        // pilihan pra-battle
        public int selStage;
        Theme curTheme;
        public Difficulty selDiff = Difficulty.Normal;
        public bool useEmas, useNyawa;

        // status battle
        public int speed = 1;
        /// <summary>True bila grafis sedang mode rendah (pilihan pemain atau diturunkan otomatis).</summary>
        public bool lowGfx;
        public int gfxTier;   // 0 = Tinggi, 1 = Sedang (dekorasi lebih jarang, tanpa efek miniatur), 2 = Rendah
        Level menuLevel;
        Transform menuRoot;
        MenuShowcase showcase;   // pertempuran pajangan semua hero vs semua musuh di layar depan

        static Color IconClear => new Color(UI.PanelBg.r, UI.PanelBg.g, UI.PanelBg.b, 0f);

        public static void Shake(float s) { if (I != null && I.rig != null) I.rig.Shake(s); }

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;

            Diag.Init();
            DB.Init();
            Meta.Init();
            Loc.BindData();   // terjemahkan data sesuai bahasa pilihan
            Sfx.Enabled = Meta.Data.sfx;
            Fx.DamageNumbers = Meta.Data.dmgNumbers;

            // matikan kamera & lampu bawaan scene agar tidak bentrok
#if UNITY_6000_5_OR_NEWER
            foreach (var c in FindObjectsByType<Camera>()) c.gameObject.SetActive(false);
            foreach (var l in FindObjectsByType<Light>()) l.gameObject.SetActive(false);
#elif UNITY_2023_1_OR_NEWER
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.gameObject.SetActive(false);
#else
            foreach (var c in FindObjectsOfType<Camera>()) c.gameObject.SetActive(false);
            foreach (var l in FindObjectsOfType<Light>()) l.gameObject.SetActive(false);
#endif

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.AddComponent<AudioListener>();
            rig = camGo.AddComponent<CameraRig>();

            var sunGo = new GameObject("Matahari");
            sunGo.transform.SetParent(transform, false);
            sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            sun.shadowStrength = 0.58f;                                    // bayangan lebih tegas: objek "berdiri" di tanah
            sunGo.transform.rotation = Quaternion.Euler(46f, -36f, 0f);   // matahari agak rendah: bayangan lebih panjang

            var fx = new GameObject("Fx"); fx.transform.SetParent(transform, false); fx.AddComponent<Fx>();
            var sfx = new GameObject("Sfx"); sfx.transform.SetParent(transform, false); sfx.AddComponent<Sfx>();
            ui = new UI(this);
            QualitySettings.vSyncCount = 0;
            ApplyGraphics(TierOf(Meta.Data.graphics));

            // Simpanan cloud (Google Play Games). Tanpa plugin/offline: game tetap jalan dengan simpanan lokal.
            CloudSync.CanApply = () => screen != GameScreen.Battle || battle == null || battle.ended;
            CloudSync.Restored += OnCloudRestored;
            CloudSync.Init();
        }

        void OnCloudRestored()
        {
            Sfx.Enabled = Meta.Data.sfx;
            Fx.DamageNumbers = Meta.Data.dmgNumbers;
            ui.Toast("Progres disinkronkan dengan Google Play");
            if (screen == GameScreen.Menu) BuildMenuScene(Mathf.Clamp(Meta.Data.unlockedStage, 0, DB.Stages.Count - 1));
        }

        System.Collections.IEnumerator Start()
        {
            Icons.MakeTextures();
            ApplyTheme(DB.Stages[0]);
            yield return Icons.Render(IconClear);
            GoMenu();
        }

        void OnApplicationPause(bool p)
        {
            // Keluar ke home screen saat bertempur: buka menu jeda agar pemain kembali ke game yang berhenti, bukan beku.
            if (!p) Notif.Clear();
            if (p)
            {
                Meta.Save();
                CloudSync.PushNow();
                Notif.Schedule();
                if (screen == GameScreen.Battle && battle != null && !battle.ended) ui.OpenPause();
            }
            else if (Icons.Atlas == null && screen != GameScreen.Loading) StartCoroutine(Icons.Render(IconClear));
        }

        void OnApplicationQuit() { Meta.Save(); Notif.Schedule(); }

        // ------------------------------------------------------------------ tema & lingkungan
        /// <summary>Tema bioma stage + suasana waktunya (siang/senja/malam/badai), langit & kilat.</summary>
        public void ApplyTheme(StageDef st)
        {
            var t = Atmos.Variant(st);
            ApplyTheme(t);
            Atmos.Apply(t, Atmos.MoodOf(st), sun, rig.cam);
        }

        public void ApplyTheme(Theme t)
        {
            curTheme = t;
            rig.cam.backgroundColor = t.sky;
            sun.color = Color.Lerp(t.light, new Color(1f, 0.9f, 0.74f), 0.28f);   // cahaya hangat sore ala TD modern
            sun.intensity = t.sunIntensity * 1.08f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(t.sky, Color.white, 0.25f) * 0.78f;
            RenderSettings.ambientEquatorColor = Color.Lerp(t.grassA, t.sky, 0.5f) * 0.7f;
            RenderSettings.ambientGroundColor = t.earth * 0.6f;
            RenderSettings.fog = true;
            RenderSettings.fogColor = t.fog;
            // kabut eksponensial tipis: dekat tetap jernih, makin jauh makin pekat (densitas diatur FitFog)
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.012f;
            RenderSettings.fogStartDistance = 24f;
            RenderSettings.fogEndDistance = 60f;
        }

        void FitFog()
        {
            // atmosfer bioma: fogMul < 1 = kabut lebih pekat (rawa, rimba, kaldera)
            float f = curTheme != null ? Mathf.Clamp(curTheme.fogMul, 0.5f, 1.5f) : 1f;
            RenderSettings.fogStartDistance = rig.maxDist * 1.25f * f;
            RenderSettings.fogEndDistance = rig.maxDist * 3.2f * f;
            // exp2: visibilitas ~95% pada jarak kamera biasa, ~50% pada 2,5x jarak kamera terjauh
            RenderSettings.fogDensity = 0.33f / Mathf.Max(5f, rig.maxDist * 2.5f * f);
        }

        /// <summary>
        /// Mode grafis. Tinggi: bayangan keras resolusi sedang. Rendah: tanpa bayangan, efek serpihan dikurangi,
        /// dekorasi luar peta dikurangi pada level berikutnya. Keduanya tanpa MSAA (mahal di GPU HP).
        /// </summary>
        /// <summary>Setelan simpanan (0 Otomatis, 1 Tinggi, 2 Rendah, 3 Sedang) -> tingkat grafis.</summary>
        public static int TierOf(int mode) => mode == 2 ? 2 : mode == 3 ? 1 : 0;

        public void ApplyGraphics(bool low) => ApplyGraphics(low ? 2 : 0);

        public void ApplyGraphics(int tier)
        {
            gfxTier = Mathf.Clamp(tier, 0, 2);
            bool low = gfxTier == 2;
            Level.Density = gfxTier == 0 ? 1f : gfxTier == 1 ? 0.45f : 0.3f;
            lowGfx = low;
#if UNITY_6000_2_OR_NEWER
            // Mesh LOD (dibuat saat impor model): ambang lebih besar = lebih cepat memakai versi ringan
            QualitySettings.meshLodThreshold = gfxTier == 0 ? 1f : gfxTier == 1 ? 2.5f : 5f;
#endif
            Models.Shadows = !low;
            Fx.LowFx = low;
            CharFx.SetEnabled(!low);
            Level.LowDetail = low;
            // URP: bayangan, MSAA, HDR & skala render diatur oleh aset URP (High/Low), bukan QualitySettings.
            Gfx.Use(low);
            QualitySettings.antiAliasing = 0;
            QualitySettings.anisotropicFiltering = low ? AnisotropicFiltering.Disable : AnisotropicFiltering.Enable;   // hormati aniso per tekstur
            QualitySettings.pixelLightCount = 1;
            QualitySettings.shadowCascades = 1;
            QualitySettings.shadowResolution = ShadowResolution.Medium;
            QualitySettings.shadowDistance = 32f;
            if (sun != null) sun.shadows = low ? LightShadows.None : LightShadows.Soft;
            PostFx.Apply(rig != null ? rig.cam : Camera.main, !low);
            PostFx.SetDof(gfxTier == 0);
        }

        public void SetGraphicsMode(int mode)
        {
            Meta.Data.graphics = mode;
            Meta.Data.shadows = mode != 2;
            Meta.Save();
            ApplyGraphics(TierOf(mode));
        }

        // ------------------------------------------------------------------ layar
        public void GoMenu()
        {
            EndBattle();
            Time.timeScale = 1f;
            screen = GameScreen.Menu;
            BuildMenuScene(Mathf.Clamp(Meta.Data.unlockedStage, 0, DB.Stages.Count - 1));
            Sfx.I.SetMusic(false);
            Meta.RefreshQuests();
            if (Meta.Data.unlockedStage >= 2) Notif.RequestPermissionOnce();   // izin diminta setelah pemain merasakan gamenya
        }

        public void Go(GameScreen s)
        {
            Sfx.Play("klik", 0.6f);
            if (s == GameScreen.Menu) { GoMenu(); return; }
            if (s == GameScreen.Persiapan && screen == GameScreen.Peta) selMode = PlayMode.Normal;   // dari peta: mulai dari mode biasa
            if (menuLevel == null && s != GameScreen.Battle) BuildMenuScene(selStage);
            screen = s;
            if (s == GameScreen.Peta) Ads.Warm();
        }

        void BuildMenuScene(int stageIndex)
        {
            if (menuRoot != null) Destroy(menuRoot.gameObject);
            menuRoot = new GameObject("MenuScene").transform;
            var st = DB.Stages[stageIndex];
            menuLevel = new Level(st, menuRoot);
            ApplyTheme(st);
            rig.Fit(st.w, st.h);
            FitFog();
            rig.dist = rig.maxDist * 0.8f;
            rig.focus = new Vector3(0, 0, 0);
            rig.yaw = 0;
            rig.pitch = 40f;
            rig.orbit = true;
            showcase = new MenuShowcase(menuLevel, menuRoot, rig);
        }

        void ClearMenuScene()
        {
            if (menuRoot != null) Destroy(menuRoot.gameObject);
            menuRoot = null; menuLevel = null; showcase = null;
        }

        public PlayMode selMode = PlayMode.Normal;
        /// <summary>Hero yang sedang dicoba dari layar Hero (mode CobaHero, tanpa hadiah).</summary>
        public string trialHero;

        public void TryHero(string id)
        {
            trialHero = id; selStage = 1; selMode = PlayMode.CobaHero;
            StartBattle();
        }

        /// <summary>Lanjutkan pertempuran yang terputus dari awal gelombang terakhir. False bila simpanannya tidak bisa dipakai.</summary>
        public bool ResumeBattle()
        {
            var s = BattleSave.Pending;
            if (s == null) return false;
            selStage = s.stage; selMode = (PlayMode)s.playMode;
            if (selMode == PlayMode.Normal) selDiff = (Difficulty)s.diff;
            Meta.Data.selectedHero = s.hero;
            useEmas = useNyawa = false;          // jimat sudah terpakai & sudah terhitung di emas/nyawa simpanan
            StartBattle(s);
            return true;
        }

        public void StartBattle() => StartBattle(null);

        void StartBattle(BattleSave.State resume)
        {
            // mode tantangan/mingguan/event: salinan stage + aturan tambahan (stage asli tidak diubah)
            Live.RecordVisit();
            var st = Live.Prepare(DB.Stages[selStage], selMode, out var rules);
            var diff = rules.IsNormal ? selDiff : Difficulty.Normal;
            bool emas = !rules.Practice && useEmas && Meta.Data.jimatEmas > 0;
            bool nyawa = !rules.Practice && useNyawa && Meta.Data.jimatNyawa > 0;
            if (emas) Meta.Data.jimatEmas--;
            if (nyawa) Meta.Data.jimatNyawa--;
            useEmas = useNyawa = false;
            Meta.Save();

            ClearMenuScene();
            EndBattle();
            Fx.I.ClearAll();
            HdAssets.Trim();
            ApplyTheme(st);
            battle = Battle.Create(st, diff, selMode == PlayMode.CobaHero && trialHero != null ? trialHero : Meta.Data.selectedHero, emas, nyawa, rules);
            if (resume != null) battle.Resume(resume);
            else if (!rules.Practice) BattleSave.Clear();   // memulai pertempuran baru menggantikan yang tertunda
            if(rules.mode==PlayMode.LatihanFusi)battle.SetupFusionLesson();
            rig.orbit = false; rig.yaw = 0; rig.pitch = 49f;   // sudut lebih rendah: menara & karakter tampak lebih "berdiri"
            rig.Fit(st.w, st.h);
            FitFog();
            rig.dist = Mathf.Lerp(rig.minDist, rig.maxDist, 0.95f);   // mulai hampir seluruh peta terlihat; cubit untuk mendekat
            speed = 1;
            ui.ResetBattleUI();
            screen = GameScreen.Battle;
            Sfx.I.PlayChapterMusic(st.chapterIndex, st.endless && st.chapterIndex < 0);   // musik khas bab
            Sfx.I.SetAmbience(st.chapterIndex >= 0 ? st.chapterIndex : 1);
        }

        public void Restart()
        {
            StartBattle();
        }

        void EndBattle()
        {
            Cinema.Reset();
            Sfx.I.SetAmbience(-1);
            if (battle != null) { battle.Cleanup(); battle = null; }
            if (Fx.I != null) Fx.I.ClearAll();
        }

        public void QuitBattleToMap()
        {
            if (battle != null && BattleSave.Supports(battle)) BattleSave.Clear();   // keluar dengan sengaja
            Meta.Save();
            EndBattle();
            Time.timeScale = 1f;
            BuildMenuScene(selStage);
            // tantangan mingguan / event kembali ke layar Tantangan; selain itu ke peta
            screen = selMode == PlayMode.TanpaAkhir ? GameScreen.Endless : selMode == PlayMode.CobaHero ? GameScreen.Hero : selMode == PlayMode.Mingguan || selMode == PlayMode.Event || selMode == PlayMode.Ekspedisi || selMode == PlayMode.LatihanFusi ? GameScreen.Tantangan : GameScreen.Peta;
            Sfx.I.SetMusic(false);
        }

        void Update()
        {
            if (screen == GameScreen.Battle && battle != null)
            {
                if (battle.ended) battle.endedFor += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                bool freeze = ui.BlocksTime || (battle.ended && !(battle.celebrating && battle.endedFor < Battle.CelebrateTime + 0.6f));
                PerfTest.Tick(this);
                if (battle == null) return;   // uji performa baru saja selesai
                Cinema.Tick(Time.unscaledDeltaTime, freeze);
                Time.timeScale = freeze ? 0f : Cinema.TimeScale(speed);
            }
            else
            {
                Time.timeScale = 1f;
                if (menuLevel != null && screen != GameScreen.Battle) showcase?.Tick(Time.deltaTime);
            }
            Meta.AddPlayTime(Time.unscaledDeltaTime);
            Atmos.Tick(Time.unscaledDeltaTime);
            // layar utama berlatar gambar: kamera 3D berhenti (hemat baterai & GPU); hidup lagi di layar lain
            if (rig != null && rig.cam != null && ui != null) rig.cam.enabled = !ui.MenuArtCovers;
            if (rig != null && rig.cam != null) rig.cam.cullingMask &= ~(1 << HeroPortrait.Layer);   // potret hero hanya untuk kamera potret
            CloudSync.Tick(Time.unscaledDeltaTime);
            Ads.Tick();
            ui.Update();
        }

#if UNITY_STANDALONE || UNITY_EDITOR
        /// <summary>Hanya ShotRunner: sembunyikan UI saat merekam klip promosi.</summary>
        public static bool HideUI;
        void OnGUI() { if (!HideUI) ui.OnGUI(); }
#else
        void OnGUI() { ui.OnGUI(); }
#endif
    }
}
