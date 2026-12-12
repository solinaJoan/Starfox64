#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Eina d'editor: dona a cada enemic un color propi perquè es distingeixin d'un cop d'ull.
//   Caça (Fighter, model Insurgent)          -> detalls verds, un 20 % més gran
//   (El dron kamikaze és ambre: RammerVisibilitySetup. El boss sencer, nucli i braços, és vermell:
//    es va provar amb els braços blaus però es va preferir que tot el boss fos del mateix color; vegeu BossSizeSetup.)
// Els detalls que abans eren vermells canvien de color i brillen una mica (mapa d'emissió suau).
// Es pot tornar a executar: els valors són absoluts.
//
// Menú: Starfox > Aplicar colors als enemics
public static class EnemyColorSetup
{
    private const string Models = "Assets/Art/Models/Enemies/";
    private const string Mats = "Assets/Art/Materials/Gameplay/";

    private struct Recolor
    {
        public string prefab, oldMat, newMat, tex;
        public float emission, rootScale; // rootScale <= 0: no es toca la mida
    }

    private static readonly Recolor[] Jobs =
    {
        new() { prefab = "Assets/Prefabs/Enemies/Fighter.prefab", oldMat = "Enemy_Insurgent_Red",
                newMat = "Enemy_Insurgent_Green", tex = "Insurgent_Green", emission = 1.4f, rootScale = 1.2f },
    };

    [MenuItem("Starfox/Aplicar colors als enemics")]
    public static void Apply()
    {
        foreach (Recolor job in Jobs)
        {
            var oldMat = AssetDatabase.LoadAssetAtPath<Material>(Mats + job.oldMat + ".mat");
            Material mat = MakeMaterial(oldMat, job);

            GameObject root = PrefabUtility.LoadPrefabContents(job.prefab);
            try
            {
                int swapped = 0;
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                        if (mats[i] == oldMat || mats[i] == mat)
                        {
                            mats[i] = mat;
                            changed = true;
                            swapped++;
                        }
                    if (changed)
                        r.sharedMaterials = mats;
                }

                if (job.rootScale > 0f)
                    root.transform.localScale = Vector3.one * job.rootScale;

                PrefabUtility.SaveAsPrefabAsset(root, job.prefab);
                Debug.Log($"EnemyColorSetup: {job.prefab} -> {job.newMat} ({swapped} material(s))" +
                          (job.rootScale > 0f ? $", mida ×{job.rootScale}" : ""));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }

    private static Material MakeMaterial(Material template, Recolor job)
    {
        string path = Mats + job.newMat + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = template != null ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Models + job.tex + ".png"));
        mat.SetColor("_BaseColor", Color.white);
        mat.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Models + job.tex + "_Emission.png"));
        mat.SetColor("_EmissionColor", Color.white * job.emission);
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return mat;
    }
}
#endif
