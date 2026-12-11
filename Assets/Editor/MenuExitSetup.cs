#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Eina d'editor: afegeix l'opció "SORTIR" al menú principal.
//  - Duplica l'opció CRÈDITS (LettersOption1) i hi posa les lletres S-O-R-T-I-R amb els mateixos
//    models 3D (Art/Models/Text3D) i un material daurat propi.
//  - Reparteix les tres opcions perquè càpiguen a la pantalla (la càmera només veu de y=-3,46 a 3,46).
//  - Afegeix la tercera posició de la nau i l'escena buida (""), que MoveShipMenu ja interpreta com a "sortir".
// Es pot tornar a executar: substitueix l'opció SORTIR anterior.
//
// Menú: Starfox > Afegir opció SORTIR al menú
public static class MenuExitSetup
{
    private const string ScenePath = "Assets/Scenes/Menu.unity";
    private const string LetterDir = "Assets/Art/Models/Text3D/3D Text/";
    private const string MatPath = "Assets/Art/Materials/MenuAndCredits/MenuSortir.mat";

    // Centre vertical (en el món) de cada opció: JUGAR, CRÈDITS, SORTIR
    private static readonly float[] OptionCenters = { 2.25f, 0.05f, -2.15f };
    private const float OptionScale = 0.015f; // mida del text (abans 0,02: amb tres opcions es tocaven)
    private const float ShipYOffset = 0.1f;   // la nau queda una mica per sobre del centre del text
    private const float LetterGap = 4f;       // separació entre lletres (unitats locals del text)
    private static readonly Color Gold = new(1f, 0.78f, 0.2f);

    [MenuItem("Starfox/Afegir opció SORTIR al menú")]
    public static void Apply()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        var scene = EditorSceneManager.OpenScene(ScenePath);

        GameObject play = GameObject.Find("LettersOption2");     // JUGAR
        GameObject credits = GameObject.Find("LettersOption1");  // CRÈDITS
        var menu = Object.FindAnyObjectByType<MoveShipMenu>();
        if (play == null || credits == null || menu == null)
        {
            Debug.LogError("MenuExitSetup: no trobo LettersOption1, LettersOption2 o MoveShipMenu a l'escena Menu.");
            return;
        }

        // Esborra l'opció d'una execució anterior
        GameObject old = GameObject.Find("LettersOption3");
        if (old != null)
            Object.DestroyImmediate(old);

        // ── Opció SORTIR: còpia de CRÈDITS amb lletres noves ──
        GameObject exit = Object.Instantiate(credits, credits.transform.parent);
        exit.name = "LettersOption3";
        Transform template = exit.transform.GetChild(0);
        float letterY = template.localPosition.y;
        float letterZ = template.localPosition.z;
        for (int i = exit.transform.childCount - 1; i >= 1; i--)
            Object.DestroyImmediate(exit.transform.GetChild(i).gameObject);

        Material gold = GoldMaterial(template.GetComponentInChildren<MeshRenderer>().sharedMaterial);

        string word = "SORTIR";
        var letters = new Transform[word.Length];
        var meshes = new Mesh[word.Length];
        for (int i = 0; i < word.Length; i++)
        {
            Transform letter = i == 0 ? template : Object.Instantiate(template.gameObject, exit.transform).transform;
            letter.name = "L3_" + word[i];
            meshes[i] = LoadLetter(word[i]);
            letter.GetComponentInChildren<MeshFilter>().sharedMesh = meshes[i];
            letter.GetComponentInChildren<MeshRenderer>().sharedMaterial = gold;
            letters[i] = letter;
        }

        // Col·loca les lletres d'esquerra a dreta. Cada lletra està girada 180° en Y (perquè miri
        // la càmera), així que la seva vora esquerra vista des de la càmera és -max.x de la malla.
        float cursor = 0f;
        var xs = new float[word.Length];
        for (int i = 0; i < word.Length; i++)
        {
            Bounds b = meshes[i].bounds;
            float sx = letters[i].localScale.x;
            xs[i] = cursor + b.max.x * sx;
            cursor += b.size.x * sx + LetterGap;
        }
        float half = (cursor - LetterGap) * 0.5f;
        for (int i = 0; i < word.Length; i++)
            letters[i].localPosition = new Vector3(xs[i] - half, letterY, letterZ);

        // ── Reparteix les tres opcions ──
        GameObject[] options = { play, credits, exit };
        var positions = new Vector3[3];
        Vector3 shipBase = menu.positions.Length > 0 ? menu.positions[0] : Vector3.zero;
        for (int i = 0; i < 3; i++)
        {
            Transform t = options[i].transform;
            t.localScale = Vector3.one * OptionScale;
            float currentCenter = t.GetComponentsInChildren<Renderer>().Average(r => r.bounds.center.y);
            t.position += Vector3.up * (OptionCenters[i] - currentCenter);
            // Les lletres de SORTIR han d'estar alineades horitzontalment amb CRÈDITS
            if (i == 2)
                t.position = new Vector3(credits.transform.position.x, t.position.y, credits.transform.position.z);
            positions[i] = new Vector3(shipBase.x, OptionCenters[i] + ShipYOffset, shipBase.z);
        }

        Undo.RecordObject(menu, "Opció SORTIR");
        menu.positions = positions;
        menu.scenes = new[] { "Game", "Credits", "" };   // "" = sortir del joc
        EditorUtility.SetDirty(menu);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("MenuExitSetup: opció SORTIR afegida al menú (3 opcions: JUGAR, CRÈDITS, SORTIR).");
    }

    private static Mesh LoadLetter(char c)
    {
        return AssetDatabase.LoadAllAssetsAtPath(LetterDir + c + ".obj").OfType<Mesh>().First();
    }

    private static Material GoldMaterial(Material template)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null)
        {
            mat = new Material(template);
            AssetDatabase.CreateAsset(mat, MatPath);
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Gold);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Gold);
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Gold * 2f);
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
#endif
