using System.Collections.Generic;
using UnityEngine;

namespace RailShooter.Level
{
    public enum SpawnKind
    {
        Building,
        Turret,
        Fighter,
        Rammer,
        RotatingBar,
        SlidingWall,
        Gate,
        SupplyRing,
        LaserUpgrade,
        BombPickup,
        Checkpoint,
        Boss,
    }

    public enum DropKind
    {
        None,
        SupplyRing,
        LaserUpgrade,
        Bomb,
    }

    /// <summary>Un element del nivell: què és, on va, i paràmetres opcionals.</summary>
    public struct SpawnEntry
    {
        public SpawnKind Kind;
        public Vector3 Position;
        public Vector3 Size;      // mida (edificis) o mida del forat (portes)
        public float Param;       // velocitat de rotació, fase, índex de checkpoint...
        public DropKind Drop;

        public float Z => Position.z;
    }

    /// <summary>
    /// Disseny del nivell. Es genera a partir d'una llavor fixa, de manera que és sempre idèntic
    /// (com al joc original), però sense haver de col·locar centenars d'objectes a mà.
    /// Tres trams separats per dos checkpoints, i el boss al final (~5 minuts a 30 m/s).
    /// </summary>
    public static class LevelLayout
    {
        public const float Checkpoint1Z = 3000f;
        public const float Checkpoint2Z = 6000f;
        public const float BossZ = 8700f;
        public const float CityEndZ = 8500f;
        public const float PlayAreaHalfWidth = 9f;

        private const float FirstEncounterZ = 300f;
        private const float EncounterSpacing = 125f;
        private const float CheckpointClearance = 70f;

        private delegate void Pattern(float z);

        private static System.Random rng;
        private static List<SpawnEntry> entries;
        private static int dropCycle;

        public static List<SpawnEntry> Build(int seed)
        {
            rng = new System.Random(seed);
            entries = new List<SpawnEntry>(1024);
            dropCycle = 0;

            BuildSkyline();

            // Tram 1: ciutat (torretes, caces i edificis)
            Section(FirstEncounterZ, Checkpoint1Z, FighterWave, LowBlockWithTurret, Towers, GroundTurrets, FighterWave, Towers);
            // Tram 2: obstacles (barres que giren, murs mòbils, portes i drons kamikaze)
            Section(Checkpoint1Z, Checkpoint2Z, RotatingBar, RammerSwarm, SlidingWalls, WallGate, FighterWave, LowBlockWithTurret);
            // Tram 3: de tot una mica, més dens
            Section(Checkpoint2Z, CityEndZ - 200f, FighterWave, RammerSwarm, Towers, RotatingBar, WallGate, GroundTurrets, SlidingWalls);

            // Anells d'escut solts (a més dels que deixen els enemics)
            foreach (float z in new[] { 1500f, Checkpoint1Z + 150f, 4500f, Checkpoint2Z + 150f, 7600f, CityEndZ - 80f })
                Add(SpawnKind.SupplyRing, new Vector3(F(-5f, 5f), F(3f, 8f), z));
            Add(SpawnKind.BombPickup, new Vector3(0f, 5f, 2200f));
            Add(SpawnKind.BombPickup, new Vector3(0f, 5f, 6900f));

            Add(SpawnKind.Checkpoint, new Vector3(0f, 0f, Checkpoint1Z), param: 1);
            Add(SpawnKind.Checkpoint, new Vector3(0f, 0f, Checkpoint2Z), param: 2);
            Add(SpawnKind.Boss, new Vector3(0f, 6f, BossZ));

            entries.Sort((a, b) => a.Z.CompareTo(b.Z));
            return entries;
        }

        private static void Section(float from, float to, params Pattern[] cycle)
        {
            int i = 0;
            for (float z = from + EncounterSpacing; z < to - CheckpointClearance; z += EncounterSpacing + F(-15f, 15f))
            {
                if (Mathf.Abs(z - Checkpoint1Z) < CheckpointClearance || Mathf.Abs(z - Checkpoint2Z) < CheckpointClearance)
                    continue;
                if (z < FirstEncounterZ)
                    continue;
                cycle[i++ % cycle.Length](z);
            }
        }

        // ───────────────────────── Patrons ─────────────────────────

        // Edificis decoratius a banda i banda, fora de l'abast de la nau
        private static void BuildSkyline()
        {
            foreach (float side in new[] { -1f, 1f })
            {
                for (float z = -100f; z < CityEndZ + 300f; z += F(18f, 34f))
                {
                    float w = F(6f, 14f), d = F(8f, 18f), h = F(8f, 55f);
                    float x = side * (PlayAreaHalfWidth + 6f + w * 0.5f + F(0f, 30f));
                    AddBuilding(x, z, w, h, d);
                }
            }
        }

        private static void FighterWave(float z)
        {
            DropKind drop = NextDrop();
            float y = F(4f, 8f);
            Add(SpawnKind.Fighter, new Vector3(0f, y + 2f, z), drop: drop, param: 0f);
            Add(SpawnKind.Fighter, new Vector3(-6f, y, z + 12f), param: 0.33f);
            Add(SpawnKind.Fighter, new Vector3(6f, y, z + 12f), param: 0.66f);
        }

        private static void LowBlockWithTurret(float z)
        {
            float x = F(-5f, 5f), h = F(2.5f, 4f), w = F(6f, 9f);
            AddBuilding(x, z, w, h, 12f);
            Add(SpawnKind.Turret, new Vector3(x, h, z), drop: rng.NextDouble() < 0.5 ? DropKind.SupplyRing : DropKind.None);
        }

        // Torres dins del passadís: més altes que l'àrea de joc, s'han d'esquivar pels costats
        private static void Towers(float z)
        {
            int gap = rng.Next(3);
            float[] xs = { -6f, 0f, 6f };
            for (int i = 0; i < xs.Length; i++)
                if (i != gap)
                    AddBuilding(xs[i] + F(-1f, 1f), z + i * 10f, F(3f, 4.5f), F(16f, 24f), F(3f, 5f));
        }

        private static void GroundTurrets(float z)
        {
            Add(SpawnKind.Turret, new Vector3(-F(5f, 8f), 0f, z));
            Add(SpawnKind.Turret, new Vector3(F(5f, 8f), 0f, z + 30f));
        }

        private static void RammerSwarm(float z)
        {
            int n = 3 + rng.Next(2);
            for (int i = 0; i < n; i++)
                Add(SpawnKind.Rammer, new Vector3(F(-7f, 7f), F(2.5f, 10f), z + i * 22f),
                    drop: i == n - 1 && rng.NextDouble() < 0.5 ? DropKind.Bomb : DropKind.None);
        }

        private static void RotatingBar(float z)
        {
            float speed = F(45f, 75f) * (rng.NextDouble() < 0.5 ? -1f : 1f);
            Add(SpawnKind.RotatingBar, new Vector3(0f, 6f, z), param: speed);
        }

        private static void SlidingWalls(float z)
        {
            Add(SpawnKind.SlidingWall, new Vector3(0f, 0f, z), param: 0f);
            Add(SpawnKind.SlidingWall, new Vector3(0f, 0f, z + 45f), param: 0.5f);
        }

        private static void WallGate(float z)
        {
            var hole = new Vector3(F(-5f, 5f), F(3.5f, 8f), z);
            Add(SpawnKind.Gate, hole, size: new Vector3(6f, 5f, 0f));
        }

        // ───────────────────────── Utilitats ─────────────────────────

        // Els caps d'esquadró deixen, per torns, millora de làser, bomba i anell d'escut
        private static DropKind NextDrop()
        {
            DropKind[] order = { DropKind.LaserUpgrade, DropKind.SupplyRing, DropKind.Bomb };
            return order[dropCycle++ % order.Length];
        }

        private static void AddBuilding(float x, float z, float w, float h, float d) =>
            Add(SpawnKind.Building, new Vector3(x, h * 0.5f, z), size: new Vector3(w, h, d));

        private static void Add(SpawnKind kind, Vector3 pos, Vector3 size = default, float param = 0f,
                                DropKind drop = DropKind.None)
        {
            entries.Add(new SpawnEntry { Kind = kind, Position = pos, Size = size, Param = param, Drop = drop });
        }

        private static float F(float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
