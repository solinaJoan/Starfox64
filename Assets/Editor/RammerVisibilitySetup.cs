#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Eina d'editor: fa més visible el dron kamikaze (Rammer), que de nit es confonia amb el fons.
//  - Material nou amb la textura del Dispatcher recolorida: els detalls morats passen a ser ambre
//    i brillen (mapa d'emissió), com les franges taronges de perill dels obstacles.
//  - El model (Body) és un 30 % més gran i el collider creix igual, perquè els trets que toquen
//    el model també facin mal.
// Es pot tornar a executar: els valors són absoluts.
//
// Menú: Starfox > Fer més visible el dron kamikaze
public static class RammerVisibilitySetup
{
    private const string PrefabPath = "Assets/Prefabs/Enemies/Rammer.prefab";
    private const string BaseTexPath = "Assets/Art/Models/Enemies/Dispatcher_Amber.png";
    private const string EmissionTexPath = "Assets/Art/Models/Enemies/Dispatcher_Amber_Emission.png";
    private const string OldMatPath = "Assets/Art/Materials/Gameplay/Enemy_Dispatcher_Purple.mat";
    private const string NewMatPath = "Assets/Art/Materials/Gameplay/Enemy_Dispatcher_Amber.mat";

    private const float SizeFactor = 1.3f;
    private const float BaseColliderRadius = 1.1f;
    private const float EmissionIntensity = 2.2f;

    [MenuItem("Starfox/Fer més visible el dron kamikaze")]
    public static void Apply()
    {
        var oldMat = AssetDatabase.LoadAssetAtPath<Material>(OldMatPath);
        Material mat = AmberMaterial(oldMat);

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Transform body = root.transform.Find("Body");
            var sphere = root.GetComponent<SphereCollider>();
            if (body == null || sphere == null)
            {
                Debug.LogError("RammerVisibilitySetup: no trobo Body o el SphereCollider al prefab Rammer.");
                return;
            }

            int swapped = 0;
            foreach (Renderer r in body.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] == oldMat || mats[i] == mat)
                    {
                        mats[i] = mat;
                        swapped++;
                    }
                r.sharedMaterials = mats;
            }

            body.localScale = Vector3.one * SizeFactor;
            sphere.radius = BaseColliderRadius * SizeFactor;

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log($"RammerVisibilitySetup: {swapped} material(s) canviat(s), mida ×{SizeFactor}, radi del collider {sphere.radius:0.00}.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static Material AmberMaterial(Material template)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(NewMatPath);
        if (mat == null)
        {
            mat = template != null ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, NewMatPath);
        }
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(BaseTexPath));
        mat.SetColor("_BaseColor", Color.white);
        mat.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(EmissionTexPath));
        mat.SetColor("_EmissionColor", Color.white * EmissionIntensity);
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return mat;
    }
}
#endif
