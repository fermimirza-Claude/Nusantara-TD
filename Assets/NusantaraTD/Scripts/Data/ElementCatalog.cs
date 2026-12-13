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
    }
    public static class ReplayMilestones
    {
        public const int Count = 3;
        public static int Target(int index) => index == 0 ? 15 : index == 1 ? 25 : index == 2 ? 35 : int.MaxValue;
        public static int Reward(int index) => index == 0 ? 200 : index == 1 ? 300 : index == 2 ? 450 : 0;
        public static string Key(string week, int index) => index == 0 ? "weekbonus:" + week : "weekbonus:" + week + ":" + Target(index);
        public static bool Eligible(int waves, int index, int claimed) => index >= 0 && index < Count && waves >= Target(index) && claimed <= 0;
    }

    // Fictional in-world stories, not claims about real historical traditions.
    public static class PusakaLore
    {
        public static string Tower(string tower, bool en)
        {
            switch(tower)
            {
                case "panah": return en ? "The forest wardens bind elemental energy to their arrows." : "Para penjaga rimba mengikat daya unsur pada anak panah.";
                case "meriam": return en ? "Coastal artisans temper the cannon with a mysterious alloy." : "Perajin pesisir menempa meriam dengan logam gaib.";
                case "dukun": return en ? "Guardians of the village weave protective elemental spells." : "Penjaga desa merajut mantra unsur untuk melindungi warga.";
                case "pendekar": return en ? "The warriors train to channel nature through their defensive stance." : "Para pendekar berlatih menyalurkan daya alam melalui kuda-kuda.";
                case "gamelan": return en ? "The ensemble tunes its resonance to strengthen nearby defenders." : "Ansambel penabuh menyelaraskan gema untuk menguatkan penjaga sekitar.";
                case "bambu": return en ? "Ingenious scouts shape bamboo traps that redirect elemental force." : "Pengintai merancang perangkap bambu yang membelokkan daya unsur.";
                default: return "";
            }
        }
        public static string Recipe(ElementRecipe recipe, bool en) => recipe == null ? "" :
            Tower(recipe.TowerId,en) + (recipe.IsFusion ? (en ? " Two forces unite in a new legacy." : " Dua daya berpadu menjadi pusaka baru.") : "");
    }

    public static class BossPhaseRules
    {
        public static int Phase(float hpFraction, int previous) => Math.Max(previous, hpFraction <= .33f ? 3 : hpFraction <= .66f ? 2 : 1);
        public static float ShieldFraction(int next) => next == 2 ? .02f : 0f;
    }
    // Cross-tower reactions: one trigger per enemy every 2 seconds, never recursive.
    public static class ElementReaction
    {
        public const float Window=1.5f, Cooldown=2f, Bonus=.08f;
        public static int Mask(TowerElement a,TowerElement b) =>
            (a==TowerElement.None?0:1<<(int)a)|(b==TowerElement.None?0:1<<(int)b);
        static bool Pair(int a,int b,int x,int y) =>
            ((a&(1<<x))!=0&&(b&(1<<y))!=0)||((a&(1<<y))!=0&&(b&(1<<x))!=0);
        public static int Kind(int previous,int current)
        {
            if(Pair(previous,current,1,6))return 1; // thermal shock
            if(Pair(previous,current,2,5))return 2; // conduction
            if(Pair(previous,current,7,8))return 3; // eclipse
            if(Pair(previous,current,3,4))return 4; // sandstorm
            return 0;
        }
    }
    public readonly struct BossSignature
    {
        public readonly string NameId, NameEn;
        public readonly float Shield, Heal, Haste;
        public readonly bool Cleanse;
        public BossSignature(string id,string en,float shield,float heal,float haste,bool cleanse)
        { NameId=id;NameEn=en;Shield=shield;Heal=heal;Haste=haste;Cleanse=cleanse; }
        public static BossSignature For(string id)
        {
            switch(id)
            {
                case "begu_ganjang":return new BossSignature("Bayang Memanjang","Lengthening Shadow",.015f,0,.025f,false);
                case "cindaku":return new BossSignature("Lompatan Harimau","Tiger Rush",0,0,.045f,true);
                case "buaya_putih":return new BossSignature("Sisik Putih","White Scales",.025f,.01f,0,false);
                case "nyi_blorong":return new BossSignature("Selubung Emas","Golden Veil",.035f,0,0,false);
                case "buto_ijo":return new BossSignature("Amarah Raksasa","Giant's Fury",0,0,.055f,false);
                case "singa_barong":return new BossSignature("Auman Pusaka","Relic Roar",.015f,0,.035f,true);
                case "raja_genderuwo":return new BossSignature("Benteng Bayang","Shadow Bastion",.03f,0,.01f,false);
                case "calon_arang":return new BossSignature("Mantra Terlarang","Forbidden Spell",.01f,.015f,0,true);
                case "raja_kuyang":return new BossSignature("Teror Langit","Sky Terror",0,0,.065f,false);
                case "parakang":return new BossSignature("Pulih Gaib","Spirit Renewal",0,.02f,.015f,false);
                case "suanggi":return new BossSignature("Gerhana Arwah","Spirit Eclipse",.02f,.01f,.015f,true);
                default:return new BossSignature("Daya Pusaka","Relic Power",.02f,0,0,false);
            }
        }
    }
    public static class LegendaryFusion
    {
        public const int RequiredDiscoveries=24;
        public const float BonusDamage=1.03f, BonusSpeed=1.02f;
        public static int Kind(TowerElement a,TowerElement b,TowerElement c)
        {
            if(a==TowerElement.None||b==TowerElement.None||c==TowerElement.None||a==b||a==c||b==c)return 0;
            int mask=(1<<(int)a)|(1<<(int)b)|(1<<(int)c);
            if(mask==((1<<1)|(1<<3)|(1<<5)))return 1;
            if(mask==((1<<2)|(1<<6)|(1<<4)))return 2;
            if(mask==((1<<7)|(1<<1)|(1<<4)))return 3;
            if(mask==((1<<8)|(1<<6)|(1<<3)))return 4;
            return 0;
        }
        public static string Name(int k,bool en)
        {
            switch(k){case 1:return en?"Ancient Merapi":"Merapi Purba";case 2:return en?"Ocean Storm":"Badai Samudra";case 3:return en?"Garuda Wings":"Sayap Garuda";case 4:return en?"Spirit Bastion":"Benteng Arwah";default:return "";}
        }
        public static string Key(string tower,int k)=>"legendary:"+tower+":"+k;
    }
    public static class ElementWeather
    {
        public static string Name(int n,bool en)
        { switch(n){case 1:return en?"Rain":"Hujan";case 2:return en?"Volcanic heat":"Panas Vulkanik";case 3:return en?"Storm":"Badai";case 4:return en?"Eclipse":"Gerhana";default:return en?"Clear":"Cerah";} }
        public static float Damage(int n,int mask)
        {
            int favored=n==1?(1<<2)|(1<<5):n==2?(1<<1)|(1<<3):n==3?(1<<4):n==4?(1<<7)|(1<<8):0;
            return (favored&mask)!=0?1.05f:1f;
        }
    }
    public static class ExpeditionCode
    {
        public static string Encode(string day,int blessing,bool risk) =>
            "NTD1-"+day.Replace("-","")+"-"+(1+blessing+(risk?3:0));

        public static string WithScore(string code,int waves) => code+"-"+Math.Max(0,Math.Min(12,waves));

        public static bool TryDecode(string code,out string day,out int blessing,out bool risk) =>
            TryDecode(code,out day,out blessing,out risk,out _);

        public static bool TryDecode(string code,out string day,out int blessing,out bool risk,out int score)
        {
            day=null; blessing=0; risk=false; score=-1;
            var parts=(code??"").Trim().ToUpperInvariant().Split('-');
            if((parts.Length!=3&&parts.Length!=4)||parts[0]!="NTD1"||parts[2].Length!=1||
                !int.TryParse(parts[2],out int variant)||variant<1||variant>6) return false;
            var culture=System.Globalization.CultureInfo.InvariantCulture;
            if(!DateTime.TryParseExact(parts[1],"yyyyMMdd",culture,System.Globalization.DateTimeStyles.None,out var date))return false;
            if(parts.Length==4&&(!int.TryParse(parts[3],System.Globalization.NumberStyles.None,culture,out score)||score<0||score>12))return false;
            day=date.ToString("yyyy-MM-dd",culture);
            blessing=(variant-1)%3;
            risk=variant>3;
            return true;
        }
    }}



