using RailShooter.Combat;
using RailShooter.Core;
using UnityEngine;

namespace RailShooter.Level
{
    /// <summary>Anell de checkpoint: en travessar-lo es desa el punt de reaparició i es recupera escut.</summary>
    public class CheckpointGate : MonoBehaviour, IPlayerContact
    {
        [SerializeField] private int shieldRestore = 50;
        [SerializeField] private Transform ring;
        [SerializeField] private GameObject burstFx;

        public int Index { get; set; } = 1;

        private bool reached;
        private float spin = 30f;

        public void OnPlayerContact(Player.PlayerShip player)
        {
            if (reached)
                return;
            reached = true;

            player.Stats.RestoreShield(shieldRestore);
            AudioManager.Play(Sfx.Checkpoint);
            Fx.Spawn(burstFx, player.transform.position);
            GameEvents.RaiseCheckpointReached(Index);
            spin = 360f;
        }

        private void Update()
        {
            // L'anell cobreix tota l'àrea de joc: si la nau ja l'ha travessat (p. ex. un frame molt
            // llarg ha fet que el trigger no es detectés), també compta.
            Player.PlayerShip player = Player.PlayerShip.Instance;
            if (!reached && player != null && player.IsAlive && player.transform.position.z >= transform.position.z)
                OnPlayerContact(player);

            if (ring == null)
                return;
            ring.Rotate(0f, 0f, spin * Time.deltaTime, Space.Self);
            if (reached)
                ring.localScale = Vector3.Lerp(ring.localScale, Vector3.one * 1.3f, 3f * Time.deltaTime);
        }
    }
}
