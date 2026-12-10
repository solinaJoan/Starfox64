using System.Collections.Generic;
using UnityEngine;

namespace RailShooter.Level
{
    /// <summary>
    /// Substitueix el cub del prefab Building per un model d'edifici (Kenney City Kit, CC0).
    /// LevelDirector escala l'arrel del prefab a la mida de l'edifici (ample, alt, fons); aquí
    /// s'escull el model amb la proporció alt/ample més semblant i s'encaixa exactament dins
    /// d'aquella caixa. Així el BoxCollider de l'arrel continua coincidint amb el que es veu.
    /// L'elecció depèn de la posició, de manera que el nivell és sempre idèntic.
    /// </summary>
    public class BuildingVisual : MonoBehaviour
    {
        [Tooltip("Models per als edificis propers (dins o a prop del passadís)")]
        [SerializeField] private GameObject[] models;
        [Tooltip("Models senzills per als edificis llunyans del fons")]
        [SerializeField] private GameObject[] farModels;
        [Tooltip("Materials alternatius (mateixa textura amb colors diferents)")]
        [SerializeField] private Material[] materials;
        [Tooltip("A partir d'aquesta |X| un edifici es considera de fons")]
        [SerializeField] private float farX = 16f;
        [Tooltip("Marge de proporció acceptat per triar entre diversos models semblants")]
        [SerializeField, Range(0f, 1f)] private float aspectTolerance = 0.3f;

        // Límits de cada model (calculats un sol cop per model)
        private static readonly Dictionary<GameObject, Bounds> BoundsCache = new();

        private void Start()
        {
            Vector3 size = transform.localScale; // la mida que hi ha posat LevelDirector
            bool far = Mathf.Abs(transform.position.x) > farX;
            GameObject[] pool = far && farModels.Length > 0 ? farModels : models;
            if (pool == null || pool.Length == 0)
                return;

            int hash = Hash(transform.position);
            GameObject prefab = Pick(pool, size.y / Mathf.Max(size.x, size.z), hash);
            Bounds b = GetBounds(prefab);

            // El cub original deixa de veure's, però el collider es manté
            if (TryGetComponent(out MeshRenderer cube))
                cube.enabled = false;

            // L'arrel és un cub unitari escalat a 'size': el model ha d'ocupar [-0.5, 0.5]^3 en local.
            // S'escala un contenidor alineat amb l'arrel, i el model hi va a dins amb la seva rotació
            // original (els FBX sovint porten un gir a l'arrel que no s'ha de perdre).
            var holder = new GameObject("Visual").transform;
            holder.SetParent(transform, false);
            holder.localScale = new Vector3(1f / b.size.x, 1f / b.size.y, 1f / b.size.z);
            holder.localPosition = new Vector3(-b.center.x / b.size.x, -b.center.y / b.size.y, -b.center.z / b.size.z);
            GameObject model = Instantiate(prefab, holder, false);

            if (materials != null && materials.Length > 0)
            {
                Material mat = materials[(hash >> 8) % materials.Length];
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
                {
                    var mats = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++)
                        mats[i] = mat;
                    r.sharedMaterials = mats;
                }
            }
        }

        // Model amb la proporció més semblant; si n'hi ha uns quants dins del marge, se n'escull un
        private GameObject Pick(GameObject[] pool, float aspect, int hash)
        {
            float best = float.MaxValue;
            foreach (GameObject m in pool)
                best = Mathf.Min(best, AspectError(m, aspect));

            var candidates = new List<GameObject>();
            foreach (GameObject m in pool)
                if (AspectError(m, aspect) <= best + aspectTolerance)
                    candidates.Add(m);
            return candidates[hash % candidates.Count];
        }

        // Diferència de proporció en escala logarítmica (doblar o reduir a la meitat pesa igual)
        private static float AspectError(GameObject model, float aspect)
        {
            Bounds b = GetBounds(model);
            float a = b.size.y / Mathf.Max(b.size.x, b.size.z);
            return Mathf.Abs(Mathf.Log(a / aspect));
        }

        // Límits del model tal com queda instanciat (amb la rotació i escala de la seva arrel),
        // calculats a partir de les malles de l'asset, sense instanciar-lo
        private static Bounds GetBounds(GameObject prefab)
        {
            if (BoundsCache.TryGetValue(prefab, out Bounds cached))
                return cached;

            bool first = true;
            Bounds result = new(Vector3.zero, Vector3.one);
            Matrix4x4 rootToHolder = Matrix4x4.TRS(prefab.transform.localPosition, prefab.transform.localRotation,
                                                   prefab.transform.localScale) * prefab.transform.worldToLocalMatrix;
            foreach (MeshFilter mf in prefab.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null)
                    continue;
                Matrix4x4 m = rootToHolder * mf.transform.localToWorldMatrix;
                Bounds mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = mb.center + Vector3.Scale(mb.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = m.MultiplyPoint3x4(corner);
                    if (first) { result = new Bounds(p, Vector3.zero); first = false; }
                    else result.Encapsulate(p);
                }
            }
            BoundsCache[prefab] = result;
            return result;
        }

        private static int Hash(Vector3 p)
        {
            unchecked
            {
                int h = Mathf.RoundToInt(p.x * 10f) * 73856093 ^ Mathf.RoundToInt(p.z * 10f) * 19349663;
                return h & 0x7fffffff;
            }
        }
    }
}
