using System;
using System.Collections.Generic;
using RailShooter.Combat;
using RailShooter.Enemies;
using UnityEngine;

namespace RailShooter.Level
{
    /// <summary>
    /// Instancia els elements del <see cref="LevelLayout"/> a mesura que el raïl s'hi acosta
    /// i els elimina quan queden enrere, de manera que mai hi ha massa objectes alhora.
    /// </summary>
    public class LevelDirector : MonoBehaviour
    {
        [Serializable]
        private struct PrefabSet
        {
            public GameObject building;
            public GameObject turret;
            public GameObject fighter;
            public GameObject rammer;
            public GameObject rotatingBar;
            public GameObject slidingWall;
            public GameObject gate;
            public GameObject supplyRing;
            public GameObject laserUpgrade;
            public GameObject bombPickup;
            public GameObject checkpoint;
            public GameObject boss;
        }

        [SerializeField] private RailController rail;
        [SerializeField] private PrefabSet prefabs;
        [SerializeField] private int seed = 64;
        [SerializeField] private float spawnDistance = 420f;
        [Tooltip("Distància a la qual es deixa d'instanciar res abans del punt d'inici (per no aparèixer a sobre de res)")]
        [SerializeField] private float startClearance = 30f;

        private readonly List<SpawnEntry> pending = new();
        private int cursor;
        private Transform container;

        /// <summary>Posició Z de cada punt d'inici: 0 = inici, 1-2 = checkpoints, 3 = boss.</summary>
        public static float GetStartZ(int checkpoint) => checkpoint switch
        {
            1 => LevelLayout.Checkpoint1Z,
            2 => LevelLayout.Checkpoint2Z,
            3 => LevelLayout.BossZ - 480f,
            _ => 0f,
        };

        public void Begin(float startZ)
        {
            container = new GameObject("Level").transform;
            pending.Clear();
            cursor = 0;

            foreach (SpawnEntry e in LevelLayout.Build(seed))
            {
                bool decorative = e.Kind == SpawnKind.Building && Mathf.Abs(e.Position.x) > LevelLayout.PlayAreaHalfWidth + 4f;
                float minZ = decorative ? startZ - 60f : startZ + startClearance;
                // El checkpoint en el qual es reapareix ja s'ha superat
                if (e.Kind == SpawnKind.Checkpoint && e.Z <= startZ + 1f)
                    continue;
                if (e.Z > minZ)
                    pending.Add(e);
            }
            SpawnUpTo(startZ + spawnDistance);
        }

        private void Update()
        {
            if (container != null)
                SpawnUpTo(rail.Z + spawnDistance);
        }

        private void SpawnUpTo(float z)
        {
            while (cursor < pending.Count && pending[cursor].Z <= z)
                Spawn(pending[cursor++]);
        }

        private void Spawn(SpawnEntry e)
        {
            GameObject prefab = PrefabFor(e.Kind);
            if (prefab == null)
                return;

            GameObject go = Instantiate(prefab, e.Position, Quaternion.identity, container);

            switch (e.Kind)
            {
                case SpawnKind.Building:
                    go.transform.localScale = e.Size;
                    break;
                case SpawnKind.RotatingBar:
                    go.GetComponent<ObstacleMotion>().rotationSpeed = e.Param;
                    go.transform.Rotate(0f, 0f, e.Z % 180f);
                    break;
                case SpawnKind.SlidingWall:
                    go.GetComponentInChildren<ObstacleMotion>().phase = e.Param;
                    break;
                case SpawnKind.Gate:
                    go.transform.position = new Vector3(0f, 0f, e.Z);
                    go.GetComponent<Gate>().Configure(e.Position, e.Size);
                    break;
                case SpawnKind.Checkpoint:
                    go.GetComponent<CheckpointGate>().Index = Mathf.RoundToInt(e.Param);
                    break;
                case SpawnKind.Fighter:
                    go.GetComponent<EnemyFighter>().Configure(new Vector2(e.Position.x, e.Position.y), e.Param);
                    break;
            }

            if (e.Drop != DropKind.None && go.TryGetComponent(out Health health))
                health.SetDrop(DropPrefab(e.Drop), 1f);

            // Els que segueixen el raïl (caces, boss) gestionen ells mateixos quan desapareixen
            if (e.Kind != SpawnKind.Fighter && e.Kind != SpawnKind.Boss && !go.TryGetComponent(out DespawnBehindRail _))
                go.AddComponent<DespawnBehindRail>();
        }

        private GameObject DropPrefab(DropKind drop) => drop switch
        {
            DropKind.SupplyRing => prefabs.supplyRing,
            DropKind.LaserUpgrade => prefabs.laserUpgrade,
            DropKind.Bomb => prefabs.bombPickup,
            _ => null,
        };

        private GameObject PrefabFor(SpawnKind kind) => kind switch
        {
            SpawnKind.Building => prefabs.building,
            SpawnKind.Turret => prefabs.turret,
            SpawnKind.Fighter => prefabs.fighter,
            SpawnKind.Rammer => prefabs.rammer,
            SpawnKind.RotatingBar => prefabs.rotatingBar,
            SpawnKind.SlidingWall => prefabs.slidingWall,
            SpawnKind.Gate => prefabs.gate,
            SpawnKind.SupplyRing => prefabs.supplyRing,
            SpawnKind.LaserUpgrade => prefabs.laserUpgrade,
            SpawnKind.BombPickup => prefabs.bombPickup,
            SpawnKind.Checkpoint => prefabs.checkpoint,
            SpawnKind.Boss => prefabs.boss,
            _ => null,
        };
    }
}
