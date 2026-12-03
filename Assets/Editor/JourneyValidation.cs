#if UNITY_EDITOR
using System;
using System.IO;
using EcosDeLaCripta.Core;
using EcosDeLaCripta.Enemy;
using EcosDeLaCripta.Player;
using EcosDeLaCripta.Ritual;
using EcosDeLaCripta.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace EcosDeLaCripta.EditorTools
{
    [InitializeOnLoad]
    public static class JourneyValidation
    {
        private const string Flag = "Temp/validate_journey.flag", Report = "Temp/JourneyValidation.txt", Key = "Ecos.JourneyTest";
        private static int stage;
        private static double since;
        private static bool failed, completed;
        [MenuItem("Ecos de la Cripta/Validar relato, minimapa y desenlace")]
        public static void Run() { Directory.CreateDirectory("Temp"); File.WriteAllText(Flag, "validate"); }
        public static void RunBatch()
        {
            Application.runInBackground = true;
            Directory.CreateDirectory("Temp");
            File.WriteAllText(Flag, "validate");
        }
        static JourneyValidation() { EditorApplication.update += Request; EditorApplication.playModeStateChanged += Mode; }
        private static void Request()
        {
            if (!File.Exists(Flag) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            File.Delete(Flag);
            if (EditorSceneManager.GetActiveScene().isDirty) { File.WriteAllText(Report, "ERROR: Guarda la escena antes de validar.\n"); return; }
            File.WriteAllText(Report, "Validación del cierre: relato, minimapa, desenlace y encuesta\n");
            EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity");
            SessionState.SetBool(Key, true);
            EditorApplication.isPlaying = true;
        }
        private static void Mode(PlayModeStateChange mode)
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (mode == PlayModeStateChange.EnteredPlayMode)
            {
                failed = completed = false; stage = 0; since = EditorApplication.timeSinceStartup;
                Application.logMessageReceived += Error;
                EditorApplication.update += Tick;
            }
            if (mode == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseBool(Key);
                EditorApplication.update -= Tick;
                Application.logMessageReceived -= Error;
                Time.timeScale = 1;
                File.AppendAllText(Report, !failed && completed ? "RESULTADO: OK\n" : "RESULTADO: INCOMPLETO O FALLÓ\n");
                EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity");
                if (Application.isBatchMode) EditorApplication.Exit(!failed && completed ? 0 : 1);
            }
        }
        private static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup - since < (stage == 5 ? 9 : 1.5)) return;
            try
            {
                CryptJourney journey = Object.FindFirstObjectByType<CryptJourney>();
                HUDController hud = Object.FindFirstObjectByType<HUDController>();
                GameManager gm = GameManager.Instance;
                var serializedHUD = new SerializedObject(hud);
                if (stage == 0)
                {
                    foreach (EnemyAI e in Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) e.enabled = false;
                    foreach (SoulFlock f in Object.FindObjectsByType<SoulFlock>(FindObjectsSortMode.None)) f.enabled = false;
                    Object.FindFirstObjectByType<PlayerController>().GetComponent<Health>().SetInvulnerable(200);
                    Require(journey.DiscoveredCount == 1 && !journey.AltarDiscovered, "El mapa empieza con una sola sala y oculta el altar");
                    var rig = Camera.main.GetComponent<CameraFollow>();
                    rig.SetFirstPersonMode(true);
                    journey.OpenIntroduction();
                    Require(journey.BlocksRestart && Time.timeScale == 0 && !rig.enabled, "El prólogo pausa y libera la cámara");
                    Capture("ElUltimoEco_UI", "Prologo");
                    journey.AdvanceIntroduction(); journey.AdvanceIntroduction(); journey.AdvanceIntroduction();
                    Require(!journey.BlocksRestart && Time.timeScale == 1 && rig.enabled && rig.IsFirstPerson, "Tres páginas restauran la perspectiva y los controles");
                    journey.OpenIntroduction(); journey.CloseIntroduction();
                    Require(Time.timeScale == 1 && rig.IsFirstPerson, "Omitir el prólogo también restaura la partida");
                    rig.SetFirstPersonMode(false);
                    Require(CryptJourney.RoomAt(new Vector3(37, 0, 5)) == 2 && CryptJourney.RoomAt(new Vector3(79, 0, 5)) == -1,
                        "El mapa distingue salas de pasillos");
                    for (int i = 0; i < 5; i++) gm.OnEnemyDefeated(100, false);
                    Teleport(new Vector3(37, 0, 5));
                }
                else if (stage == 1)
                {
                    Require(journey.DiscoveredCount == 2, "Explorar revela solo la sala visitada");
                    Text objective = (Text)serializedHUD.FindProperty("objectiveText").objectReferenceValue;
                    Require(objective.text.Contains("0/10"), "El HUD conserva diez almas");
                    Object.FindFirstObjectByType<SoulAgent>().GetComponent<Health>().TakeDamage(100);
                    Require(objective.text.Contains("1/10") && GameObject.Find("AlmaLiberada") != null, "Un alma suma una baja y genera un eco ascendente");
                    Capture("ElUltimoEco_UI", "Minimapa");
                    Teleport(new Vector3(70, 0, 5));
                }
                else if (stage == 2)
                {
                    Require(!journey.AltarDiscovered, "La sala del guardián no revela el altar a distancia");
                    Teleport(new Vector3(79, 0, 5));
                    while (gm.EnemiesDefeated < 19) gm.OnEnemyDefeated(100, false);
                }
                else if (stage == 3)
                {
                    Require(journey.AltarDiscovered, "El altar aparece al descubrir su pasillo");
                    var altar = Object.FindFirstObjectByType<RitualAltar>();
                    altar.Open();
                    Require(altar.TryRedeem(RitualProtocol.Reward(RitualProgress.GetChallenge())), "El relato conserva el canje AR y la Égida");
                    Teleport(new Vector3(88, 0, 5));
                }
                else if (stage == 4)
                {
                    foreach (EnemyAI e in Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) if (e.isBoss) e.GetComponent<Health>().TakeDamage(100);
                    Require(gm.State == GameState.Won && journey.EndingInProgress, "La muerte del jefe inicia el desenlace");
                    var won = (GameObject)serializedHUD.FindProperty("wonPanel").objectReferenceValue;
                    Require(!won.activeSelf && journey.BlocksRestart, "La victoria espera al desenlace y bloquea el reinicio accidental");
                }
                else if (stage == 5)
                {
                    Require(journey.EndingComplete && !journey.EndingInProgress, "El desenlace avanza con el juego pausado y termina");
                    var won = (GameObject)serializedHUD.FindProperty("wonPanel").objectReferenceValue;
                    Require(won.activeSelf && GameObject.Find("SalidaIluminada") != null, "El epílogo y la salida iluminada están presentes");
                    string canvas = won.GetComponentInParent<Canvas>().name;
                    Capture(canvas, "Epilogo");
                    won.transform.Find("VerCreditos").GetComponent<Button>().onClick.Invoke();
                    Require(won.transform.Find("Creditos").gameObject.activeSelf, "Los créditos se abren desde el final");
                    Capture(canvas, "Creditos");
                    won.transform.Find("Creditos/Volver").GetComponent<Button>().onClick.Invoke();
                    ((Button)serializedHUD.FindProperty("surveyWonButton").objectReferenceValue).onClick.Invoke();
                    Require(hud.IsSurveyOpen, "GUESS-18 abre desde el epílogo");
                    Capture(canvas, "Encuesta");
                    Transform survey = GameObject.Find("GUESS18Survey").transform.Find("SurveyCard");
                    for (int i = 0; i < 17; i++)
                    {
                        survey.Find("Choice1").GetComponent<Button>().onClick.Invoke();
                        survey.Find("Next").GetComponent<Button>().onClick.Invoke();
                    }
                    Require(survey.Find("Progress").GetComponent<Text>().text.Contains("18 DE 18"), "Las 18 preguntas permanecen accesibles; no se guardan respuestas de prueba");
                    completed = true; EditorApplication.isPlaying = false; return;
                }
                stage++; since = EditorApplication.timeSinceStartup;
            }
            catch (Exception ex) { failed = true; File.AppendAllText(Report, "ERROR: " + ex + "\n"); Debug.LogException(ex); EditorApplication.isPlaying = false; }
        }
        private static void Teleport(Vector3 p)
        {
            var player = Object.FindFirstObjectByType<PlayerController>(); var cc = player.GetComponent<CharacterController>();
            cc.enabled = false; player.transform.position = p; cc.enabled = true;
        }
        private static void Capture(string canvas, string file) => RitualValidation.CaptureCanvas(GameObject.Find(canvas).GetComponent<Canvas>(), "Temp/Journey_" + file + ".png");
        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); File.AppendAllText(Report, "OK: " + message + "\n"); }
        private static void Error(string message, string stack, LogType type)
        { if (type == LogType.Exception || type == LogType.Error) { failed = true; File.AppendAllText(Report, "ERROR Unity: " + message + "\n"); } }
    }
}
#endif
