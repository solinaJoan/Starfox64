using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class GeneradorText3D : MonoBehaviour
{
    public enum AlineacioText
    {
        Esquerra,
        Centre,
        Dreta
    }

    [System.Serializable]
    public struct LletraPrefab
    {
        public char caracter;
        public GameObject prefab;
    }

    [Header("Contingut")]
    [TextArea(3, 10)]
    public string text = "PRIMERA LINIA\nSEGONA LINIA";

    [Header("Espaiat i Alineació")]
    public float espaiEntreLletres = 0.1f;
    public float ampladaEspai = 0.6f;
    public float espaiEntreLinies = 1.5f;
    public AlineacioText alineacio = AlineacioText.Centre;
    public bool centrarVerticalment = true;

    [Header("Correcció de Lletres")]
    [Tooltip("Gira cada lletra individualment (ex: 0, 180, 0 si miren enrere o 0, 90, 0 si estan de costat)")]
    public Vector3 rotacioIndividual = Vector3.zero;
    public bool ignorarMajuscules = true;

    [Header("Alfabet")]
    public List<LletraPrefab> alfabet = new List<LletraPrefab>();

    [Header("Materials (opcional)")]
    [Tooltip("Si n'hi ha, s'assignen a les lletres per torns (1a lletra el 1r material, 2a el 2n...)")]
    public Material[] materials = new Material[0];

    // Caràcters sense model propi que es construeixen amb cubs ('.' i '!')
    private const string SignesConstruits = ".!";

    [ContextMenu("Generar Text")]
    public void GenerarText()
    {
        // 1. Esborra el text anterior
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject fill = transform.GetChild(i).gameObject;
            if (Application.isPlaying)
            {
                // Destroy és diferit: el despengem ara perquè no compti en mesurar el text nou
                fill.SetActive(false);
                fill.transform.SetParent(null, false);
                Destroy(fill);
            }
            else
            {
                DestroyImmediate(fill);
            }
        }

        if (string.IsNullOrEmpty(text)) return;

        // 2. Indexa l'alfabet
        Dictionary<char, GameObject> mapa = new Dictionary<char, GameObject>();
        foreach (var item in alfabet)
        {
            char clau = ignorarMajuscules ? char.ToUpper(item.caracter) : item.caracter;
            if (item.prefab != null && !mapa.ContainsKey(clau))
                mapa.Add(clau, item.prefab);
        }

        // 3. Processa el text línia per línia
        string textNormalitzat = TreureAccents(text.Replace("\r", ""));
        if (ignorarMajuscules) textNormalitzat = textNormalitzat.ToUpper();

        // Mides d'una lletra de referència, per dimensionar els signes fets amb cubs
        MesurarLletraReferencia(mapa, out Bounds referencia, out Material materialReferencia);
        int indexLletra = 0;

        string[] linies = textNormalitzat.Split('\n');
        List<Transform> totesLesLletres = new List<Transform>();
        float cursorY = 0f;

        for (int indexLinia = 0; indexLinia < linies.Length; indexLinia++)
        {
            string linia = linies[indexLinia];
            float cursorX = 0f;
            List<Transform> lletresLinia = new List<Transform>();

            foreach (char c in linia)
            {
                if (c == ' ')
                {
                    cursorX += ampladaEspai;
                    continue;
                }

                GameObject instancia = null;
                if (mapa.TryGetValue(c, out GameObject prefab))
                {
                    instancia = Instantiate(prefab, transform);
                    instancia.transform.localPosition = Vector3.zero;

                    // Combina la rotació original del prefab amb la correcció de l'Inspector
                    instancia.transform.localRotation = Quaternion.Euler(rotacioIndividual) * prefab.transform.localRotation;
                }
                else if (SignesConstruits.IndexOf(c) >= 0)
                {
                    // Les lletres són inclinades: deixem una mica d'aire perquè no s'hi solapin
                    cursorX += referencia.size.y * 0.12f;
                    instancia = ConstruirSigne(c, referencia, materialReferencia);
                }

                if (instancia != null)
                {
                    instancia.name = $"L{indexLinia + 1}_{c}";
                    AssignarMaterial(instancia, indexLletra++);

                    // Calcula els límits reals en l'eix X del pare un cop girada la lletra
                    ObtenirLimitsLocalsX(instancia, out float minX, out float maxX);
                    float amplada = maxX - minX;

                    instancia.transform.localPosition = new Vector3(cursorX - minX, cursorY, 0f);
                    cursorX += amplada + espaiEntreLletres;

                    lletresLinia.Add(instancia.transform);
                    totesLesLletres.Add(instancia.transform);
                }
            }

            // Alinea horitzontalment la línia actual
            if (lletresLinia.Count > 0 && alineacio != AlineacioText.Esquerra)
            {
                float ampladaLinia = cursorX - espaiEntreLletres;
                float offsetX = alineacio == AlineacioText.Centre ? ampladaLinia * 0.5f : ampladaLinia;

                foreach (Transform t in lletresLinia)
                {
                    t.localPosition -= new Vector3(offsetX, 0f, 0f);
                }
            }

            cursorY -= espaiEntreLinies;
        }

        // 4. Centra verticalment tot el bloc si està activat
        if (centrarVerticalment && linies.Length > 1 && totesLesLletres.Count > 0)
        {
            float alcadaTotal = (linies.Length - 1) * espaiEntreLinies;
            float offsetY = alcadaTotal * 0.5f;

            foreach (Transform t in totesLesLletres)
            {
                t.localPosition += new Vector3(0f, offsetY, 0f);
            }
        }
    }

    // "GRÀCIES" -> "GRACIES": l'alfabet només té lletres sense accent
    private static string TreureAccents(string entrada)
    {
        string descomposat = entrada.Normalize(NormalizationForm.FormD);
        StringBuilder sb = new StringBuilder(descomposat.Length);
        foreach (char c in descomposat)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    // Instancia una lletra temporal per saber l'alçada, la profunditat i el material del text
    private void MesurarLletraReferencia(Dictionary<char, GameObject> mapa, out Bounds limits, out Material material)
    {
        limits = new Bounds(new Vector3(0.5f, 0.5f, 0f), Vector3.one);
        material = null;

        GameObject prefab = null;
        if (!mapa.TryGetValue('E', out prefab))
        {
            foreach (GameObject p in mapa.Values) { prefab = p; break; }
        }
        if (prefab == null) return;

        GameObject temp = Instantiate(prefab, transform);
        temp.transform.localPosition = Vector3.zero;
        temp.transform.localRotation = Quaternion.Euler(rotacioIndividual) * prefab.transform.localRotation;
        if (ObtenirLimitsLocals(temp, out Bounds b)) limits = b;
        Renderer r = temp.GetComponentInChildren<Renderer>();
        if (r != null) material = r.sharedMaterial;
        DestroyImmediate(temp);
    }

    // Construeix '.' i '!' amb cubs de la mateixa alçada i gruix que les lletres
    private GameObject ConstruirSigne(char c, Bounds referencia, Material material)
    {
        GameObject signe = new GameObject();
        signe.transform.SetParent(transform, false);

        float alcada = referencia.size.y;
        float gruix = alcada * 0.17f;
        float baix = referencia.min.y;

        CrearCub(signe.transform, new Vector3(gruix * 0.5f, baix + gruix * 0.5f, referencia.center.z),
                 new Vector3(gruix, gruix, referencia.size.z), material);

        if (c == '!')
        {
            float inici = baix + gruix * 1.8f;
            CrearCub(signe.transform, new Vector3(gruix * 0.5f, (inici + baix + alcada) * 0.5f, referencia.center.z),
                     new Vector3(gruix, baix + alcada - inici, referencia.size.z), material);
        }
        return signe;
    }

    private static void CrearCub(Transform pare, Vector3 posicio, Vector3 mida, Material material)
    {
        GameObject cub = GameObject.CreatePrimitive(PrimitiveType.Cube);
        DestroyImmediate(cub.GetComponent<Collider>());
        cub.transform.SetParent(pare, false);
        cub.transform.localPosition = posicio;
        cub.transform.localScale = mida;
        if (material != null) cub.GetComponent<Renderer>().sharedMaterial = material;
    }

    private void AssignarMaterial(GameObject lletra, int index)
    {
        if (materials == null || materials.Length == 0) return;
        Material m = materials[index % materials.Length];
        if (m == null) return;

        foreach (Renderer r in lletra.GetComponentsInChildren<Renderer>())
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = m;
            r.sharedMaterials = mats;
        }
    }

    private void ObtenirLimitsLocalsX(GameObject obj, out float minX, out float maxX)
    {
        if (ObtenirLimitsLocals(obj, out Bounds b))
        {
            minX = b.min.x;
            maxX = b.max.x;
        }
        else
        {
            minX = 0f;
            maxX = 1f;
        }
    }

    // Caixa contenidora de l'objecte en l'espai local d'aquest transform
    private bool ObtenirLimitsLocals(GameObject obj, out Bounds limits)
    {
        limits = default;
        bool trobat = false;

        MeshFilter[] meshFilters = obj.GetComponentsInChildren<MeshFilter>();
        foreach (MeshFilter mf in meshFilters)
        {
            if (mf.sharedMesh == null) continue;

            Bounds b = mf.sharedMesh.bounds;
            Vector3 c = b.center;
            Vector3 e = b.extents;

            // Projecta els 8 vèrtexs de la caixa contenidora a l'espai local del pare
            for (int x = -1; x <= 1; x += 2)
            {
                for (int y = -1; y <= 1; y += 2)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        Vector3 cantonadaLocal = c + new Vector3(e.x * x, e.y * y, e.z * z);
                        Vector3 puntMon = mf.transform.TransformPoint(cantonadaLocal);
                        Vector3 puntPare = transform.InverseTransformPoint(puntMon);

                        if (!trobat)
                        {
                            limits = new Bounds(puntPare, Vector3.zero);
                            trobat = true;
                        }
                        else
                        {
                            limits.Encapsulate(puntPare);
                        }
                    }
                }
            }
        }
        return trobat;
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(GeneradorText3D))]
public class GeneradorText3DEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GeneradorText3D generador = (GeneradorText3D)target;
        GUILayout.Space(10);
        if (GUILayout.Button("Generar / Actualitzar Text 3D", GUILayout.Height(30)))
        {
            Undo.RegisterFullObjectHierarchyUndo(generador.gameObject, "Generar Text 3D");
            generador.GenerarText();
        }
    }
}
#endif