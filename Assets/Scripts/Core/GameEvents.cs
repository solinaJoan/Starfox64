using System;

namespace RailShooter.Core
{
    /// <summary>
    /// Bus d'esdeveniments global del joc. Desacobla la lògica (jugador, nivell, boss)
    /// de la presentació (HUD, àudio, missatges).
    /// </summary>
    public static class GameEvents
    {
        public static event Action<int> CheckpointReached;
        public static event Action PlayerDied;
        public static event Action<Enemies.BossController> BossSpawned;
        public static event Action BossDefeated;
        public static event Action<string, float> MessageRequested;

        public static void RaiseCheckpointReached(int index) => CheckpointReached?.Invoke(index);
        public static void RaisePlayerDied() => PlayerDied?.Invoke();
        public static void RaiseBossSpawned(Enemies.BossController boss) => BossSpawned?.Invoke(boss);
        public static void RaiseBossDefeated() => BossDefeated?.Invoke();
        public static void ShowMessage(string text, float duration = 2.5f) => MessageRequested?.Invoke(text, duration);
    }
}
