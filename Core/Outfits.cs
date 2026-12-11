using System;
using System.Collections.Generic;
using System.Linq;

namespace SandboxStartCustomization.Core
{
    /// <summary>The gear vanilla gives the player in a start type (docs/notes/api-facts-1.5.7.md section 16, D-013).</summary>
    public enum StartGear
    {
        /// <summary>Simple character-creation gear: Default, Mercenary, Outlaw and start types this mod does not know.</summary>
        Creation,

        /// <summary>A town notable's outfit: Trader and Merchant Venturer.</summary>
        Notable,

        /// <summary>The beggar robe: Beggar.</summary>
        Beggar,

        /// <summary>The gear a lord template gives, kept as it is: Vassal, King and Fleet Admiral.</summary>
        Lord,
    }

    /// <summary>What one relative of the player is dressed in.</summary>
    public enum Outfit
    {
        Keep,
        BeggarAdult,
        BeggarChild,
        CreationAdult,
        NotableAdult,
        ChildClothes,
        TeenClothes,
    }

    /// <summary>Relatives are dressed the way vanilla dresses the player in that start (D-013).</summary>
    public static class Outfits
    {
        /// <summary>
        /// Lord starts keep the gear at any age. A beggar's family wears the robe; adults also get the beggar's sword.
        /// Other starts dress adults like the player, and minors in simple child (below <paramref name="teenAge"/>) or teen clothes.
        /// </summary>
        public static Outfit For(StartGear gear, int age, int comesOfAge, int teenAge)
        {
            bool isAdult = age >= comesOfAge;
            switch (gear)
            {
                case StartGear.Lord:
                    return Outfit.Keep;
                case StartGear.Beggar:
                    return isAdult ? Outfit.BeggarAdult : Outfit.BeggarChild;
                default:
                    if (isAdult)
                    {
                        return gear == StartGear.Notable ? Outfit.NotableAdult : Outfit.CreationAdult;
                    }

                    return age < teenAge ? Outfit.ChildClothes : Outfit.TeenClothes;
            }
        }
    }

    /// <summary>
    /// Ids of vanilla's character-creation equipment rosters (facts section 16): adult
    /// <c>player_char_creation_{culture}_{background}_{m|f}</c>, child <c>player_char_creation_childhood_age_...</c> and
    /// teen <c>player_char_creation_education_age_...</c>. The background is one token without "_".
    /// </summary>
    public static class CreationOutfitIds
    {
        /// <summary>The roster vanilla creation falls back to.</summary>
        public const string Fallback = "player_char_creation_default";

        private const string Prefix = "player_char_creation_";
        private const string ChildPrefix = Prefix + "childhood_age_";
        private const string TeenPrefix = Prefix + "education_age_";

        /// <summary>Adult backgrounds that have rosters but no creation path reaches them (facts section 16).</summary>
        private static readonly string[] Unreachable = { "6", "shipmaster" };

        public static bool IsAdult(string id, string culture, bool isFemale)
        {
            string background = Background(id, Prefix, culture, isFemale);
            return background != null && !Unreachable.Contains(background);
        }

        public static bool IsChild(string id, string culture, bool isFemale)
        {
            return Background(id, ChildPrefix, culture, isFemale) != null;
        }

        public static bool IsTeen(string id, string culture, bool isFemale)
        {
            return Background(id, TeenPrefix, culture, isFemale) != null;
        }

        private static string Background(string id, string prefix, string culture, bool isFemale)
        {
            string head = prefix + culture + "_";
            string tail = isFemale ? "_f" : "_m";
            if (id == null || !id.StartsWith(head, StringComparison.Ordinal) || !id.EndsWith(tail, StringComparison.Ordinal))
            {
                return null;
            }

            int length = id.Length - head.Length - tail.Length;
            if (length <= 0)
            {
                return null;
            }

            string background = id.Substring(head.Length, length);
            return background.IndexOf('_') >= 0 ? null : background;
        }
    }

    /// <summary>
    /// How the relatives of one start were dressed. Each relative adds one outcome; <see cref="NotableNone"/> is added on top
    /// when no notable of that sex was found and the creation path ran instead. R3 reads each key as <c>outfit.{key}</c>.
    /// </summary>
    public sealed class OutfitTally
    {
        public const string Keep = "keep";
        public const string BeggarAdult = "beggar_adult";
        public const string BeggarChild = "beggar_child";
        public const string CreationAdult = "creation_adult";

        /// <summary>An adult dressed from <see cref="CreationOutfitIds.Fallback"/>: no roster of the culture fits.</summary>
        public const string CreationDefault = "creation_default";

        public const string NotableAdult = "notable_adult";
        public const string NotableNone = "notable_none";
        public const string ChildClothes = "child_clothes";
        public const string TeenClothes = "teen_clothes";

        /// <summary>No outfit was found, so the relative kept the gear the game gave it.</summary>
        public const string Missing = "missing";

        public static readonly IReadOnlyList<string> Keys = new[]
        {
            Keep, BeggarAdult, BeggarChild, CreationAdult, CreationDefault, NotableAdult, NotableNone, ChildClothes, TeenClothes, Missing,
        };

        private readonly Dictionary<string, int> _counts = new Dictionary<string, int>(StringComparer.Ordinal);

        public void Add(string key)
        {
            if (!Keys.Contains(key))
            {
                throw new ArgumentException("Unknown outfit key: " + key, nameof(key));
            }

            _counts[key] = Count(key) + 1;
        }

        public int Count(string key)
        {
            return _counts.TryGetValue(key, out int count) ? count : 0;
        }
    }
}
