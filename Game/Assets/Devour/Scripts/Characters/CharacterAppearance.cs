using System;
using UnityEngine;

namespace Devour
{
    public enum Headwear { StrawKasa, Hood, Topknot, Bare, Helmet }
    public enum Weapon { None, Sword, Spear, Club }
    public enum Sex { Male, Female }
    public enum Outfit { Peasant, Ranger, BareBody }
    public enum Hair { SimpleParted, Long, Buzzed, BunsOrNone }

    /// <summary>Everything the character creator can change. Saved as JSON in PlayerPrefs.</summary>
    [Serializable]
    public class CharacterAppearance
    {
        public string name = "Kaen";
        public Headwear headwear = Headwear.StrawKasa;
        public int skinTone = 2;
        public Color cloth = new Color(0.78f, 0.78f, 0.82f);
        public Color accent = new Color(0.95f, 0.18f, 0.1f);
        public Color pants = new Color(0.32f, 0.34f, 0.42f);
        public Color hatColor = new Color(0.92f, 0.9f, 0.85f);
        public float height = 1f;
        public float build = 1f;
        public bool scarf = true;
        public bool armor = true;
        public GlyphSet clothGlyphs = GlyphSet.Strokes;
        public Weapon weapon = Weapon.Sword;
        // real-model options (Quaternius CC0 kits)
        public Sex sex = Sex.Male;
        public Outfit outfit = Outfit.Peasant;   // he is a farm boy
        public Hair hair = Hair.SimpleParted;
        public bool beard = false;
        public bool zombieGait = false;          // shambling monster locomotion (troll)

        public static readonly Color[] SkinTones =
        {
            new Color(0.98f, 0.85f, 0.72f), new Color(0.92f, 0.74f, 0.58f), new Color(0.82f, 0.6f, 0.44f),
            new Color(0.66f, 0.46f, 0.32f), new Color(0.48f, 0.32f, 0.22f), new Color(0.34f, 0.23f, 0.17f),
        };

        public static readonly Color[] Swatches =
        {
            new Color(0.95f, 0.18f, 0.1f), new Color(0.95f, 0.55f, 0.15f), new Color(0.95f, 0.85f, 0.35f),
            new Color(0.35f, 0.8f, 0.4f), new Color(0.25f, 0.85f, 0.85f), new Color(0.3f, 0.5f, 0.95f),
            new Color(0.65f, 0.35f, 0.95f), new Color(0.92f, 0.9f, 0.85f), new Color(0.55f, 0.55f, 0.6f),
            new Color(0.32f, 0.34f, 0.42f), new Color(0.18f, 0.18f, 0.2f), new Color(0.55f, 0.38f, 0.24f),
        };

        public Color Skin => SkinTones[Mathf.Clamp(skinTone, 0, SkinTones.Length - 1)];

        const string Key = "devour.appearance";
        public static CharacterAppearance Load()
        {
            if (PlayerPrefs.HasKey(Key))
            {
                try { return JsonUtility.FromJson<CharacterAppearance>(PlayerPrefs.GetString(Key)); }
                catch { /* fall through to default */ }
            }
            return new CharacterAppearance();
        }
        public void Save() { PlayerPrefs.SetString(Key, JsonUtility.ToJson(this)); PlayerPrefs.Save(); }
        public CharacterAppearance Clone() => JsonUtility.FromJson<CharacterAppearance>(JsonUtility.ToJson(this));

        // Presets for NPCs
        public static CharacterAppearance Sunguard() => new CharacterAppearance
        {
            name = "Sunguard", headwear = Headwear.Helmet, cloth = new Color(0.85f, 0.75f, 0.45f), accent = AsciiMaterials.Palette.Gold,
            pants = new Color(0.5f, 0.45f, 0.35f), armor = true, scarf = false, clothGlyphs = GlyphSet.Classic, weapon = Weapon.Sword, skinTone = 1,
            outfit = Outfit.Ranger, hair = Hair.Buzzed, beard = true
        };
        public static CharacterAppearance Troll() => new CharacterAppearance
        {
            name = "Grove Troll", headwear = Headwear.Bare, cloth = new Color(0.35f, 0.5f, 0.3f), accent = new Color(0.55f, 0.7f, 0.3f),
            pants = new Color(0.3f, 0.25f, 0.2f), height = 1.9f, build = 1.6f, armor = false, scarf = false, clothGlyphs = GlyphSet.Foliage,
            weapon = Weapon.Club, skinTone = 5, outfit = Outfit.BareBody, hair = Hair.BunsOrNone, zombieGait = true
        };
    }
}
