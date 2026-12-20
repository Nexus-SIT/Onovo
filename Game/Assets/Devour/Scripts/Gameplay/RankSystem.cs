using System;
using UnityEngine;

namespace Devour
{
    /// <summary>
    /// Essence from devouring raises rank: Unranked -> Master -> Grandmaster -> Mythical Master ->
    /// Advanced Mythical Master -> Demigod. Corruption rises with every devour and drains in rain.
    /// </summary>
    public class RankSystem : MonoBehaviour
    {
        public static readonly string[] Names = { "Unranked", "Master", "Grandmaster", "Mythical Master", "Adv. Mythical Master", "Demigod" };
        public static readonly float[] Thresholds = { 0f, 100f, 400f, 1200f, 3000f, 7000f };

        public float Essence { get; private set; }
        public int Rank { get; private set; }
        public float Corruption { get; private set; }  // 0..100
        public int Devoured { get; private set; }
        public event Action<int> RankUp;

        public string RankName => Names[Rank];
        public float DamageMultiplier => 1f + Rank * 0.35f + Corruption * 0.004f;
        public float MaxHealth => 100f * (1f + Rank * 0.5f);
        public float NextThreshold => Rank + 1 < Thresholds.Length ? Thresholds[Rank + 1] : Thresholds[Thresholds.Length - 1];
        public float RankProgress => Rank + 1 < Thresholds.Length ? Mathf.InverseLerp(Thresholds[Rank], NextThreshold, Essence) : 1f;

        public void AddEssence(float amount)
        {
            Essence += amount;
            Devoured++;
            while (Rank + 1 < Thresholds.Length && Essence >= Thresholds[Rank + 1])
            {
                Rank++;
                RankUp?.Invoke(Rank);
            }
        }

        public void AddCorruption(float amount) { Corruption = Mathf.Clamp(Corruption + amount, 0f, 100f); }

        void Update()
        {
            // Iune's tears slowly wash the Abyss out of him
            if (WeatherSystem.Instance != null && WeatherSystem.Instance.IsRaining)
                Corruption = Mathf.Max(0, Corruption - Time.deltaTime * 0.4f);
        }
    }
}
