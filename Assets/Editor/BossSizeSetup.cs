#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

// Eina d'editor: fa la nau central del boss més gran perquè no quedi tant d'espai buit amb els braços.
//  - La nau central (Model_Imperial) passa a mesurar ShipSize unitats en la seva dimensió més llarga
//    (abans 9). Els braços s'aparten just el que creix la meitat de l'amplada de la nau, perquè no hi entrin.
//  - Els braços tornen a ser vermells, com el nucli.
//  - Després torna a ajustar l'escut i el collider del nucli a la mida nova (BossShieldSetup).
// Es pot tornar a executar: els valors són absoluts.
//
// Menú: Starfox > Ajustar mida del boss
public static class BossSizeSetup
{
    private const string PrefabPath = "Assets/Prefabs/Enemies/Boss.prefab";
    private const string RedArmMat = "Assets/Art/Materials/Gameplay/Enemy_Spitfire_Red.mat";
    private const string BlueArmMat = "Assets/Art/Materials/Gameplay/Enemy_Spitfire_Blue.mat";

    private const float BaseShipSize = 9f;     // mida original de la nau central (EnemyModelSetup)
    private const float ShipScale = 1.3f;      // un 30 % més gran
    private const float BaseArmX = 5.2f;       // posició original dels braços
    private const float BaseShipHalfWidth = 1.875f; // meitat de l'amplada original de la nau

    [MenuItem("Starfox/Ajustar mida del boss")]
    public static void Apply()
    {
        var red = AssetDatabase.LoadAssetAtPath<Material>(RedArmMat);
        var blue = AssetDatabase.LoadAssetAtPath<Material>(BlueArmMat);

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Transform model = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Model_Imperial");
            Transform armL = root.transform.Find("ArmLeft");
            Transform armR = root.transform.Find("ArmRight");
            if (model == null || armL == null || armR == null)
            {
                Debug.LogError("BossSizeSetup: no trobo Model_Imperial, ArmLeft o ArmRight al prefab del boss.");
                return;
            }

            // 1) Nau central: escala absoluta segons la seva mida actual
            Bounds b = Measure(model, root.transform);
            float longest = Mathf.Max(b.size.x, b.size.y, b.size.z);
            float target = BaseShipSize * ShipScale;
            if (longest > 0.001f)
                model.localScale *= target / longest;

            // 2) Braços: s'aparten el que creix la meitat de l'amplada de la nau
            float armX = BaseArmX + BaseShipHalfWidth * (ShipScale - 1f);
            armL.localPosition = new Vector3(-armX, armL.localPosition.y, armL.localPosition.z);
            armR.localPosition = new Vector3(armX, armR.localPosition.y, armR.localPosition.z);

            // 3) Braços vermells
            int swapped = 0;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] == blue && red != null)
                    {
                        mats[i] = red;
                        changed = true;
                        swapped++;
                    }
                if (changed)
                    r.sharedMaterials = mats;
            }

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log($"BossSizeSetup: nau central {target:0.0} u (abans {longest:0.0}), braços a x = ±{armX:0.00}, {swapped} material(s) blau→vermell.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        // 4) Escut i collider del nucli a la mida nova
        BossShieldSetup.Apply();
    }

    private static Bounds Measure(Transform target, Transform space)
    {
        bool any = false;
        var b = new Bounds();
        foreach (MeshFilter mf in target.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            Bounds mb = mf.sharedMesh.bounds;
            Matrix4x4 m = space.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                else b.Encapsulate(p);
            }
        }
        return b;
    }
}
#endif
