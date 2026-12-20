using System.Collections.Generic;
using UnityEngine;

namespace Devour
{
    /// <summary>Keeps each zone populated. Tougher monsters appear as the player's rank rises.</summary>
    public class EnemySpawner : MonoBehaviour
    {
        class Zone { public Vector3 centre; public EnemyDef[] pool; public int max; public readonly List<EnemyAI> alive = new List<EnemyAI>(); public float nextSpawn; }
        readonly List<Zone> zones = new List<Zone>();
        EnemyAI troll;
        float nextTroll;

        public static EnemySpawner Create(WorldBuilder world)
        {
            var go = new GameObject("EnemySpawner");
            var s = go.AddComponent<EnemySpawner>();
            var z = world.EnemyZones;
            s.zones.Add(new Zone { centre = z[0], pool = new[] { EnemyDef.Gloomling, EnemyDef.Gloomling, EnemyDef.Thornboar }, max = 5 });
            s.zones.Add(new Zone { centre = z[1], pool = new[] { EnemyDef.Thornboar, EnemyDef.AshWraith, EnemyDef.Gloomling }, max = 4 });
            s.zones.Add(new Zone { centre = z[2], pool = new[] { EnemyDef.Gloomling, EnemyDef.AshWraith }, max = 4 });
            s.zones.Add(new Zone { centre = z[3], pool = new[] { EnemyDef.SunguardSoldier, EnemyDef.Thornboar, EnemyDef.AshWraith }, max = 4 });
            return s;
        }

        void Start()
        {
            foreach (var z in zones) for (int i = 0; i < z.max - 1; i++) SpawnIn(z);
            nextTroll = Time.time + 45f;
        }

        void SpawnIn(Zone z)
        {
            int rank = PlayerController.Instance != null ? PlayerController.Instance.Rank.Rank : 0;
            // weaker zones gain Sunguard patrols once the player is a Master
            var pool = z.pool;
            var def = pool[Random.Range(0, pool.Length)];
            if (rank >= 1 && Random.value < 0.2f) def = EnemyDef.SunguardSoldier;
            for (int tries = 0; tries < 10; tries++)
            {
                var r = Random.insideUnitCircle * 14f;
                float x = z.centre.x + r.x, zz = z.centre.z + r.y;
                if (TerrainBuilder.IsWater(x, zz) || TerrainBuilder.Normal(x, zz).y < 0.8f) continue;
                if (PlayerController.Instance != null && Vector3.Distance(PlayerController.Instance.transform.position, new Vector3(x, 0, zz)) < 12f) continue;
                var e = EnemyAI.Spawn(def, TerrainBuilder.Ground(x, zz));
                z.alive.Add(e);
                e.OnGone += gone => z.alive.Remove(gone);
                return;
            }
        }

        void Update()
        {
            foreach (var z in zones)
            {
                z.alive.RemoveAll(e => e == null);
                if (z.alive.Count < z.max && Time.time > z.nextSpawn)
                {
                    SpawnIn(z);
                    z.nextSpawn = Time.time + Random.Range(8f, 16f);
                }
            }
            // the Grove Troll guards the bamboo grove once the player has proven himself
            var pc = PlayerController.Instance;
            if (troll == null && Time.time > nextTroll && pc != null && pc.Rank.Devoured >= 4)
            {
                troll = EnemyAI.Spawn(EnemyDef.GroveTroll, TerrainBuilder.Ground(48f, 35f));
                Hud.Toast("The ground shakes near the bamboo grove... a GROVE TROLL wakes.", new Color(0.6f, 0.9f, 0.4f), 5f);
                troll.OnGone += _ => nextTroll = Time.time + 120f;
            }
        }
    }
}
