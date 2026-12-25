using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Purchasing;
#endif

namespace NusantaraTD
{
    /// <summary>Satu produk Google Play (sekali beli, permanen).</summary>
    public class PaidProduct
    {
        public string id, nameId, nameEn, descId, descEn;
        public string[] heroes = new string[0], skins = new string[0];
        public bool endless;

        public string Name => Loc.En ? nameEn : nameId;
        public string Desc => Loc.En ? descEn : descId;
    }

    /// <summary>
    /// Toko Premium: katalog, kepemilikan, dan pembelian lewat Google Play Billing (Unity IAP).
    /// Aturan: tidak ada barang acak, tidak ada barang habis pakai. Hero khusus setara hero gratis
    /// (dicek `Tools/balance_sim/sim.py --heroes`), dan seluruh kampanye bisa ditamatkan tanpa membeli apa pun.
    /// Kepemilikan terakhir yang dikonfirmasi Google Play disimpan di HP supaya tetap berlaku saat offline;
    /// tidak pernah ikut cloud save karena melekat pada akun Google Play.
    /// </summary>
    public static class PaidStore
    {
        public const string SupporterId = "nusantara_supporter_pack", SkinPackId = "nusantara_skin_pack",
                            HeroBundleId = "nusantara_hero_bundle", EndlessId = "nusantara_endless";

        public static readonly List<PaidProduct> Products = new List<PaidProduct>
        {
            new PaidProduct { id = "nusantara_hero_hanoman", heroes = new[] { "hanoman" }, nameId = "Hanoman", nameEn = "Hanoman",
                descId = "Senapati kera putih. Lincah, melompat menyerang musuh terbang.", descEn = "White monkey commander. Agile, leaps at flying enemies." },
            new PaidProduct { id = "nusantara_hero_candrakirana", heroes = new[] { "candrakirana" }, nameId = "Candra Kirana", nameEn = "Candra Kirana",
                descId = "Putri Keong Mas, penyihir yang mengurung kerumunan.", descEn = "Golden Snail princess, a mage who seals crowds." },
            new PaidProduct { id = "nusantara_hero_lembuswana", heroes = new[] { "lembuswana" }, nameId = "Lembuswana", nameEn = "Lembuswana",
                descId = "Makhluk Kutai yang kokoh, hentakannya membuat pingsan.", descEn = "Sturdy beast of Kutai with a stunning stomp." },
            new PaidProduct { id = HeroBundleId, heroes = new[] { "hanoman", "candrakirana", "lembuswana" }, nameId = "Bundel 3 Hero", nameEn = "3 Hero Bundle",
                descId = "Hanoman, Candra Kirana, dan Lembuswana sekaligus.", descEn = "Hanoman, Candra Kirana and Lembuswana together." },
            new PaidProduct { id = EndlessId, endless = true, nameId = "Endless Nusantara", nameEn = "Endless Nusantara",
                descId = "Mode tanpa akhir di 9 wilayah lain.", descEn = "Endless mode in 9 more regions." },
            new PaidProduct { id = SkinPackId, skins = new[] { "bara_krakatau", "salju_jayawijaya", "emas_sriwijaya", "badai_selatan" }, nameId = "Paket 4 Skin", nameEn = "4 Skin Pack",
                descId = "Empat tampilan hero dengan efek ganda. Kosmetik.", descEn = "Four hero looks with double effects. Cosmetic." },
            new PaidProduct { id = SupporterId, skins = new[] { "penjaga_nusantara" }, nameId = "Paket Pendukung", nameEn = "Supporter Pack",
                descId = "Skin Penjaga Nusantara, dukung game ini.", descEn = "The Guardian of Nusantara skin, to support development." },
        };

        public static PaidProduct Get(string id) => Products.Find(p => p.id == id);

        // ------------------------------------------------------------ kepemilikan
        const string OwnedKey = "NTD_Paid", OldSupporterKey = "NTD_Supporter";
        static HashSet<string> owned;

        static HashSet<string> OwnedSet
        {
            get
            {
                if (owned != null) return owned;
                owned = new HashSet<string>(PlayerPrefs.GetString(OwnedKey, "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                if (PlayerPrefs.GetInt(OldSupporterKey, 0) == 1) owned.Add(SupporterId);   // dari versi sebelum ada katalog
                return owned;
            }
        }

        static void SetOwned(HashSet<string> now)
        {
            if (OwnedSet.SetEquals(now)) return;
            owned = now;
            PlayerPrefs.SetString(OwnedKey, string.Join(",", now));
            PlayerPrefs.DeleteKey(OldSupporterKey);
            PlayerPrefs.Save();
            Meta.EnsureHero();     // pengembalian dana: hero terpilih yang tidak lagi dimiliki diganti
        }

        // ------------------------------------------------------------ kode peninjau
        // Peninjau Google Play tidak boleh membeli, jadi satu kode membuka semua isi berbayar di HP itu (Setelan: ketuk versi 5x).
        // Repo ini publik: yang disimpan hanya SHA-256 kodenya. Kodenya sendiri hanya ada di Play Console > Detail login.
        const string ReviewHash = "fb49b5c0988d53e0c4fb9f76b292384185fc50a7412065eb9e320ed489598db1", ReviewKey = "NTD_Review";
        static int review = -1;
        static bool Review
        {
            get { if (review < 0) review = PlayerPrefs.GetInt(ReviewKey, 0); return review == 1; }
        }

        public static bool RedeemReview(string code)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in (code ?? "").ToUpperInvariant()) if (char.IsLetterOrDigit(c)) sb.Append(c);
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                var hex = new System.Text.StringBuilder();
                foreach (byte x in sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(sb.ToString()))) hex.Append(x.ToString("x2"));
                if (hex.ToString() != ReviewHash) return false;
            }
            review = 1; PlayerPrefs.SetInt(ReviewKey, 1); PlayerPrefs.Save();
            return true;
        }

        static bool Has(string id) => Review || OwnedSet.Contains(id);

        static void AddOwned(string id) { var s = new HashSet<string>(OwnedSet) { id }; SetOwned(s); }

        /// <summary>Produk dimiliki langsung, atau seluruh isinya sudah dimiliki lewat produk lain (mis. bundel).</summary>
        public static bool Owned(PaidProduct p)
        {
            if (p == null) return false;
            if (Has(p.id)) return true;
            if (p.endless || p.skins.Length > 0 || p.heroes.Length == 0) return false;
            foreach (var h in p.heroes) if (!OwnsHero(h)) return false;
            return true;
        }

        public static bool IsPaidHero(string id) => Array.IndexOf(SaveData.PaidHeroes, id) >= 0;
        public static bool IsPaidSkin(string id) => Products.Exists(p => Array.IndexOf(p.skins, id) >= 0);
        public static bool OwnsHero(string id) => Products.Exists(p => Has(p.id) && Array.IndexOf(p.heroes, id) >= 0);
        public static bool OwnsSkin(string id) => Products.Exists(p => Has(p.id) && Array.IndexOf(p.skins, id) >= 0);
        public static bool EndlessOwned => Has(EndlessId);
        /// <summary>Produk satuan untuk satu hero.</summary>
        public static PaidProduct ForHero(string heroId) => Products.Find(p => p.heroes.Length == 1 && p.heroes[0] == heroId);

        // ------------------------------------------------------------ harga & pembelian
        static readonly Dictionary<string, string> prices = new Dictionary<string, string>();
        /// <summary>Harga dari Google Play dalam mata uang pemain; null bila produk belum tersedia.</summary>
        public static string Price(string id) => prices.TryGetValue(id, out var v) ? v : null;
        public static bool Busy { get; private set; }

#if UNITY_ANDROID && !UNITY_EDITOR
        static StoreController store;
        static bool connected;

        /// <summary>Hubungkan ke Google Play, muat harga, lalu cocokkan kepemilikan (juga dipakai tombol Pulihkan).</summary>
        public static async void Refresh()
        {
            if (Busy) return;
            Busy = true;
            try
            {
                if (store == null)
                {
                    store = UnityIAPServices.StoreController();
                    store.OnProductsFetched += products =>
                    {
                        prices.Clear();
                        foreach (var product in products)
                            if (product.availableToPurchase) prices[product.definition.id] = product.metadata.localizedPriceString;
                        store.FetchPurchases();
                    };
                    store.OnProductsFetchFailed += _ => Busy = false;
                    store.OnPurchasesFetchFailed += _ => Busy = false;
                    store.OnStoreDisconnected += _ => { connected = false; Busy = false; prices.Clear(); };
                    store.OnPurchasesFetched += orders =>
                    {
                        // sekali tetapkan: hindari berkedip "belum dimiliki" di tengah pemeriksaan
                        var now = new HashSet<string>();
                        foreach (var order in orders.ConfirmedOrders) Collect(order, now);
                        SetOwned(now);
                        Busy = false;
                    };
                    store.OnPurchasePending += order =>
                    {
                        var got = new HashSet<string>();
                        Collect(order, got);
                        foreach (var id in got) AddOwned(id);
                        if (got.Count > 0) store.ConfirmPurchase(order);
                        Busy = false;
                    };
                    store.OnPurchaseFailed += _ => Busy = false;
                    store.OnPurchaseDeferred += _ => Busy = false;
                }
                if (!connected) { await store.Connect(); connected = true; }
                var defs = new List<ProductDefinition>();
                foreach (var p in Products) defs.Add(new ProductDefinition(p.id, ProductType.NonConsumable));
                store.FetchProducts(defs);
            }
            catch (Exception e) { Busy = false; Debug.LogWarning("Toko Premium: " + e.GetType().Name); }
        }

        static void Collect(Order order, HashSet<string> into)
        {
            foreach (var item in order.CartOrdered.Items())
                if (Get(item.Product.definition.id) != null) into.Add(item.Product.definition.id);
        }

        public static void Buy(string id)
        {
            if (!connected || Busy || OwnedSet.Contains(id) || string.IsNullOrEmpty(Price(id))) return;
            Busy = true;
            try { store.PurchaseProduct(id); }
            catch (Exception e) { Busy = false; Debug.LogWarning("Toko Premium: " + e.GetType().Name); }
        }
#else
        public static void Refresh() { }
        public static void Buy(string id) { }
#endif

#if UNITY_STANDALONE || UNITY_EDITOR
        /// <summary>Hanya ShotRunner: harga contoh dan kepemilikan sementara (tidak disimpan).</summary>
        public static void ShotSetup(params string[] own)
        {
            owned = new HashSet<string>(own);
            string[] rp = { "Rp25.000", "Rp25.000", "Rp25.000", "Rp59.000", "Rp39.000", "Rp29.000", "Rp15.000" };
            for (int i = 0; i < Products.Count; i++) prices[Products[i].id] = rp[i];
        }
#endif
    }
}
