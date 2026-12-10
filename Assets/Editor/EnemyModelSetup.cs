#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Eina d'editor: substitueix les formes bàsiques dels enemics pels models 3D
// (Quaternius "Ultimate Spaceships" i Kenney "Space Kit", tots dos CC0).
//
// Menú: Starfox > Aplicar models d'enemics
//
// Per a cada prefab:
//  - amaga (no esborra) els MeshRenderer de les formes bàsiques; els colliders,
//    els canons (Muzzle) i els scripts no es toquen,
//  - afegeix el model com a fill "Model_<nom>", escalat i centrat on eren les formes.
// Es pot tornar a executar tantes vegades com calgui: substitueix el model anterior.
// Per ajustar mides o girs, canvieu els números de Apply() i torneu-lo a executar.
public static class EnemyModelSetup
{
    private const string ModelDir = "Assets/Art/Models/Enemies/";
    private const string MatDir = "Assets/Art/Materials/Gameplay/";
    private const string PrefabDir = "Assets/Prefabs/Enemies/";

    [MenuItem("Starfox/Aplicar models d'enemics")]
    public static void Apply()
    {
        Material insurgent = TexturedMaterial("Insurgent_Red");
        Material dispatcher = TexturedMaterial("Dispatcher_Purple");
        Material imperial = TexturedMaterial("Imperial_Red");
        Material spitfire = TexturedMaterial("Spitfire_Red");
        Material hull = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "EnemyHull.mat");
        Material dark = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "EnemyDark.mat");

        // Caça: el model mira cap a +Z, igual que el prefab (que gira el morro cap a la nau)
        EditPrefab("Fighter", root =>
            FitModel(root.transform, Hide(root.transform, "Cockpit", "Wings", "FinL", "FinR", "Body"),
                     "Insurgent", insurgent, maxSize: 4.5f, yaw: 0f));

        // Dron kamikaze: el prefab no gira, i es llança cap a -Z (cap a la nau) -> girem el model 180°.
        // Va dins de "Body", que és el que gira sobre si mateix quan carrega.
        EditPrefab("Rammer", root =>
        {
            Transform body = root.transform.Find("Body");
            FitModel(body, Hide(body, "Core", "Spike0", "Spike1", "Spike2", "Spike3", "Eye"),
                     "Dispatcher", dispatcher, maxSize: 3.5f, yaw: 180f);
        });

        // Torreta: la base queda fixa i el capçal ("turret") passa a ser fill de "Head",
        // que és el que EnemyTurret fa girar cap a la nau.
        EditPrefab("Turret", root =>
        {
            Transform head = root.transform.Find("Head");
            var old = new List<Renderer>();
            old.AddRange(Hide(root.transform, "Base"));
            old.AddRange(Hide(head, "Eye", "Barrel", "Dome"));
            GameObject model = FitModel(root.transform, old, "turret_double", dark, maxSize: 2.8f, yaw: 0f);

            // Esborra el capçal d'una execució anterior (ara és fill de Head)
            Transform oldHead = head.Find("turret");
            if (oldHead != null)
                Object.DestroyImmediate(oldHead.gameObject);

            Transform turretHead = FindDeep(model.transform, "turret");
            if (turretHead == null)
            {
                Debug.LogWarning("EnemyModelSetup: no s'ha trobat el capçal 'turret' al model de la torreta.");
                return;
            }
            // El model és una instància del FBX: cal desvincular-lo per poder moure'n una peça
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            turretHead.SetParent(head, true);
            SetMaterial(turretHead.gameObject, hull);
            // Centra el capçal sobre l'eix de gir de Head (només en horitzontal)
            Bounds b = WorldBounds(turretHead.gameObject);
            Vector3 offset = head.position - b.center;
            offset.y = 0f;
            turretHead.position += offset;
        });

        // Boss: el cos (Hull) i els dos braços. El nucli (Core) i el seu escut no es toquen,
        // perquè són el punt feble que el jugador ha de veure.
        EditPrefab("Boss", root =>
        {
            Transform t = root.transform;
            Transform hullT = t.Find("Hull");
            FitModel(hullT, Hide(hullT, "Spine", "Keel", "Main", "Top"), "Imperial", imperial, maxSize: 9f, yaw: 0f);
            foreach (string arm in new[] { "ArmLeft", "ArmRight" })
            {
                Transform a = t.Find(arm);
                FitModel(a, Hide(a, "Strut", "Eye", "Pod", "Cannon"), "Spitfire", spitfire, maxSize: 4.5f, yaw: 0f);
            }
        });

        AssetDatabase.SaveAssets();
        Debug.Log("EnemyModelSetup: models d'enemics aplicats (Fighter, Rammer, Turret, Boss).");
    }

    // ───────────────────────── Utilitats ─────────────────────────

    private static void EditPrefab(string name, System.Action<GameObject> edit)
    {
        string path = PrefabDir + name + ".prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // Desactiva els MeshRenderer dels fills indicats i els retorna (per saber on eren)
    private static List<Renderer> Hide(Transform parent, params string[] children)
    {
        var list = new List<Renderer>();
        foreach (string c in children)
        {
            Transform child = parent.Find(c);
            if (child == null)
            {
                Debug.LogWarning($"EnemyModelSetup: no existeix '{c}' dins de '{parent.name}'.");
                continue;
            }
            if (child.TryGetComponent(out Renderer r))
            {
                r.enabled = true; // per mesurar-ne bé els límits
                list.Add(r);
            }
        }
        return list;
    }

    // Instancia el model com a fill de 'parent', l'escala perquè la seva mida horitzontal més gran
    // sigui 'maxSize' (en unitats locals de 'parent') i el centra on eren les formes amagades.
    private static GameObject FitModel(Transform parent, List<Renderer> old, string model, Material mat,
                                       float maxSize, float yaw)
    {
        // Esborra el model d'una execució anterior
        Transform previous = parent.Find("Model_" + model);
        if (previous != null)
            Object.DestroyImmediate(previous.gameObject);

        bool hasOld = old.Count > 0;
        Bounds target = hasOld ? old[0].bounds : new Bounds(parent.position, Vector3.zero);
        foreach (Renderer r in old)
        {
            target.Encapsulate(r.bounds);
            r.enabled = false;
        }

        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + model + ".fbx");
        if (asset == null)
        {
            Debug.LogError($"EnemyModelSetup: no trobo {ModelDir}{model}.fbx");
            return null;
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        go.name = "Model_" + model;
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * go.transform.localRotation;
        SetMaterial(go, mat);

        // Escala: mida horitzontal més gran = maxSize (en unitats locals del pare)
        Bounds b = WorldBounds(go);
        float parentScale = parent.lossyScale.x;
        float size = Mathf.Max(b.size.x, b.size.z) / parentScale;
        if (size > 1e-4f)
            go.transform.localScale *= maxSize / size;

        // Posició: centre del model = centre de les formes que substitueix
        b = WorldBounds(go);
        go.transform.position += (hasOld ? target.center : parent.position) - b.center;
        return go;
    }

    private static void SetMaterial(GameObject go, Material mat)
    {
        if (mat == null)
            return;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++)
                mats[i] = mat;
            r.sharedMaterials = mats;
        }
    }

    private static Bounds WorldBounds(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.zero);
        foreach (Renderer r in rs)
            b.Encapsulate(r.bounds);
        return b;
    }

    private static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name)
            return t;
        foreach (Transform c in t)
        {
            Transform f = FindDeep(c, name);
            if (f != null)
                return f;
        }
        return null;
    }

    // Material URP/Lit amb la textura de Quaternius. L'emissió queda activada (a negre)
    // perquè el flaix de HitFlash (que escriu _EmissionColor) es vegi en rebre un impacte.
    private static Material TexturedMaterial(string texture)
    {
        string path = MatDir + "Enemy_" + texture + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null)
            return mat;

        mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelDir + texture + ".png");
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Smoothness", 0.35f);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", Color.black);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }
}
#endif
