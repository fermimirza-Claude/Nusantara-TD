using System;
using System.Collections.Generic;

namespace NusantaraTD
{
    // ID numerik tidak boleh diurutkan ulang ketika elemen tambahan diperkenalkan.
    public enum TowerElement { None = 0, Fire = 1, Water = 2, Earth = 3, Wind = 4 }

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

    public static class ElementCatalog
    {
        static readonly string[] towerIds = { "panah", "meriam", "dukun", "pendekar", "gamelan", "bambu" };
        static readonly string[] towerNames = { "Panah", "Meriam", "Dukun", "Pendekar", "Gamelan", "Bambu" };
        static readonly string[] towerEnglish = { "Arrow", "Cannon", "Shaman", "Warrior", "Gamelan", "Bamboo" };
        static readonly string[] elementsId = { "", "Bara", "Tirta", "Bumi", "Bayu" };
        static readonly string[] elementsEn = { "", "Ember", "Water", "Earth", "Gale" };
        static readonly string[] fusionId = { "Uap", "Magma", "Badai Api", "Lumpur", "Badai Laut", "Badai Pasir" };
        static readonly string[] fusionEn = { "Steam", "Magma", "Firestorm", "Mud", "Sea Storm", "Sandstorm" };
        static readonly Dictionary<string, ElementRecipe> byId = new Dictionary<string, ElementRecipe>(StringComparer.Ordinal);
        static readonly List<ElementRecipe> recipes = new List<ElementRecipe>(60);
        public static IReadOnlyList<ElementRecipe> All { get; }

        static ElementCatalog()
        {
            for (int tower = 0; tower < towerIds.Length; tower++)
            {
                for (int a = 1; a <= 4; a++)
                    Register(tower, (TowerElement)a, TowerElement.None, elementsId[a], elementsEn[a]);
                int pair = 0;
                for (int a = 1; a <= 4; a++)
                    for (int b = a + 1; b <= 4; b++, pair++)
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
            if (string.IsNullOrEmpty(tower) || a < TowerElement.None || a > TowerElement.Wind || b < TowerElement.None || b > TowerElement.Wind || a == b) return false;
            if (a == TowerElement.None || (b != TowerElement.None && a > b)) { var temp = a; a = b; b = temp; }
            return byId.TryGetValue(tower + ":" + (int)a + ":" + (int)b, out recipe);
        }

        // Disimpan via statIds/statVals yang sudah di-merge dengan max, tanpa migrasi skema.
        public static string DiscoveryKey(ElementRecipe recipe) => recipe == null ? null : "element:" + recipe.Id;
    }
}
