#if UNITY_EDITOR
using System;
using System.IO;
using EcosDeLaCripta.Audio;
using EcosDeLaCripta.Core;
using EcosDeLaCripta.Enemy;
using EcosDeLaCripta.Player;
using EcosDeLaCripta.Ritual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace EcosDeLaCripta.EditorTools
{
    [InitializeOnLoad]
    public static class PactMusicValidation
    {
        private const string Flag = "Temp/validate_pact_music.flag", Report = "Temp/PactMusicValidation.txt", Key = "Ecos.PactMusicTest";
        private static int stage, directorId;
        private static double since;
        private static float musicTime;
        private static bool failed, completed;
        static PactMusicValidation() { EditorApplication.update += Request; EditorApplication.playModeStateChanged += Mode; }
        [MenuItem("Ecos de la Cripta/Validar música del pacto y jefe")]
        public static void Run() { Directory.CreateDirectory("Temp"); File.WriteAllText(Flag, "validate"); }
        private static void Request()
        {
            if (!File.Exists(Flag) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            File.Delete(Flag);
            if (EditorSceneManager.GetActiveScene().isDirty) { File.WriteAllText(Report, "ERROR: Guarda la escena antes de validar.\n"); return; }
            File.WriteAllText(Report, "Validación musical: menú, guardián, pacto, pausa, jefe y desenlace\n");
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            SessionState.SetBool(Key, true);
            EditorApplication.isPlaying = true;
        }
        private static void Mode(PlayModeStateChange mode)
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (mode == PlayModeStateChange.EnteredPlayMode)
            {
                stage = 0; failed = completed = false; since = EditorApplication.timeSinceStartup;
                Application.logMessageReceived += Error; EditorApplication.update += Tick;
            }
            if (mode == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseBool(Key); EditorApplication.update -= Tick; Application.logMessageReceived -= Error;
                Time.timeScale = 1;
                File.AppendAllText(Report, completed && !failed ? "RESULTADO: OK\n" : "RESULTADO: INCOMPLETO O FALLÓ\n");
                EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity");
            }
        }
        private static AudioSource Source(string name) => DungeonAudioDirector.Instance.transform.Find(name).GetComponent<AudioSource>();
        private static void Teleport(float x)
        {
            var player = Object.FindFirstObjectByType<PlayerController>(); var controller = player.GetComponent<CharacterController>();
            controller.enabled = false; player.transform.position = new Vector3(x, 0, 5); controller.enabled = true;
        }
        private static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup - since < (stage == 7 ? 8 : 2)) return;
            try
            {
                if (stage == 0)
                {
                    directorId = DungeonAudioDirector.Instance.GetInstanceID();
                    Require(Source("Musica_Ambiente").isPlaying, "El ambiente comienza en el menú");
                    musicTime = Source("Musica_Ambiente").time;
                    SceneManager.LoadScene("Level1");
                }
                else if (stage == 1)
                {
                    Require(DungeonAudioDirector.Instance.GetInstanceID() == directorId && Source("Musica_Ambiente").time > musicTime,
                        "El ambiente conserva su director y posición al entrar desde el menú");
                    foreach (EnemyAI enemy in Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) enemy.enabled = false;
                    foreach (SoulFlock flock in Object.FindObjectsByType<SoulFlock>(FindObjectsSortMode.None)) flock.enabled = false;
                    Object.FindFirstObjectByType<PlayerController>().GetComponent<Health>().SetInvulnerable(120);
                    Teleport(70);
                }
                else if (stage == 2)
                {
                    Require(Source("Musica_Boss_Final").volume < .001f && Source("Musica_Ambiente").volume > .1f,
                        "La arena del Guardián de Trayectoria no activa prematuramente la música del jefe final");
                    for (int i = 0; i < 19; i++) GameManager.Instance.OnEnemyDefeated(100, false);
                    Teleport(79);
                }
                else if (stage == 3)
                {
                    AudioSource pact = Source("Musica_Pacto_Almas");
                    Require(pact.clip != null && pact.clip.name == "PactoAlmas" && pact.isPlaying && pact.volume > .2f,
                        "Tras el guardián, el pasillo del altar reproduce la pista tranquila del pacto");
                    Require(Source("Musica_Ambiente").volume < .001f && Source("Musica_Boss_Final").volume < .001f,
                        "La calma sustituye al ambiente y a la música de combate");
                    Object.FindFirstObjectByType<RitualAltar>().Open(); musicTime = pact.time;
                }
                else if (stage == 4)
                {
                    Require(Time.timeScale == 0 && Source("Musica_Pacto_Almas").isPlaying && Source("Musica_Pacto_Almas").time > musicTime,
                        "La música tranquila continúa durante el ritual con el juego pausado");
                    Require(Object.FindFirstObjectByType<RitualAltar>().TryRedeem(RitualProtocol.Reward(RitualProgress.GetChallenge())), "El ritual conserva su recompensa");
                    Teleport(88);
                }
                else if (stage == 5)
                {
                    Require(Source("Musica_Boss_Final").isPlaying && Source("Musica_Boss_Final").volume > .3f && Source("Musica_Pacto_Almas").volume < .001f,
                        "La tensión regresa al entrar en la arena del jefe final");
                    GameManager.Instance.OnEnemyDefeated(0, true);
                }
                else if (stage == 6)
                {
                    AudioSource victory = Source("Musica_Almas_Libres");
                    Require(victory.clip != null && victory.clip.name == "AlmasLibres" && victory.isPlaying && victory.volume > .2f &&
                        Source("Musica_Boss_Final").volume < .001f && Source("Musica_Pacto_Almas").volume < .001f,
                        "Al vencer al jefe suena la celebración AlmasLibres, sin música triste del altar ni combate");
                    musicTime = victory.time;
                }
                else if (stage == 7)
                {
                    Require(Object.FindFirstObjectByType<UI.CryptJourney>().EndingComplete && Source("Musica_Almas_Libres").isPlaying &&
                        Source("Musica_Almas_Libres").time > musicTime, "La celebración continúa durante el epílogo con el juego pausado");
                    GameManager.Instance.ReturnToMenu();
                }
                else if (stage == 8)
                {
                    Require(Source("Musica_Ambiente").isPlaying && Source("Musica_Ambiente").volume > .2f && Source("Musica_Almas_Libres").volume < .001f,
                        "Volver al menú restaura su ambiente y detiene la celebración");
                    completed = true; EditorApplication.isPlaying = false; return;
                }
                stage++; since = EditorApplication.timeSinceStartup;
            }
            catch (Exception ex) { failed = true; File.AppendAllText(Report, "ERROR: " + ex + "\n"); Debug.LogException(ex); EditorApplication.isPlaying = false; }
        }
        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); File.AppendAllText(Report, "OK: " + message + "\n"); }
        private static void Error(string message, string stack, LogType type)
        { if (type == LogType.Error || type == LogType.Exception) { failed = true; File.AppendAllText(Report, "ERROR Unity: " + message + "\n"); } }
    }
}
#endif
