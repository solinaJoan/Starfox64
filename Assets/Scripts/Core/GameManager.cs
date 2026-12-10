using System.Collections;
using RailShooter.Level;
using RailShooter.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RailShooter.Core
{
    /// <summary>
    /// Flux de la partida a l'escena de joc: punt d'inici (checkpoint), mort i reaparició,
    /// game over, victòria i les dreceres de depuració 0-3.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [SerializeField] private RailController rail;
        [SerializeField] private LevelDirector level;
        [SerializeField] private float respawnDelay = 2.5f;
        [SerializeField] private float gameOverDelay = 3.5f;
        [SerializeField] private float victoryDelay = 6f;

        private bool sequenceRunning;

        private void OnEnable()
        {
            GameEvents.PlayerDied += OnPlayerDied;
            GameEvents.CheckpointReached += OnCheckpointReached;
            GameEvents.BossDefeated += OnBossDefeated;
        }

        private void OnDisable()
        {
            GameEvents.PlayerDied -= OnPlayerDied;
            GameEvents.CheckpointReached -= OnCheckpointReached;
            GameEvents.BossDefeated -= OnBossDefeated;
        }

        private void Start()
        {
            int checkpoint = GameSession.CheckpointIndex;
            float startZ = LevelDirector.GetStartZ(checkpoint);
            rail.PlaceAt(startZ);
            level.Begin(startZ);

            GameEvents.ShowMessage(checkpoint switch
            {
                0 => "MISSIÓ\n<size=60%>Arriba al final del sector i destrueix el nucli enemic</size>",
                3 => "SECTOR FINAL",
                _ => $"CHECKPOINT {checkpoint}",
            }, 3f);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || Time.timeScale == 0f)
                return;

            // Dreceres: 0 = inici, 1-2 = checkpoints, 3 = boss
            for (int i = 0; i <= 3; i++)
            {
                if (kb[Key.Digit0 + i].wasPressedThisFrame || kb[Key.Numpad0 + i].wasPressedThisFrame)
                {
                    JumpTo(i);
                    return;
                }
            }
        }

        private void JumpTo(int checkpoint)
        {
            if (sequenceRunning)
                return;
            sequenceRunning = true;
            GameSession.CheckpointIndex = checkpoint;
            SceneFader.FadeToScene(SceneNames.Game, 0.3f);
        }

        private void OnCheckpointReached(int index)
        {
            if (index > GameSession.CheckpointIndex)
                GameSession.CheckpointIndex = index;
            GameEvents.ShowMessage($"CHECKPOINT {index}", 2f);
        }

        private void OnPlayerDied()
        {
            if (!sequenceRunning)
                StartCoroutine(DeathRoutine());
        }

        private IEnumerator DeathRoutine()
        {
            sequenceRunning = true;
            GameSession.ResetLaser(); // les millores del làser es perden en morir
            yield return new WaitForSeconds(respawnDelay);

            if (PlayerStats.Lives < 0)
            {
                AudioManager.Instance?.FadeMusic(0.3f);
                AudioManager.Play(Sfx.GameOver);
                GameEvents.ShowMessage("<color=#FF5544>GAME OVER</color>", gameOverDelay);
                yield return new WaitForSeconds(gameOverDelay);
                GameSession.StartNewRun();
                SceneFader.FadeToScene(SceneNames.Menu, 1f);
            }
            else
            {
                SceneFader.FadeToScene(SceneNames.Game, 0.8f);
            }
        }

        private void OnBossDefeated()
        {
            if (!sequenceRunning)
                StartCoroutine(VictoryRoutine());
        }

        private IEnumerator VictoryRoutine()
        {
            sequenceRunning = true;
            yield return new WaitForSeconds(1f);
            AudioManager.Play(Sfx.Victory);
            GameEvents.ShowMessage("<color=#7CFF6B>MISSIÓ COMPLETADA!</color>", victoryDelay);
            yield return new WaitForSeconds(victoryDelay);
            GameSession.StartNewRun();
            SceneFader.FadeToScene(SceneNames.Credits, 1.2f);
        }
    }
}
