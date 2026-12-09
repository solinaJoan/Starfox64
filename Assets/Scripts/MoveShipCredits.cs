using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class MoveShipCredits : MonoBehaviour
{
    [Header("Òrbita")]
    public Vector2 circleCenter = Vector2.zero; // centre del cercle (X, Z)
    public float circleHeight = 0f;             // altura (Y) del pla de l'òrbita
    public float circleRadius = 5f;             // radi del cercle
    public float angularSpeed = 30f;            // graus per segon (negatiu = sentit contrari)
    public float startAngle = 0f;               // angle inicial en graus

    [Header("Acceleració i durada")]
    public float duration = 30f;               // durada total dels crèdits (s)
    public float finalSpeedMultiplier = 80f;   // velocitat final = angularSpeed * això
    public string menuScene = "Menu";          // escena a la qual es torna

    [Header("Apuntar amb el ratolí")]
    public float maxAimAngle = 35f;     // gir màxim respecte la direcció cap al centre
    public float rotationSpeed = 8f;    // com de ràpid gira cap al ratolí

    private Rigidbody rb;
    private float currentAngle;
    private float elapsed;
    private bool leaving;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        currentAngle = startAngle;

        // Col·loca la nau directament a la posició inicial de l'òrbita
        Vector3 startPos = GetOrbitPosition(currentAngle);
        rb.position = startPos;
        rb.rotation = Quaternion.LookRotation(GetCenterDirection(startPos), Vector3.up);
    }

    void FixedUpdate()
    {
        // 0) Temps: al cap de 'duration' segons tornem al menú
        elapsed += Time.fixedDeltaTime;
        if (elapsed >= duration)
        {
            if (!leaving)
            {
                leaving = true;
                SceneManager.LoadScene(menuScene);
            }
            return;
        }

        // 1) Moviment: la velocitat creix exponencialment (x1 a l'inici, x finalSpeedMultiplier al final)
        float speedMultiplier = Mathf.Pow(finalSpeedMultiplier, elapsed / duration);
        currentAngle += angularSpeed * speedMultiplier * Time.fixedDeltaTime;
        Vector3 pos = GetOrbitPosition(currentAngle);
        rb.MovePosition(pos);

        // 2) Orientació
        Quaternion targetRot = GetAimRotation(GetCenterDirection(pos));
        Quaternion rot = Quaternion.Slerp(rb.rotation, targetRot, rotationSpeed * Time.fixedDeltaTime);
        rb.MoveRotation(rot);
    }

    // Posició sobre el cercle per a un angle donat (en graus)
    private Vector3 GetOrbitPosition(float angleDeg)
    {
        float a = angleDeg * Mathf.Deg2Rad;
        return new Vector3(
            circleCenter.x + Mathf.Cos(a) * circleRadius,
            circleHeight,
            circleCenter.y + Mathf.Sin(a) * circleRadius
        );
    }

    // Direcció horitzontal des de la nau cap al centre del cercle
    private Vector3 GetCenterDirection(Vector3 pos)
    {
        Vector3 dir = new Vector3(circleCenter.x - pos.x, 0f, circleCenter.y - pos.z);
        return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;
    }

    // Rotació desitjada: mira cap al centre i es desvia segons la posició del ratolí a la pantalla
    private Quaternion GetAimRotation(Vector3 baseForward)
    {
        Quaternion baseRot = Quaternion.LookRotation(baseForward, Vector3.up);
        if (Mouse.current == null) return baseRot;

        Vector2 mp = Mouse.current.position.ReadValue();
        float nx = Mathf.Clamp((mp.x / Screen.width - 0.5f) * 2f, -1f, 1f);
        float ny = Mathf.Clamp((mp.y / Screen.height - 0.5f) * 2f, -1f, 1f);

        return baseRot * Quaternion.Euler(-ny * maxAimAngle, nx * maxAimAngle, 0f);
    }

    // Dibuixa l'òrbita a l'editor per ajustar-la fàcilment
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 prev = GetOrbitPosition(0f);
        for (int i = 1; i <= 64; i++)
        {
            Vector3 next = GetOrbitPosition(i * 360f / 64f);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
}