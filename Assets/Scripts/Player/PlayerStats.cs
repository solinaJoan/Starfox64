using System;
using UnityEngine;

// Estat del jugador: escut, vides i bombes.
// L'escut es reinicia a cada intent; les vides i les bombes són estàtiques
// perquè es conservin quan es recarrega l'escena després de perdre una vida.
// Quan l'escut arriba a 0 es llança Died; el GameManager decideix si es reapareix o és game over.
public class PlayerStats : MonoBehaviour
{
    public const int MaxShield = 150;

    // Valors inicials de la partida
    public static int startLives = 3;
    public static int startBombs = 3;

    [Header("Dany")]
    [Tooltip("Segons d'invulnerabilitat després de rebre un impacte")]
    public float invulnerableTime = 1f;

    public int Shield { get; private set; } = MaxShield;
    public static int Lives { get; private set; } = 3;
    public static int Bombs { get; private set; } = 3;
    public bool IsInvulnerable => Time.time < invulnerableUntil;
    public bool IsDead => dead;

    // Esdeveniments per a la interfície
    public event Action<int, int> ShieldChanged;   // (actual, màxim)
    public event Action<int> LivesChanged;
    public event Action<int> BombsChanged;
    public event Action<int> Damaged;              // quantitat de dany rebut
    public event Action Died;                      // l'escut ha arribat a 0 (el GameManager decideix què passa)

    private float invulnerableUntil;
    private bool dead;

    // Reinicia els estàtics quan s'entra al Play Mode (per si el domain reload està desactivat)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => ResetRun();

    // Crida-ho quan comenci una partida nova (des del menú)
    public static void ResetRun()
    {
        Lives = startLives;
        Bombs = startBombs;
    }

    void Awake()
    {
        Shield = MaxShield;

        // Crea la interfície automàticament si l'escena no en té cap
        GameHUD hud = FindAnyObjectByType<GameHUD>();
        if (hud == null)
            hud = new GameObject("GameHUD").AddComponent<GameHUD>();
        hud.Bind(this);
    }

    // Retorna true si el dany s'ha aplicat (no era invulnerable)
    public bool TakeDamage(int amount)
    {
        if (dead || amount <= 0 || IsInvulnerable)
            return false;

        invulnerableUntil = Time.time + invulnerableTime;
        Shield = Mathf.Max(0, Shield - amount);
        Damaged?.Invoke(amount);
        ShieldChanged?.Invoke(Shield, MaxShield);

        if (Shield == 0)
            Die();
        return true;
    }

    public void RestoreShield(int amount)
    {
        if (dead || amount <= 0)
            return;
        Shield = Mathf.Min(MaxShield, Shield + amount);
        ShieldChanged?.Invoke(Shield, MaxShield);
    }

    public void AddLife()
    {
        Lives++;
        LivesChanged?.Invoke(Lives);
    }

    public const int MaxBombs = 9;

    public void AddBomb()
    {
        Bombs = Mathf.Min(MaxBombs, Bombs + 1);
        BombsChanged?.Invoke(Bombs);
    }

    // Retorna true si quedava alguna bomba i s'ha gastat
    public bool UseBomb()
    {
        if (dead || Bombs <= 0)
            return false;
        Bombs--;
        BombsChanged?.Invoke(Bombs);
        return true;
    }

    private void Die()
    {
        dead = true;
        Lives--;
        LivesChanged?.Invoke(Lives);
        Died?.Invoke();
    }
}
