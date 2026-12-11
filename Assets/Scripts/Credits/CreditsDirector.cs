using System;
using System.Collections;
using System.Collections.Generic;
using RailShooter.Core;
using RailShooter.Level;
using RailShooter.Player;
using RailShooter.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RailShooter.Credits
{
    /// <summary>
    /// Crèdits jugables: la nau continua pel raïl (es pot moure i disparar) i els textos 3D van
    /// apareixent al davant. En arribar al text final es perd el control: el raïl frena, la càmera
    /// s'encara al text, la nau fa un turbo fins a perdre's a la distància i es torna al menú.
    /// </summary>
    public class CreditsDirector : MonoBehaviour
    {
        public enum Posicio
        {
            Centre,
            Dreta,
            Esquerra,
        }

        [Serializable]
        public struct Credit
        {
            [TextArea(1, 3)] public string text;
            public Posicio posicio;
            [Tooltip("Z del món on apareix (la nau surt de Z = 0)")]
            public float distancia;
            [Tooltip("Escala del text (les lletres originals són enormes)")]
            public float escala;
            [Tooltip("Posa el personatge ballant sota el text")]
            public bool ballari;
        }

        [Header("Textos (l'últim és el final: la càmera s'hi centra)")]
        [SerializeField] private Credit[] credits =
        {
            new() { text = "FET PER", posicio = Posicio.Centre, distancia = 220f, escala = 0.04f },
            new() { text = "JOAN SOLINA", posicio = Posicio.Dreta, distancia = 480f, escala = 0.03f, ballari = true },
            new() { text = "I...", posicio = Posicio.Centre, distancia = 740f, escala = 0.04f },
            new() { text = "PABLO ORFILA", posicio = Posicio.Esquerra, distancia = 1000f, escala = 0.03f, ballari = true },
            new() { text = "GRÀCIES\nPER JUGAR!", posicio = Posicio.Centre, distancia = 1300f, escala = 0.045f },
        };

        [Header("Prefabs")]
        [SerializeField] private GeneradorText3D textPrefab;
        [Tooltip("Materials que s'alternen lletra a lletra")]
        [SerializeField] private Material[] letterMaterials = Array.Empty<Material>();
        [SerializeField] private GameObject dancerPrefab;
        [SerializeField] private RuntimeAnimatorController danceController;
        [Tooltip("Material de l'estela del turbo (ha d'acceptar color de vèrtex, p. ex. FxAdditive)")]
        [SerializeField] private Material trailMaterial;

        [Header("Objectius (es poden disparar)")]
        [SerializeField] private GameObject letterExplosionFx;
        [SerializeField] private GameObject dancerExplosionFx;
        [SerializeField] private int letterHealth = 2;
        [SerializeField] private int dancerHealth = 4;
        [Tooltip("Si és fals, el text final no es pot destruir")]
        [SerializeField] private bool finalTextDestructible;

        [Header("Disposició")]
        [Tooltip("Els textos apareixen quan el raïl és a aquesta distància (la boira els amaga fins aleshores)")]
        [SerializeField] private float spawnAhead = 450f;
        [Tooltip("Altura de la base dels textos centrals: per sobre de la nau perquè no la tapin")]
        [SerializeField] private float overheadHeight = 13f;
        [Tooltip("Distància del centre del camí a la vora interior dels textos laterals")]
        [SerializeField] private float sideInnerX = 9f;
        [SerializeField] private float dancerHeight = 6f;
        [SerializeField] private float dancerGap = 1.5f;
        [Tooltip("Altura del centre del text final")]
        [SerializeField] private float finalTextCenterY = 11f;

        [Header("Final: càmera")]
        [Tooltip("Es perd el control quan el raïl és a aquesta distància del text final")]
        [SerializeField] private float outroTriggerDistance = 80f;
        [Tooltip("Posició final de la càmera respecte el peu del text final (x, altura, distància)")]
        [SerializeField] private Vector3 finalCameraOffset = new(0f, 6f, -45f);
        [SerializeField] private float cameraSmoothTime = 0.9f;
        [SerializeField] private float cameraTurnSpeed = 2.5f;

        [Header("Final: recorregut de la nau")]
        [Tooltip("Punt per on passa la nau, per sota de les lletres (respecte el peu del text final)")]
        [SerializeField] private Vector3 underTextPoint = new(2f, 2f, 2f);
        [Tooltip("Quant continua recte després de passar per sota abans de girar cap amunt i a la dreta")]
        [SerializeField] private float straightAfterText = 150f;
        [Tooltip("Distància de la càmera on desapareix la nau")]
        [SerializeField] private float exitDistance = 600f;
        [Tooltip("On desapareix: 1 = just a la vora dreta de la pantalla, a mitja alçada")]
        [SerializeField] private float exitScreenX = 0.97f;

        [Header("Final: turbo")]
        [Tooltip("Segons des que es perd el control fins que s'encén el turbo")]
        [SerializeField] private float turboDelay = 1f;
        [SerializeField] private float turboAcceleration = 120f;
        [SerializeField] private float turboMaxSpeed = 500f;
        [SerializeField] private Color trailColor = new(0.55f, 0.85f, 1f, 1f);
        [Tooltip("Segons que dura cada punt de l'estela: com més velocitat, més llarga")]
        [SerializeField] private float trailTime = 0.5f;
        [SerializeField] private float trailWidthStart = 0.3f;
        [SerializeField] private float trailWidthEnd = 2.5f;
        [Tooltip("Segons d'espera, un cop ha desaparegut l'estela, abans del fos a negre")]
        [SerializeField] private float waitBeforeFade = 0.8f;
        [SerializeField] private float fadeDuration = 1.5f;

        private RailController rail;
        private PlayerShip ship;
        private RailCamera railCamera;
        private readonly List<int> pending = new();
        private Transform finalText;
        private bool outroStarted;
        private bool leaving;

        private float FinalZ => credits.Length > 0 ? credits[^1].distancia : 0f;

        private void Start()
        {
            rail = RailController.Instance;
            ship = PlayerShip.Instance;
            railCamera = FindAnyObjectByType<RailCamera>();
            rail.PlaceAt(0f);

            for (int i = 0; i < credits.Length; i++)
                pending.Add(i);
            SpawnUpcoming();
        }

        private void Update()
        {
            if (leaving)
                return;

            // Esc salta els crèdits
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Leave(0.8f);
                return;
            }

            SpawnUpcoming();

            if (!outroStarted && rail.Z >= FinalZ - outroTriggerDistance)
            {
                outroStarted = true;
                StartCoroutine(Outro());
            }
        }

        private void SpawnUpcoming()
        {
            for (int k = pending.Count - 1; k >= 0; k--)
            {
                int i = pending[k];
                if (credits[i].distancia > rail.Z + spawnAhead)
                    continue;
                pending.RemoveAt(k);
                Transform t = SpawnCredit(credits[i], i == credits.Length - 1);
                if (i == credits.Length - 1)
                    finalText = t;
            }
        }

        // ───────────────────────── Textos ─────────────────────────

        private Transform SpawnCredit(Credit c, bool isFinal)
        {
            GeneradorText3D gen = Instantiate(textPrefab, new Vector3(0f, 0f, c.distancia), Quaternion.identity);
            gen.name = "Credit_" + c.text.Replace("\n", " ");
            gen.transform.localScale = Vector3.one * c.escala;
            gen.text = c.text;
            gen.materials = letterMaterials;
            gen.GenerarText();

            Bounds b = GetBounds(gen.gameObject);
            float bottom = c.ballari ? dancerHeight + dancerGap : overheadHeight;
            Vector3 shift = c.posicio switch
            {
                Posicio.Dreta => new Vector3(sideInnerX - b.min.x, bottom - b.min.y, 0f),
                Posicio.Esquerra => new Vector3(-sideInnerX - b.max.x, bottom - b.min.y, 0f),
                _ when isFinal => new Vector3(-b.center.x, finalTextCenterY - b.center.y, 0f),
                _ => new Vector3(-b.center.x, bottom - b.min.y, 0f),
            };
            gen.transform.position += shift;

            if (!isFinal || finalTextDestructible)
            {
                // Cada lletra és un objectiu independent
                foreach (Transform letter in gen.transform)
                {
                    foreach (MeshFilter mf in letter.GetComponentsInChildren<MeshFilter>())
                        if (!mf.TryGetComponent(out Collider _))
                            mf.gameObject.AddComponent<BoxCollider>();
                    CreditTarget.Setup(letter.gameObject, letterHealth, letterExplosionFx, 1f);
                }
            }

            if (c.ballari)
                SpawnDancer(new Vector3(b.center.x + shift.x, 0f, c.distancia));

            if (!isFinal)
                gen.gameObject.AddComponent<DespawnBehindRail>();
            return gen.transform;
        }

        private void SpawnDancer(Vector3 position)
        {
            if (dancerPrefab == null)
                return;

            // Mira cap a la càmera (enrere, -Z)
            GameObject dancer = Instantiate(dancerPrefab, position, Quaternion.Euler(0f, 180f, 0f));
            dancer.name = "Ballari";

            Animator anim = dancer.GetComponentInChildren<Animator>();
            if (anim != null)
            {
                if (danceController != null)
                    anim.runtimeAnimatorController = danceController;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            // L'escala del model importat és arbitrària: l'ajustem a l'altura desitjada
            Bounds b = GetBounds(dancer);
            if (b.size.y > 0.001f)
            {
                dancer.transform.localScale *= dancerHeight / b.size.y;
                b = GetBounds(dancer);
                dancer.transform.position += new Vector3(position.x - b.center.x, -b.min.y, 0f);
                b = GetBounds(dancer);
            }

            // Caixa de col·lisió a partir dels límits visibles (l'arrel està girada 180° i escalada)
            BoxCollider box = dancer.AddComponent<BoxCollider>();
            Vector3 s = dancer.transform.lossyScale;
            box.center = dancer.transform.InverseTransformPoint(b.center);
            box.size = new Vector3(b.size.x / Mathf.Abs(s.x), b.size.y / Mathf.Abs(s.y), b.size.z / Mathf.Abs(s.z));
            CreditTarget.Setup(dancer, dancerHealth, dancerExplosionFx, 1f);

            dancer.AddComponent<DespawnBehindRail>();
        }

        private static Bounds GetBounds(GameObject go)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);
            return b;
        }

        // ───────────────────────── Final ─────────────────────────

        private IEnumerator Outro()
        {
            // Es perd el control de la nau i desapareix el HUD
            ship.enabled = false;
            if (ship.TryGetComponent(out PlayerWeapons weapons))
                weapons.enabled = false;
            if (railCamera != null)
                railCamera.enabled = false;
            HudOverlay hud = FindAnyObjectByType<HudOverlay>();
            if (hud != null)
                hud.gameObject.SetActive(false);
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            Transform model = ship.Model;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
                r.enabled = true;
            foreach (TrailRenderer t in ship.GetComponentsInChildren<TrailRenderer>())
                t.emitting = false;

            if (finalText == null)
                finalText = SpawnCredit(credits[^1], true);
            Vector3 lookTarget = GetBounds(finalText.gameObject).center;
            Vector3 textFoot = new(0f, 0f, FinalZ);

            // La càmera i la nau es despengen del raïl, que s'atura: a partir d'ara cadascú va pel seu compte
            float startSpeed = rail.Speed;
            rail.Speed = 0f;
            Camera cam = railCamera != null ? railCamera.GetComponent<Camera>() : Camera.main;
            Transform camT = cam.transform;
            camT.SetParent(null, true);
            Transform shipT = ship.transform;
            shipT.SetParent(null, true);

            Vector3 camTarget = textFoot + finalCameraOffset;
            List<Vector3> path = BuildShipPath(shipT.position, textFoot, camTarget, lookTarget, cam);
            float[] lengths = CumulativeLengths(path);
            float total = lengths[^1];

            Vector3 camVel = Vector3.forward * startSpeed;
            float shipSpeed = startSpeed;
            float travelled = 0f;
            float bank = 0f;
            Vector3 lastDir = Vector3.forward;
            TrailRenderer trail = null;
            float maxTrailTime = trailTime;

            for (float t = 0f; travelled < total; t += Time.deltaTime)
            {
                float dt = Time.deltaTime;

                // Turbo: s'encén quan la càmera comença a quedar centrada al text
                if (t >= turboDelay)
                {
                    if (trail == null)
                    {
                        trail = CreateTurboTrail(model);
                        AudioManager.Play(Sfx.BarrelRoll);
                    }
                    shipSpeed = Mathf.MoveTowards(shipSpeed, turboMaxSpeed, turboAcceleration * dt);
                    // L'estela s'eixampla amb la velocitat (la llargada ja creix sola: velocitat x temps)
                    float k = Mathf.InverseLerp(startSpeed, turboMaxSpeed, shipSpeed);
                    trail.widthMultiplier = Mathf.Lerp(trailWidthStart, trailWidthEnd, k);
                }

                travelled = Mathf.Min(travelled + shipSpeed * dt, total);
                Vector3 pos = SamplePath(path, lengths, travelled, out Vector3 dir);
                shipT.position = pos;

                // Orientació segons el recorregut, inclinant-se en els girs
                if (dt > 0f)
                {
                    float yawRate = Vector3.SignedAngle(Vector3.ProjectOnPlane(lastDir, Vector3.up),
                        Vector3.ProjectOnPlane(dir, Vector3.up), Vector3.up) / dt;
                    bank = Mathf.Lerp(bank, Mathf.Clamp(-yawRate * 1.5f, -45f, 45f), 1f - Mathf.Exp(-5f * dt));
                }
                lastDir = dir;
                shipT.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 0f, bank);
                model.localRotation = Quaternion.Slerp(model.localRotation, Quaternion.identity, 1f - Mathf.Exp(-6f * dt));

                // La càmera frena fins a quedar davant del text i s'hi encara (mai passa la nau)
                Vector3 camPos = Vector3.SmoothDamp(camT.position, camTarget, ref camVel, cameraSmoothTime);
                if (pos.z < FinalZ)
                    camPos.z = Mathf.Min(camPos.z, pos.z - 4f);
                camT.position = camPos;
                camT.rotation = Quaternion.Slerp(camT.rotation, Quaternion.LookRotation(lookTarget - camPos),
                    1f - Mathf.Exp(-cameraTurnSpeed * dt));
                rail.PlaceAt(camPos.z + 8.5f); // el terra i els objectes segueixen la càmera
                yield return null;
            }

            // La nau s'ha perdut a la distància: queda l'estela, que s'esvaeix sola
            model.gameObject.SetActive(false);
            if (trail != null)
            {
                trail.emitting = false;
                maxTrailTime = trail.time;
            }
            yield return new WaitForSeconds(maxTrailTime + waitBeforeFade);
            if (!leaving)
                Leave(fadeDuration);
        }

        // Recorregut: des d'on és la nau fins a passar per sota del text (corba suau),
        // continua recte i després gira cap amunt i a la dreta fins a la vora dreta de la pantalla
        private List<Vector3> BuildShipPath(Vector3 start, Vector3 textFoot, Vector3 camPos, Vector3 lookTarget, Camera cam)
        {
            Vector3 under = textFoot + underTextPoint;

            Vector3 f = (lookTarget - camPos).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, f).normalized;
            float tanH = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * cam.aspect;
            Vector3 exitDir = (f + right * tanH * exitScreenX).normalized;
            Vector3 exit = camPos + exitDir * exitDistance;
            Vector3 control = under + Vector3.forward * straightAfterText;

            var points = new List<Vector3>();
            const int n = 120;
            float len = Vector3.Distance(start, under);
            Vector3 m0 = Vector3.forward * len;
            Vector3 m1 = Vector3.forward * len;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                float t2 = t * t, t3 = t2 * t;
                points.Add((2 * t3 - 3 * t2 + 1) * start + (t3 - 2 * t2 + t) * m0
                           + (-2 * t3 + 3 * t2) * under + (t3 - t2) * m1);
            }
            for (int i = 1; i <= n * 2; i++)
            {
                float t = i / (float)(n * 2);
                float u = 1f - t;
                points.Add(u * u * under + 2f * u * t * control + t * t * exit);
            }
            return points;
        }

        private static float[] CumulativeLengths(List<Vector3> path)
        {
            var lengths = new float[path.Count];
            for (int i = 1; i < path.Count; i++)
                lengths[i] = lengths[i - 1] + Vector3.Distance(path[i - 1], path[i]);
            return lengths;
        }

        private static Vector3 SamplePath(List<Vector3> path, float[] lengths, float distance, out Vector3 dir)
        {
            int i = 1;
            while (i < path.Count - 1 && lengths[i] < distance)
                i++;
            Vector3 a = path[i - 1], b = path[i];
            float seg = lengths[i] - lengths[i - 1];
            dir = seg > 0.0001f ? (b - a) / seg : Vector3.forward;
            return Vector3.Lerp(a, b, seg > 0.0001f ? (distance - lengths[i - 1]) / seg : 1f);
        }

        private TrailRenderer CreateTurboTrail(Transform model)
        {
            var go = new GameObject("TurboTrail");
            go.transform.SetParent(model, false);
            go.transform.localPosition = new Vector3(0f, 0f, -0.6f);

            TrailRenderer trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = trailMaterial;
            trail.time = trailTime;
            trail.minVertexDistance = 0.2f;
            trail.widthMultiplier = trailWidthStart;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(trailColor, 0.15f), new GradientColorKey(trailColor, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = gradient;
            return trail;
        }

        private void Leave(float duration)
        {
            leaving = true;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            StartCoroutine(FadeMusic(duration));
            SceneFader.FadeToScene(SceneNames.Menu, duration);
        }

        private static IEnumerator FadeMusic(float duration)
        {
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                AudioManager.Instance?.FadeMusic(1f - t / duration);
                yield return null;
            }
            AudioManager.Instance?.FadeMusic(0f);
        }
    }
}
