#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EcosDeLaCripta.Combat;
using EcosDeLaCripta.Core;
using EcosDeLaCripta.Enemy;
using EcosDeLaCripta.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EcosDeLaCripta.EditorTools
{
    [InitializeOnLoad]
    public static class EnemyRoomValidation
    {
        private const string Flag = "Temp/validate_enemy_rooms.flag", Report = "Temp/EnemyRoomValidation.txt", Key = "Ecos.EnemyRoomTest";
        private static EnemyAI[] all, cases;
        private static EnemyAI enemy, guardian;
        private static PlayerController player;
        private static Vector3 home, inside, outside;
        private static HashSet<int> existingBolts;
        private static int stage, caseIndex;
        private static double since;
        private static float returnDistance;
        private static bool failed, completed, sawGuardShot;
        static EnemyRoomValidation() { EditorApplication.update += Request; EditorApplication.playModeStateChanged += Mode; }
        [MenuItem("Ecos de la Cripta/Validar límites y persecución por salas")]
        public static void Run() { Directory.CreateDirectory("Temp"); File.WriteAllText(Flag, "validate"); }
        private static void Request()
        {
            if (!File.Exists(Flag) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            File.Delete(Flag);
            if (EditorSceneManager.GetActiveScene().isDirty) { File.WriteAllText(Report, "ERROR: Guarda la escena antes de validar.\n"); return; }
            File.WriteAllText(Report, "Prueba de límites, detección y retorno por sala\n");
            EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity");
            SessionState.SetBool(Key, true); EditorApplication.isPlaying = true;
        }
        private static void Mode(PlayModeStateChange mode)
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (mode == PlayModeStateChange.EnteredPlayMode)
            {
                stage = caseIndex = 0; failed = completed = false; since = EditorApplication.timeSinceStartup;
                Application.runInBackground = true;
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
        private static void Place(Transform target, Vector3 position)
        {
            CharacterController cc = target.GetComponent<CharacterController>(); cc.enabled = false;
            target.position = position; cc.enabled = true; Physics.SyncTransforms();
        }
        private static void PrepareCase()
        {
            enemy = cases[caseIndex]; home = enemy.transform.position;
            var data = new SerializedObject(enemy);
            Vector2 min = data.FindProperty("arenaMin").vector2Value, max = data.FindProperty("arenaMax").vector2Value;
            bool fromRight = home.x < (min.x + max.x) * .5f;
            float edge = fromRight ? max.x - .15f : min.x + .15f;
            float z = Mathf.Clamp(5, min.y + .5f, max.y - .5f);
            inside = new Vector3(edge + (fromRight ? -1.6f : 1.6f), 0, z);
            outside = new Vector3(fromRight ? max.x + 2 : min.x - 2, 0, z);
            Place(enemy.transform, new Vector3(edge, 0, z)); Place(player.transform, outside);
            enemy.enabled = true;
        }
        private static void Tick()
        {
            if (EditorApplication.isPlaying && stage == 5 && existingBolts != null)
                sawGuardShot |= Object.FindObjectsByType<EnemyBolt>(FindObjectsSortMode.None).Any(b => !existingBolts.Contains(b.GetInstanceID()));
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup - since < (stage >= 4 ? 4 : 1.2)) return;
            try
            {
                if (stage == 0)
                {
                    all = Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
                    Require(all.Length == 12 && all.All(e => e.HasArenaBounds && e.ContainsInArena(e.transform.position)), "Los 12 enemigos clásicos tienen límites válidos de sala");
                    foreach (EnemyAI e in all) e.enabled = false;
                    foreach (SoulFlock f in Object.FindObjectsByType<SoulFlock>(FindObjectsSortMode.None)) f.enabled = false;
                    player = Object.FindFirstObjectByType<PlayerController>(); player.GetComponent<Health>().SetInvulnerable(120);
                    guardian = all.First(e => new SerializedObject(e).FindProperty("alwaysFollowWaypoints").boolValue);
                    cases = new[] { all.First(e => e.transform.position.x < 11),
                        all.First(e => e.transform.position.x > 16 && e.transform.position.x < 27 && new SerializedObject(e).FindProperty("ranged").boolValue),
                        all.First(e => e.transform.position.x > 48 && e.transform.position.x < 59 && e.GetComponent<Health>().MaxHealth == 8) };
                    PrepareCase();
                }
                else if (stage == 1)
                {
                    Require(enemy.State == EnemyState.Patrol && enemy.ContainsInArena(enemy.transform.position), "Caso " + (caseIndex + 1) + ": no sale ni persigue al jugador del pasillo");
                    Place(player.transform, inside);
                }
                else if (stage == 2)
                {
                    Require(enemy.State == EnemyState.Chase, "Caso " + (caseIndex + 1) + ": detecta al jugador al entrar en su sala");
                    returnDistance = Vector3.Distance(enemy.transform.position, home);
                    Place(player.transform, outside);
                }
                else if (stage == 3)
                {
                    Require(enemy.State == EnemyState.Patrol && enemy.ContainsInArena(enemy.transform.position), "Caso " + (caseIndex + 1) + ": corta la persecución al salir el jugador");
                    Require(Vector3.Distance(enemy.transform.position, home) < returnDistance - .1f, "Caso " + (caseIndex + 1) + ": regresa hacia su patrulla en vez de atascarse en la puerta");
                    enemy.enabled = false;
                    if (++caseIndex < cases.Length) { PrepareCase(); stage = 1; since = EditorApplication.timeSinceStartup; return; }
                    Place(player.transform, new Vector3(63.5f, 0, 5));
                    guardian.enabled = true; home = guardian.transform.position;
                    existingBolts = Object.FindObjectsByType<EnemyBolt>(FindObjectsSortMode.None).Select(b => b.GetInstanceID()).ToHashSet();
                }
                else if (stage == 4)
                {
                    Require(Vector3.Distance(guardian.transform.position, home) > .5f, "El guardián predictivo sigue recorriendo sus waypoints");
                    Require(!Object.FindObjectsByType<EnemyBolt>(FindObjectsSortMode.None).Any(b => !existingBolts.Contains(b.GetInstanceID())), "El guardián predictivo no dispara al jugador desde otra sala");
                    Place(player.transform, new Vector3(70, 0, 5));
                    existingBolts = Object.FindObjectsByType<EnemyBolt>(FindObjectsSortMode.None).Select(b => b.GetInstanceID()).ToHashSet();
                    sawGuardShot = false;
                }
                else if (stage == 5)
                {
                    Require(sawGuardShot, "El guardián vuelve a lanzar proyectiles reales cuando el jugador entra en su arena");
                    Place(player.transform, new Vector3(120, 0, 5));
                    foreach (EnemyAI e in all) e.enabled = true;
                }
                else if (stage == 6)
                {
                    Require(all.All(e => e.ContainsInArena(e.transform.position)), "Los 12 enemigos siguen dentro de sus límites tras patrullar");
                    completed = true; EditorApplication.isPlaying = false; return;
                }
                stage++; since = EditorApplication.timeSinceStartup;
            }
            catch (Exception ex) { failed = true; File.AppendAllText(Report, "ERROR: " + ex + "\n"); Debug.LogException(ex); EditorApplication.isPlaying = false; }
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); File.AppendAllText(Report, "OK: " + message + "\n"); }
        private static void Error(string message, string stack, LogType type) { if (type == LogType.Exception || type == LogType.Error) { failed = true; File.AppendAllText(Report, "ERROR Unity: " + message + "\n"); } }
    }
}
#endif
