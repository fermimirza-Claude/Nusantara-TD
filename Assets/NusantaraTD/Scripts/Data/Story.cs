namespace NusantaraTD
{
    /// <summary>
    /// Cerita kampanye: Cermin Penjaga pecah menjadi sepuluh keping, satu di tiap wilayah. Tiap bab punya adegan pembuka
    /// (sebelum stage pertama) dan penutup (setelah boss tumbang), masing-masing dua kalimat. Teks dua bahasa langsung di sini.
    /// Gambar: Resources/Story/bab01_in.jpg, bab01_out.jpg, dst. (Tools/blender/story.py).
    /// Cerita ini fiksi; tokoh sejarah tidak diberi dialog.
    /// </summary>
    public static class Story
    {
        public struct Line
        {
            public string who, whoEn, id, en;
            public string Who => Loc.En ? whoEn : who;
            public string Text => Loc.En ? en : id;
        }

        const string Ki = "Ki Juru Kunci", KiEn = "The Gatekeeper";

        static Line K(string id, string en) => new Line { who = Ki, whoEn = KiEn, id = id, en = en };
        static Line B(string who, string id, string en) => new Line { who = who, whoEn = who, id = id, en = en };

        /// <summary>[bab, 0 = pembuka / 1 = penutup] -> dua baris.</summary>
        static readonly Line[][][] Scenes =
        {
            new[] {
                new[] { K("Cermin Penjaga pecah malam ini. Sepuluh kepingnya jatuh di sepuluh penjuru Nusantara, dan gerbang alam gaib terbuka.", "The Guardian Mirror shattered tonight. Its ten shards fell across the archipelago, and the spirit gate stands open."),
                        B("Begu Ganjang", "Bayanganku memanjang setiap kali ada yang menengadah. Tataplah aku, Penjaga.", "My shadow grows each time someone looks up. Look at me, Guardian.") },
                new[] { K("Bayangan panjang itu lenyap, dan keping pertama kembali. Warga berani menyalakan pelita lagi.", "The long shadow is gone and the first shard is home. The villagers dare to light their lamps again."),
                        K("Tapi jejak harimau berkaki terbalik muncul di selatan. Kita ke Kerinci.", "But tiger tracks, printed backwards, have appeared in the south. We go to Kerinci.") } },
            new[] {
                new[] { K("Di ngarai ini, orang asing yang tidak punya lekuk di bawah hidungnya tidak boleh diajak pulang.", "In these canyons, never bring home a stranger with no groove beneath the nose."),
                        B("Cindaku", "Hutan punya perjanjian dengan manusia. Kalian yang melanggarnya lebih dulu.", "The forest had a pact with your kind. You broke it first.") },
                new[] { K("Cindaku kembali menjadi penjaga hutan. Ia menyerahkan keping kedua tanpa berkata apa-apa.", "Cindaku returns to guarding the forest. It gives up the second shard without a word."),
                        K("Air Sungai Musi mendadak surut. Sesuatu yang besar sedang bergerak di dasarnya.", "The Musi River has suddenly dropped. Something large is moving along its bed.") } },
            new[] {
                new[] { K("Nelayan tidak melaut selama tujuh hari. Katanya, muara itu sekarang punya mata.", "The fishermen have stayed ashore for seven days. They say the river mouth has eyes now."),
                        B("Siluman Buaya Putih", "Sungai ini rumahku sebelum ada jembatan, sebelum ada kota.", "This river was my home before the bridge, before the city.") },
                new[] { K("Ia menyelam kembali ke palung terdalam, dan airnya jernih lagi. Tiga keping sudah terkumpul.", "It sinks back to the deepest trench, and the water runs clear again. Three shards recovered."),
                        K("Emas di Batavia lenyap dari peti yang masih terkunci. Itu ulah tuyul, dan tuyul selalu punya majikan.", "Gold is vanishing from locked chests in Batavia. That is tuyul work, and a tuyul always has a master.") } },
            new[] {
                new[] { K("Ada yang menjanjikan kekayaan tanpa kerja. Harganya baru disebut setelah tanganmu terulur.", "Someone is promising wealth without work. The price is only named once your hand is out."),
                        B("Nyi Blorong", "Sisikku emas, senyumku perjanjian. Mendekatlah, Penjaga.", "My scales are gold, my smile a contract. Come closer, Guardian.") },
                new[] { K("Perjanjiannya terbakar satu per satu. Orang-orang pulang dengan tangan kosong, tapi merdeka.", "Her contracts burn one by one. The people go home empty-handed, but free."),
                        K("Candi-candi di timur bergetar tiap malam. Langkah raksasa, dan ia sedang lapar.", "The temples to the east tremble every night. Giant footsteps, and it is hungry.") } },
            new[] {
                new[] { K("Lereng Merapi biasanya ramai oleh burung. Malam ini hanya ada satu suara: perut yang keroncongan.", "The slopes of Merapi are usually loud with birds. Tonight there is one sound: a growling stomach."),
                        B("Buto Ijo", "Timun! Mana gadis timun itu? Kalau tidak ada, desa ini pun jadi!", "Cucumber! Where is that cucumber girl? If she is gone, this village will do!") },
                new[] { K("Buto Ijo tertidur pulas di lumpur. Setengah cermin sudah utuh, dan aku melihat wajah di dalamnya.", "Buto Ijo sleeps soundly in the mud. Half the mirror is whole, and I see a face inside it."),
                        K("Bukan wajahku. Jangan tanya dulu. Ponorogo memanggil dengan suara gong.", "Not my face. Do not ask yet. Ponorogo is calling, with the sound of a gong.") } },
            new[] {
                new[] { K("Topeng itu dibuat untuk menari, bukan untuk memangsa. Ada yang membangunkannya terlalu dini.", "That mask was made for dancing, not for hunting. Someone woke it too soon."),
                        B("Singa Barong", "Tabuh gongnya lebih keras! Aku belum selesai menari!", "Strike the gong harder! My dance is not finished!") },
                new[] { K("Gong berhenti. Topeng itu kembali ringan, dan anak-anak sudah berani menyentuh bulu meraknya.", "The gong falls silent. The mask is light again, and children dare to touch its peacock feathers."),
                        K("Seberang selat, sesajen membusuk sebelum pagi. Sang ratu ilmu hitam sudah tahu kita datang.", "Across the strait, offerings rot before dawn. The queen of dark arts knows we are coming.") } },
            new[] {
                new[] { K("Murid-muridnya terbang tanpa badan. Jangan hitung lampu di langit malam ini; sebagian bukan lampu.", "Her students fly without their bodies. Do not count the lights in the sky tonight; some are not lights."),
                        B("Calon Arang", "Mereka mengusir anakku, lalu berani menyebutku jahat.", "They cast out my daughter, then dared to call me wicked.") },
                new[] { K("Dendamnya reda bersama hujan pertama. Kadang yang kita lawan hanyalah luka yang dibiarkan terlalu lama.", "Her anger passes with the first rain. Sometimes the thing we fight is a wound left open too long."),
                        K("Tujuh keping. Wajah di cermin mulai tersenyum. Kita ke rimba Borneo, cepat.", "Seven shards. The face in the mirror has begun to smile. To the forests of Borneo, quickly.") } },
            new[] {
                new[] { K("Di sungai ini, rumah panggung menaruh duri di bawah lantainya. Sekarang kamu tahu sebabnya.", "On this river, stilt houses keep thorns beneath the floor. Now you know why."),
                        B("Raja Kuyang", "Badan hanya beban. Tinggalkan badanmu, terbanglah bersamaku.", "A body is only weight. Leave yours behind and fly with me.") },
                new[] { K("Fajar menangkapnya sebelum ia menemukan badannya. Langit rimba kembali milik enggang.", "Dawn catches it before it can find its body. The forest sky belongs to the hornbills again."),
                        K("Di Sulawesi, seseorang di antara warga bukan warga. Ia sudah tinggal di sana selama tiga puluh tahun.", "In Sulawesi, one of the villagers is not a villager. It has lived there for thirty years.") } },
            new[] {
                new[] { K("Ia menyapa, ikut gotong royong, dan hafal semua nama. Hanya anjing yang tidak pernah percaya.", "It greets everyone, lends a hand, knows every name. Only the dogs never trusted it."),
                        B("Parakang", "Aku pohon pisang, aku kucing, aku tetanggamu. Pilih, mana yang akan kau serang?", "I am the banana tree, the cat, your neighbour. Choose: which one will you strike?") },
                new[] { K("Setelah topengnya jatuh, desa itu menangis. Mereka kehilangan tetangga yang tidak pernah ada.", "When the disguise falls, the village weeps. They have lost a neighbour who never existed."),
                        K("Tinggal satu keping. Aku juga mengenali wajah di cermin sekarang. Itu dia yang memecahkannya.", "One shard left. I recognise the face in the mirror now. It is the one who broke it.") } },
            new[] {
                new[] { K("Suanggi tidak mencari emas atau darah. Ia ingin gerbang tetap terbuka supaya tidak sendirian lagi.", "Suanggi wants neither gold nor blood. It wants the gate left open, so it will never be alone again."),
                        B("Suanggi", "Kau kumpulkan sembilan keping untukku, Penjaga. Terima kasih. Serahkan.", "You gathered nine shards for me, Guardian. Thank you. Now hand them over.") },
                new[] { K("Cermin Penjaga utuh kembali, dan gerbang itu menutup. Dari Sabang sampai Merauke, pelita menyala.", "The Guardian Mirror is whole and the gate has closed. From Sabang to Merauke, the lamps are lit."),
                        K("Istirahatlah. Hanya saja, tiap Malam Satu Suro cermin itu retak sedikit. Aku akan membangunkanmu.", "Rest now. Only, on every Satu Suro night the mirror cracks a little. I will wake you.") } },
        };

        public static int Count => Scenes.Length;

        public static Line[] Get(int chapter, bool outro) =>
            chapter >= 0 && chapter < Scenes.Length ? Scenes[chapter][outro ? 1 : 0] : null;

        public static string ImageKey(int chapter, bool outro) => "Story/bab" + (chapter + 1).ToString("00") + (outro ? "_out" : "_in");

        /// <summary>Penanda sudah ditonton (penghitung umum di simpanan, ikut aturan gabung nilai terbesar).</summary>
        public static string SeenKey(int chapter, bool outro) => "story:" + (chapter + 1) + (outro ? ":out" : ":in");
    }
}
