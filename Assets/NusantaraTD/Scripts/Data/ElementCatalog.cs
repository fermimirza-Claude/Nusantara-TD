using System;
using System.Collections.Generic;

namespace NusantaraTD
{
    // ID numerik tidak boleh diurutkan ulang ketika elemen tambahan diperkenalkan.
    public enum TowerElement { None = 0, Fire = 1, Water = 2, Earth = 3, Wind = 4, Thunder = 5, Ice = 6, Light = 7, Dark = 8 }

    /// <summary>Resep fusi adalah pasangan tak berurutan; identitas tidak bergantung pada bahasa.</summary>
    public sealed class ElementRecipe
    {
        public readonly string TowerId, Id, TitleId, TitleEn;
        public readonly TowerElement First, Second;
        public bool IsFusion => Second != TowerElement.None;
        internal ElementRecipe(string tower, TowerElement a, TowerElement b, string titleId, string titleEn)
        {
            TowerId = tower; First = a; Second = b; TitleId = titleId; TitleEn = titleEn;
            Id = tower + ":" + (int)a + ":" + (int)b;
        }
    }

    /// <summary>Angka fusi terpusat, terikat (tidak ada proc rekursif atau stacking tanpa batas).</summary>
    public readonly struct ElementProfile
    {
        public readonly float Damage, Speed, Range, Armor, Slow, Burn, Stun;
        public readonly float AuraDamage, AuraSpeed, Shock, Purify, Curse;
        public ElementProfile(TowerElement a, TowerElement b)
        {
            bool fire=a==TowerElement.Fire||b==TowerElement.Fire, water=a==TowerElement.Water||b==TowerElement.Water;
            bool earth=a==TowerElement.Earth||b==TowerElement.Earth, wind=a==TowerElement.Wind||b==TowerElement.Wind;
            bool thunder=a==TowerElement.Thunder||b==TowerElement.Thunder, ice=a==TowerElement.Ice||b==TowerElement.Ice;
            bool light=a==TowerElement.Light||b==TowerElement.Light, dark=a==TowerElement.Dark||b==TowerElement.Dark;
            Damage=Math.Min(1.18f,(fire?1.12f:1f)*(fire&&water?1.03f:1f)*(dark?1.06f:1f)*(thunder?1.04f:1f));
            Speed=(wind?1.10f:1f)*(fire&&wind?1.03f:1f)*(thunder&&wind?1.02f:1f);
            Range=Math.Min(1.13f,(water?1.08f:1f)*(water&&wind?1.03f:1f)*(ice?1.03f:1f));
            Armor=Math.Min(.12f,(earth?(wind? .10f:.06f):0f)+(light&&earth? .04f:0f));
            Slow=ice?(water? .22f:earth? .20f:wind? .18f:.16f):water?(earth? .18f:.12f):0f;
            Burn=fire?(earth? .12f:dark? .11f:light? .10f:.08f):0f;
            Stun=earth?(wind? .12f:thunder? .11f:.08f):thunder&&ice? .08f:0f;
            AuraDamage=(earth? .02f:0f)+(light? .03f:0f); AuraSpeed=(wind? .04f:0f)+(thunder&&light? .02f:0f);
            Shock=thunder?(fire? .10f:water? .09f:wind? .08f:dark? .07f:.06f):0f;
            Purify=light?(dark? .16f:fire? .15f:ice? .14f:.12f):0f;
            Curse=dark?(water? .10f:earth? .09f:ice? .09f:wind? .08f:.07f):0f;
        }
        public const float BurnDuration=1.2f, SlowDuration=.65f, StunCooldown=1f;
        public static int Cost(int baseCost, bool fusion) => (int)Math.Round(baseCost*(fusion?1.25:0.75),MidpointRounding.ToEven);
    }

    public static class ElementCatalog
    {
        static readonly string[] towerIds = { "panah", "meriam", "dukun", "pendekar", "gamelan", "bambu" };
        static readonly string[] towerNames = { "Panah", "Meriam", "Dukun", "Pendekar", "Gamelan", "Bambu" };
        static readonly string[] towerEnglish = { "Arrow", "Cannon", "Shaman", "Warrior", "Gamelan", "Bamboo" };
        public const int ElementCount = 8;
        static readonly string[] elementsId = { "", "Bara", "Tirta", "Bumi", "Bayu", "Guntur", "Beku", "Surya", "Bayang" };
        static readonly string[] elementsEn = { "", "Ember", "Water", "Earth", "Gale", "Thunder", "Frost", "Light", "Shadow" };
        // Urutan pasangan: a=1..8, b=a+1..8. ID numerik lama tetap identik.
        static readonly string[] fusionId = { "Uap", "Magma", "Badai Api", "Plasma", "Kejut Termal", "Api Surya", "Api Gaib",
            "Lumpur", "Badai Laut", "Badai Listrik", "Gletser", "Tirta Suci", "Rawa Kutukan",
            "Badai Pasir", "Magnet", "Kristal", "Pusaka Emas", "Batu Kutukan",
            "Topan Petir", "Badai Salju", "Angin Surya", "Angin Arwah",
            "Guntur Beku", "Kilat Suci", "Guntur Gaib",
            "Prisma", "Es Hitam", "Gerhana" };
        static readonly string[] fusionEn = { "Steam", "Magma", "Firestorm", "Plasma", "Thermal Shock", "Solar Fire", "Spirit Flame",
            "Mud", "Sea Storm", "Electric Storm", "Glacier", "Holy Water", "Cursed Marsh",
            "Sandstorm", "Magnet", "Crystal", "Golden Relic", "Cursed Stone",
            "Thunder Cyclone", "Blizzard", "Solar Wind", "Spirit Wind",
            "Frozen Thunder", "Holy Lightning", "Spirit Thunder",
            "Prism", "Black Ice", "Eclipse" };
        static readonly Dictionary<string, ElementRecipe> byId = new Dictionary<string, ElementRecipe>(StringComparer.Ordinal);
        static readonly List<ElementRecipe> recipes = new List<ElementRecipe>(216);
        public static IReadOnlyList<ElementRecipe> All { get; }

        static ElementCatalog()
        {
            for (int tower = 0; tower < towerIds.Length; tower++)
            {
                for (int a = 1; a <= ElementCount; a++)
                    Register(tower, (TowerElement)a, TowerElement.None, elementsId[a], elementsEn[a]);
                int pair = 0;
                for (int a = 1; a <= ElementCount; a++)
                    for (int b = a + 1; b <= ElementCount; b++, pair++)
                        Register(tower, (TowerElement)a, (TowerElement)b, fusionId[pair], fusionEn[pair]);
            }
            All = recipes.AsReadOnly();
        }

        static void Register(int tower, TowerElement a, TowerElement b, string id, string en)
        {
            var recipe = new ElementRecipe(towerIds[tower], a, b, towerNames[tower] + " " + id, towerEnglish[tower] + " of " + en);
            byId.Add(recipe.Id, recipe); recipes.Add(recipe);
        }

        public static bool TryGet(string tower, TowerElement a, TowerElement b, out ElementRecipe recipe)
        {
            recipe = null;
            if (string.IsNullOrEmpty(tower) || a < TowerElement.None || a > TowerElement.Dark || b < TowerElement.None || b > TowerElement.Dark || a == b) return false;
            if (a == TowerElement.None || (b != TowerElement.None && a > b)) { var temp = a; a = b; b = temp; }
            return byId.TryGetValue(tower + ":" + (int)a + ":" + (int)b, out recipe);
        }

        // Disimpan via statIds/statVals yang sudah di-merge dengan max, tanpa migrasi skema.
        public static string DiscoveryKey(ElementRecipe recipe) => recipe == null ? null : "element:" + recipe.Id;
    }

    // Each independent branch can be unlocked once by collecting distinct recipes.
    public static class TowerMastery
    {
        public const int MaxDiscoveries = 36;
        public const int BranchCount = 3;
        public static int Required(int branch, int rank) =>
            branch < 0 || branch >= BranchCount || rank < 1 || rank > 3 ? int.MaxValue : rank * 4 + branch * 4;
        public static string Key(string tower, int branch) => "mastery:" + tower + ":" + branch;
        public static int Rank(int found, int branch, int stored)
        {
            int r = Math.Max(0, Math.Min(3, stored));
            while (r > 0 && found < Required(branch, r)) r--;
            return r;
        }
        public static bool CanUnlock(int found, int branch, int rank) =>
            rank >= 0 && rank < 3 && found >= Required(branch, rank + 1);
        public static float Multiplier(int rank) => 1f + .01f * Math.Max(0, Math.Min(3, rank));
    }}



