using System.Collections.Generic;

namespace Devour
{
    /// <summary>
    /// Sword move table, ported from the Godot prototype ("Starswallow", player_moves.gd).
    /// All times are CLIP seconds, measured from the Universal Animation Library 2 clips:
    /// hand-speed peaks give the hit windows, the root-motion versions give the lunges.
    /// Real time = clip time / speed.
    /// </summary>
    public class SwordMove
    {
        public string id, clip, rec, nextLight, nextHeavy, kind;
        public float start, strike, total, speed;
        public float[][] hits;     // [start, end, damage multiplier]
        public float chainFrom, chainUntil, dodgeAt, moveAt;
        public float[][] lunges;   // [start, end, metres]
        public float damage, stop; // stop = hit-stop seconds

        public static readonly Dictionary<string, SwordMove> All = new Dictionary<string, SwordMove>
        {
            ["light1"] = new SwordMove { id = "light1", clip = "Sword_Regular_A", strike = 0.43f, rec = "Sword_Regular_A_Rec", total = 1.40f, speed = 1.15f,
                hits = new[] { new[] { 0.17f, 0.33f, 1f } }, chainFrom = 0.30f, chainUntil = 0.95f, dodgeAt = 0.30f, moveAt = 0.75f,
                lunges = new[] { new[] { 0.05f, 0.33f, 0.85f } }, damage = 18f, kind = "light", stop = 0.055f, nextLight = "light2", nextHeavy = "heavy1" },
            ["light2"] = new SwordMove { id = "light2", clip = "Sword_Regular_B", strike = 0.53f, rec = "Sword_Regular_B_Rec", total = 1.56f, speed = 1.15f,
                hits = new[] { new[] { 0.19f, 0.35f, 1f } }, chainFrom = 0.34f, chainUntil = 1.0f, dodgeAt = 0.33f, moveAt = 0.85f,
                lunges = new[] { new[] { 0.05f, 0.3f, 0.4f } }, damage = 20f, kind = "light", stop = 0.06f, nextLight = "light3", nextHeavy = "heavy2" },
            ["light3"] = new SwordMove { id = "light3", clip = "Sword_Regular_C", strike = 2.0f, rec = "", total = 2.0f, speed = 1.2f,
                hits = new[] { new[] { 0.06f, 0.30f, 0.6f }, new[] { 0.58f, 0.76f, 1f } }, chainFrom = 1.0f, chainUntil = 1.6f, dodgeAt = 0.78f, moveAt = 1.15f,
                lunges = new[] { new[] { 0.05f, 0.4f, 0.85f }, new[] { 0.45f, 0.7f, 0.5f } }, damage = 32f, kind = "finisher", stop = 0.09f, nextLight = "light1", nextHeavy = "heavy3" },
            ["dash"] = new SwordMove { id = "dash", clip = "Sword_Dash", strike = 1.57f, rec = "", total = 1.57f, speed = 1.1f,
                hits = new[] { new[] { 0.22f, 0.44f, 1f } }, chainFrom = 0.62f, chainUntil = 1.2f, dodgeAt = 0.5f, moveAt = 0.85f,
                lunges = new[] { new[] { 0.0f, 0.4f, 3.2f } }, damage = 24f, kind = "dash", stop = 0.07f, nextLight = "light2", nextHeavy = "heavy2" },
            // the heavy chain: four slices of Sword_Heavy_Combo
            ["heavy1"] = new SwordMove { id = "heavy1", clip = "Sword_Heavy_Combo", start = 0f, strike = 0.85f, rec = "", total = 0.85f, speed = 1f,
                hits = new[] { new[] { 0.36f, 0.6f, 1f } }, chainFrom = 0.58f, chainUntil = 0.85f, dodgeAt = 0.6f, moveAt = 0.8f,
                lunges = new[] { new[] { 0.3f, 0.6f, 1.3f } }, damage = 30f, kind = "heavy", stop = 0.085f, nextLight = "light1", nextHeavy = "heavy2" },
            ["heavy2"] = new SwordMove { id = "heavy2", clip = "Sword_Heavy_Combo", start = 0.85f, strike = 0.65f, rec = "", total = 0.65f, speed = 1f,
                hits = new[] { new[] { 0.12f, 0.42f, 1f } }, chainFrom = 0.4f, chainUntil = 0.65f, dodgeAt = 0.42f, moveAt = 0.62f,
                lunges = new[] { new[] { 0.1f, 0.45f, 0.9f } }, damage = 32f, kind = "heavy", stop = 0.085f, nextLight = "light1", nextHeavy = "heavy3" },
            ["heavy3"] = new SwordMove { id = "heavy3", clip = "Sword_Heavy_Combo", start = 1.5f, strike = 0.7f, rec = "", total = 0.7f, speed = 1f,
                hits = new[] { new[] { 0.18f, 0.45f, 1f } }, chainFrom = 0.44f, chainUntil = 0.7f, dodgeAt = 0.45f, moveAt = 0.68f,
                lunges = new[] { new[] { 0.1f, 0.42f, 1.0f } }, damage = 34f, kind = "heavy", stop = 0.085f, nextLight = "light1", nextHeavy = "heavy4" },
            ["heavy4"] = new SwordMove { id = "heavy4", clip = "Sword_Heavy_Combo", start = 2.2f, strike = 2.13f, rec = "", total = 2.13f, speed = 1.05f,
                hits = new[] { new[] { 0.3f, 0.5f, 1f } }, chainFrom = 1.1f, chainUntil = 1.6f, dodgeAt = 0.6f, moveAt = 1.1f,
                lunges = new[] { new[] { 0.0f, 0.6f, 0.95f } }, damage = 46f, kind = "finisher", stop = 0.11f, nextLight = "light1", nextHeavy = "heavy1" },
        };

        public float Range => kind == "heavy" ? 2.8f : kind == "finisher" ? 3.0f : kind == "dash" ? 2.6f : 2.4f;
        public float Arc => kind == "heavy" ? 150f : kind == "finisher" ? 170f : kind == "dash" ? 90f : 120f;
        public float Knock => kind == "finisher" ? 1.6f : kind == "heavy" ? 1.1f : 0.5f;
    }
}
