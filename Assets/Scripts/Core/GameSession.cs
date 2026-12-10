using UnityEngine;

namespace RailShooter.Core
{
    /// <summary>
    /// Estat de la partida que ha de sobreviure a la recàrrega de l'escena de joc:
    /// checkpoint actiu i nivell del làser. Les vides i bombes les guarda <see cref="PlayerStats"/>.
    /// </summary>
    public static class GameSession
    {
        public const int MaxLaserLevel = 2;

        /// <summary>0 = inici, 1 i 2 = checkpoints, 3 = boss.</summary>
        public static int CheckpointIndex { get; set; }

        /// <summary>0 = làser simple, 1 = doble, 2 = doble potenciat. Es perd en morir.</summary>
        public static int LaserLevel { get; private set; }

        public static void StartNewRun()
        {
            PlayerStats.ResetRun();
            CheckpointIndex = 0;
            LaserLevel = 0;
        }

        public static bool UpgradeLaser()
        {
            if (LaserLevel >= MaxLaserLevel)
                return false;
            LaserLevel++;
            return true;
        }

        public static void ResetLaser() => LaserLevel = 0;

        // Per si el "domain reload" està desactivat en entrar al Play Mode
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => StartNewRun();
    }
}
