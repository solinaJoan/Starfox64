#if UNITY_EDITOR
using System.IO;
using System.Linq;
using RailShooter.Level;
using UnityEditor;
using UnityEngine;

// Eina d'editor: aplica l'art del nivell.
//  - Edificis: afegeix BuildingVisual al prefab Building amb els models del Kenney City Kit (CC0)
//    i tres materials (les tres variacions de color del pack, enfosquides per a l'ambient nocturn).
//  - Obstacles i parets: textura de franges de perill (Obstacle) i de plaques metàl·liques amb
//    línies que brillen (GateWall), i AutoTiling perquè es repeteixin en lloc d'estirar-se.
//
// Menú: Starfox > Aplicar models d'edificis i obstacles
// Es pot tornar a executar: sobreescriu la configuració anterior.
public static class LevelArtSetup
{
    private const string CityDir = "Assets/Art/Models/City/";
    private const string TexDir = "Assets/Art/Textures/Level/";
    private const string MatDir = "Assets/Art/Materials/Gameplay/";
    private const string LevelPrefabs = "Assets/Prefabs/Level/";

    // Tint dels edificis: els models de Kenney són molt blancs i el nivell és de nit
    private static readonly Color BuildingTint = new(0.62f, 0.66f, 0.8f);

    [MenuItem("Starfox/Aplicar models d'edificis i obstacles")]
    public static void Apply()
    {
        SetupBuildings();
        SetupObstacles();
        AssetDatabase.SaveAssets();
        Debug.Log("LevelArtSetup: edificis i obstacles actualitzats.");
    }

    // ───────────────────────── Edificis ─────────────────────────

    private static void SetupBuildings()
    {
        GameObject[] near = LoadModels("building-");   // building-a..n i building-skyscraper-a..e
        GameObject[] far = LoadModels("low-detail-building-");
        Material[] mats =
        {
            CityMaterial("City_A", CityDir + "Textures/colormap.png"),
            CityMaterial("City_B", CityDir + "Textures/variation-a.png"),
            CityMaterial("City_C", CityDir + "Textures/variation-b.png"),
        };

        EditPrefab(LevelPrefabs + "Building.prefab", root =>
        {
            if (!root.TryGetComponent(out BuildingVisual visual))
                visual = root.AddComponent<BuildingVisual>();
            var so = new SerializedObject(visual);
            SetArray(so.FindProperty("models"), near);
            SetArray(so.FindProperty("farModels"), far);
            SetArray(so.FindProperty("materials"), mats);
            so.ApplyModifiedPropertiesWithoutUndo();
        });
        Debug.Log($"LevelArtSetup: {near.Length} models propers i {far.Length} de fons assignats a Building.");
    }

    private static GameObject[] LoadModels(string prefix)
    {
        return Directory.GetFiles(CityDir, prefix + "*.fbx")
            .Select(p => p.Replace('\\', '/'))
            .Where(p => prefix != "building-" || !Path.GetFileName(p).StartsWith("low-detail"))
            .OrderBy(p => p)
            .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
            .Where(g => g != null)
            .ToArray();
    }

    private static Material CityMaterial(string name, string texturePath)
    {
        string path = MatDir + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", BuildingTint);
        mat.SetFloat("_Smoothness", 0.2f);
        // Una mica d'emissió amb la mateixa textura: les finestres (blau clar) destaquen de nit
        mat.EnableKeyword("_EMISSION");
        mat.SetTexture("_EmissionMap", tex);
        mat.SetColor("_EmissionColor", new Color(0.12f, 0.15f, 0.22f));
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ───────────────────────── Obstacles i parets ─────────────────────────

    private static void SetupObstacles()
    {
        var obstacle = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "Obstacle.mat");
        var gateWall = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "GateWall.mat");

        // Franges de perill: es multipliquen pel taronja del material
        obstacle.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "PanelHazard.png"));
        EditorUtility.SetDirty(obstacle);

        // Plaques metàl·liques amb dues línies cian que brillen
        gateWall.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "PanelWall.png"));
        gateWall.EnableKeyword("_EMISSION");
        gateWall.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "PanelWall_Emission.png"));
        gateWall.SetColor("_EmissionColor", new Color(0.2f, 0.9f, 1f) * 2f);
        gateWall.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(gateWall);

        foreach (string prefab in new[] { "RotatingBar", "SlidingWall", "Gate" })
        {
            EditPrefab(LevelPrefabs + prefab + ".prefab", root =>
            {
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                {
                    Material m = r.sharedMaterial;
                    if (m != obstacle && m != gateWall)
                        continue;
                    if (!r.TryGetComponent(out AutoTiling tiling))
                        tiling = r.gameObject.AddComponent<AutoTiling>();
                    var so = new SerializedObject(tiling);
                    so.FindProperty("mode").enumValueIndex = m == obstacle
                        ? (int)AutoTiling.Mode.ShortSide
                        : (int)AutoTiling.Mode.WorldUnits;
                    so.FindProperty("tileSize").floatValue = 4f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            });
        }
    }

    // ───────────────────────── Utilitats ─────────────────────────

    private static void EditPrefab(string path, System.Action<GameObject> edit)
    {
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

    private static void SetArray(SerializedProperty prop, Object[] items)
    {
        prop.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }
}
#endif
