#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using RailShooter.Combat;
using RailShooter.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Eina d'editor: canvia el nucli del boss (esfera vermella + anells blaus) per un escut d'energia vermell.
//  - La nau central (Model_Imperial) passa a ser el nucli: es mou dins de "Core", que rep un BoxCollider
//    a la seva mida. Així, a la fase 2, es dispara a la nau i és tota la nau la que parpelleja.
//  - L'esfera i els anells antics s'amaguen i se'ls treu el collider (no s'esborren).
//  - Es crea "EnergyShield": una el·lipsoide translúcida amb un patró d'hexàgons que envolta la nau central
//    sense tapar els braços, amb el component BossShield.
// Es pot tornar a executar.
//
// Menú: Starfox > Aplicar escut d'energia al boss
public static class BossShieldSetup
{
    private const string PrefabPath = "Assets/Prefabs/Enemies/Boss.prefab";
    private const string TexturePath = "Assets/Art/Textures/Boss/BossShieldHex.png";
    private const string MaterialPath = "Assets/Art/Materials/Gameplay/BossEnergyShield.mat";
    private const string SparkPath = "Assets/Prefabs/Fx/HitSpark.prefab";

    // Marge de l'escut respecte de la nau: més alt que ample, perquè els braços limiten l'amplada
    private static readonly Vector3 Padding = new(1.35f, 2f, 1.3f);
    private const float ArmMargin = 0.2f;   // espai mínim entre l'escut i els braços

    [MenuItem("Starfox/Aplicar escut d'energia al boss")]
    public static void Apply()
    {
        Material mat = ShieldMaterial();
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Transform core = Find(root.transform, "Core");
            Transform model = Find(root.transform, "Model_Imperial");
            var boss = root.GetComponent<BossController>();
            if (core == null || model == null || boss == null)
            {
                Debug.LogError("BossShieldSetup: no trobo Core, Model_Imperial o BossController al prefab del boss.");
                return;
            }

            // Braços (mateixa llista que fa servir BossController)
            var so = new SerializedObject(boss);
            SerializedProperty armsProp = so.FindProperty("arms");
            var arms = new List<Health>();
            for (int i = 0; i < armsProp.arraySize; i++)
                if (armsProp.GetArrayElementAtIndex(i).objectReferenceValue is Health h)
                    arms.Add(h);

            // 1) La nau central passa a ser el nucli
            model.SetParent(core, true);

            // 2) Amaga l'esfera i els anells antics (i treu-los el collider)
            foreach (string oldName in new[] { "Orb", "Shield" })
            {
                Transform old = Find(core, oldName);
                if (old == null) continue;
                foreach (Renderer r in old.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                foreach (Collider c in old.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            }

            // 3) Collider del nucli a la mida de la nau
            Bounds coreLocal = LocalBounds(model, core);
            BoxCollider box = core.GetComponent<BoxCollider>();
            if (box == null) box = core.gameObject.AddComponent<BoxCollider>();
            box.center = coreLocal.center;
            box.size = coreLocal.size;

            // La nau no ha de desaparèixer quan el nucli mor: ja explota tot el boss a la seqüència final
            var coreHealth = new SerializedObject(core.GetComponent<Health>());
            coreHealth.FindProperty("destroyOnDeath").boolValue = false;
            coreHealth.ApplyModifiedPropertiesWithoutUndo();

            // 4) Escut d'energia
            Transform oldShield = root.transform.Find("EnergyShield");
            if (oldShield != null) Object.DestroyImmediate(oldShield.gameObject);

            Bounds shipRoot = LocalBounds(model, root.transform);
            Vector3 radii = Vector3.Scale(shipRoot.extents, Padding);
            float armInner = float.MaxValue;
            foreach (Health arm in arms)
            {
                Bounds ab = LocalBounds(arm.transform, root.transform);
                float inner = ab.center.x > shipRoot.center.x ? ab.min.x - shipRoot.center.x : shipRoot.center.x - ab.max.x;
                armInner = Mathf.Min(armInner, inner);
            }
            if (armInner < float.MaxValue)
                radii.x = Mathf.Min(radii.x, armInner - ArmMargin);
            radii.x = Mathf.Max(radii.x, shipRoot.extents.x + 0.1f);

            var shield = new GameObject("EnergyShield");
            shield.transform.SetParent(root.transform, false);
            shield.transform.localPosition = shipRoot.center;
            shield.transform.localRotation = Quaternion.identity;
            shield.transform.localScale = radii * 2f; // l'esfera d'Unity fa 1 de diàmetre

            Mesh sphere = Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx");
            shield.AddComponent<MeshFilter>().sharedMesh = sphere;
            var mr = shield.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            // Càpsula al llarg de la nau. Amb l'escala de l'objecte, el radi local 0,45 dona
            // 0,45 × l'eix més ample (x o y) i l'alçada local 1 dona tota la llargada (z).
            var cap = shield.AddComponent<CapsuleCollider>();
            cap.direction = 2;
            cap.height = 1f;
            cap.radius = 0.45f;

            var bs = shield.AddComponent<BossShield>();
            var bso = new SerializedObject(bs);
            SerializedProperty bsArms = bso.FindProperty("arms");
            bsArms.arraySize = arms.Count;
            for (int i = 0; i < arms.Count; i++)
                bsArms.GetArrayElementAtIndex(i).objectReferenceValue = arms[i];
            bso.FindProperty("collapseFx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(SparkPath);
            bso.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log($"BossShieldSetup: escut creat. Radis {radii}, nau {shipRoot.size}, " +
                      $"distància als braços {armInner:0.00}. Collider del nucli {box.size}.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // Només per provar en Play: destrueix els braços del boss que hi hagi a l'escena (fa saltar la caiguda de l'escut)
    [MenuItem("Starfox/Proves: destruir els braços del boss")]
    public static void KillBossArms()
    {
        var boss = Object.FindAnyObjectByType<BossController>();
        if (boss == null) { Debug.LogWarning("No hi ha cap boss a l'escena (cal estar en Play i haver arribat al boss)."); return; }
        var so = new SerializedObject(boss);
        SerializedProperty arms = so.FindProperty("arms");
        for (int i = 0; i < arms.arraySize; i++)
            if (arms.GetArrayElementAtIndex(i).objectReferenceValue is Health h && h != null)
                h.Kill();
    }

    [MenuItem("Starfox/Proves: destruir els braços del boss", true)]
    private static bool KillBossArmsValidate() => Application.isPlaying;

    // Material translúcid additiu (URP Unlit) amb el patró d'hexàgons, visible per les dues cares
    private static Material ShieldMaterial()
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(mat, MaterialPath);
        }
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", new Color(1f, 0.16f, 0.1f, 0.8f));
        mat.SetFloat("_Surface", 1f);       // transparent
        mat.SetFloat("_Blend", 2f);         // additiu
        mat.SetFloat("_Cull", 0f);          // dues cares
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.One);
        mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        mat.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return mat;
    }

    // Caixa que conté totes les malles de "target", expressada en l'espai local de "space"
    private static Bounds LocalBounds(Transform target, Transform space)
    {
        bool any = false;
        var b = new Bounds();
        foreach (MeshFilter mf in target.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            var r = mf.GetComponent<Renderer>();
            if (r == null || !r.enabled) continue;
            Bounds mb = mf.sharedMesh.bounds;
            Matrix4x4 m = space.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = mb.center + Vector3.Scale(mb.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = m.MultiplyPoint3x4(corner);
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                else b.Encapsulate(p);
            }
        }
        return b;
    }

    private static Transform Find(Transform parent, string name) =>
        parent.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
}
#endif
