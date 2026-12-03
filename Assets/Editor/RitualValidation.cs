#if UNITY_EDITOR
using System;
using System.IO;
using EcosDeLaCripta.Core;
using EcosDeLaCripta.Enemy;
using EcosDeLaCripta.Player;
using EcosDeLaCripta.Ritual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EcosDeLaCripta.EditorTools
{
    [InitializeOnLoad]
    public static class RitualValidation
    {
        private const string Flag = "Temp/validate_ritual.flag";
        private const string Report = "Temp/RitualValidation.txt";
        private const string Running = "Ecos.RitualValidation";
        private static int stage;
        private static double since;
        private static float sinceGame;
        private static int initialHealth;
        private static bool failed;
        private static string responseCode;
        private static bool demoWaiting;

        static RitualValidation()
        {
            EditorApplication.update += CheckRequest;
            EditorApplication.playModeStateChanged += ModeChanged;
        }

        private static void CheckRequest()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists("Temp/build_ritual_windows.flag"))
            {
                File.Delete("Temp/build_ritual_windows.flag");
                try { WindowsBuild.Build(); File.WriteAllText("Temp/RitualWindowsBuild.txt", "OK"); }
                catch (Exception ex) { File.WriteAllText("Temp/RitualWindowsBuild.txt", ex.ToString()); Debug.LogException(ex); }
                return;
            }
            if (File.Exists("Temp/demo_ritual.flag"))
            {
                File.Delete("Temp/demo_ritual.flag");
                Demo();
                return;
            }
            if (!File.Exists(Flag) || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Flag);
            InstallAndRun();
        }

        [MenuItem("Ecos de la Cripta/Demostrar altar AR (Play Mode)")]
        public static void Demo()
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorSceneManager.GetActiveScene().isDirty) { Debug.LogError("Guarda la escena antes de abrir la demostración."); return; }
            EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity");
            SessionState.SetBool("Ecos.RitualDemo", true);
            EditorApplication.isPlaying = true;
        }

        private static void DemoTick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup - since < 1.5f) return;
            EditorApplication.update -= DemoTick;
            demoWaiting = false;
            foreach (EnemyAI enemy in Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None))
                if (enemy.transform.position.x < 82f) enemy.GetComponent<Health>().TakeDamage(100);
            foreach (SoulAgent soul in Object.FindObjectsByType<SoulAgent>(FindObjectsSortMode.None)) soul.GetComponent<Health>().TakeDamage(100);
            var player = Object.FindFirstObjectByType<PlayerController>();
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.position = new Vector3(79f, 0f, 5f);
            controller.enabled = true;
            Object.FindFirstObjectByType<RitualAltar>().Open();
        }

        [MenuItem("Ecos de la Cripta/Validar ritual AR y escudo")]
        public static void InstallAndRun()
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorSceneManager.GetActiveScene().isDirty) { Debug.LogError("Guarda tu escena antes de validar el ritual."); return; }
            File.WriteAllText(Report, "Validación del ritual PC / protocolo compartido\n");
            try
            {
                EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity");
                if (Object.FindFirstObjectByType<RitualAltar>() == null)
                {
                    new GameObject("AltarDelRitualAR", typeof(RitualAltar)).transform.position = new Vector3(79f, 0f, 5f);
                    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                    EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
                }
                Require(Resources.Load<Texture2D>("RitualSeal") != null, "Marcador original disponible en el juego");
                foreach (string challenge in new[] { "123456", "654321", "999999", "100000" })
                {
                    Require(RitualProtocol.Verify(challenge, RitualProtocol.FormatReward(RitualProtocol.Reward(challenge))), "Recompensa compatible: " + challenge);
                    int[] sequence = RitualProtocol.Sequence(challenge);
                    Require(sequence[0] != sequence[1] && sequence[0] != sequence[2] && sequence[1] != sequence[2], "Secuencia de tres runas distintas");
                }
                Require(!RitualProtocol.TryChallenge("abc123456", out _) && !RitualProtocol.TryChallenge("012345", out _), "Rechaza desafíos mal formados");
                SessionState.SetBool(Running, true);
                EditorApplication.isPlaying = true;
            }
            catch (Exception ex) { File.AppendAllText(Report, "ERROR: " + ex); Debug.LogException(ex); }
        }

        private static void ModeChanged(PlayModeStateChange mode)
        {
            if (SessionState.GetBool("Ecos.RitualDemo", false))
            {
                if (mode == PlayModeStateChange.EnteredPlayMode)
                {
                    since = EditorApplication.timeSinceStartup;
                    demoWaiting = true;
                    EditorApplication.update += DemoTick;
                }
                else if (mode == PlayModeStateChange.EnteredEditMode)
                {
                    SessionState.EraseBool("Ecos.RitualDemo");
                    if (demoWaiting) EditorApplication.update -= DemoTick;
                    demoWaiting = false;
                }
                return;
            }
            if (!SessionState.GetBool(Running, false)) return;
            if (mode == PlayModeStateChange.EnteredPlayMode)
            {
                stage = 0;
                failed = false;
                since = EditorApplication.timeSinceStartup;
                sinceGame = Time.time;
                Application.logMessageReceived += CaptureError;
                EditorApplication.update += Tick;
            }
            else if (mode == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseBool(Running);
                EditorApplication.update -= Tick;
                Application.logMessageReceived -= CaptureError;
                Time.timeScale = 1f;
                File.AppendAllText(Report, failed ? "RESULTADO: FALLÓ\n" : "RESULTADO: OK\n");
                Debug.Log("[RitualValidation] " + (failed ? "FALLÓ" : "OK"));
                EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity");
            }
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup - since < 1f) return;
            if (stage >= 1 && stage <= 3 && Time.time - sinceGame < 0.7f) return;
            try
            {
                RitualAltar altar = Object.FindFirstObjectByType<RitualAltar>();
                PlayerController player = Object.FindFirstObjectByType<PlayerController>();
                Health health = player.GetComponent<Health>();
                WardShield shield = player.GetComponent<WardShield>();
                if (stage == 4 && (shield == null || !RitualProgress.WasRestored)) return;
                if (stage == 0)
                {
                    foreach (EnemyAI enemy in Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) enemy.enabled = false;
                    foreach (SoulFlock flock in Object.FindObjectsByType<SoulFlock>(FindObjectsSortMode.None)) flock.enabled = false;
                    altar.Open();
                    Require(!altar.IsOpen, "El altar exige derrotar al guardián predictivo");
                    for (int i = 0; i < 19; i++) GameManager.Instance.OnEnemyDefeated(100, false);
                    var cc = player.GetComponent<CharacterController>();
                    cc.enabled = false;
                    player.transform.position = new Vector3(79f, 0f, 5f);
                    cc.enabled = true;
                    CameraFollow rig = Camera.main.GetComponent<CameraFollow>();
                    rig.SetFirstPersonMode(true);
                    altar.Open();
                    Require(altar.IsOpen && Time.timeScale == 0f && !player.enabled && !rig.enabled,
                        "El ritual pausa la partida y libera controles de primera persona");
                    responseCode = RitualProtocol.Reward(RitualProgress.GetChallenge());
                    string wrong = ((responseCode[0] - '0' + 1) % 10) + responseCode.Substring(1);
                    Require(!altar.TryRedeem(wrong) && !RitualProgress.Claimed, "Rechaza una recompensa incorrecta sin otorgar escudo");
                    CaptureCanvas(GameObject.Find("PactoAR_UI").GetComponent<Canvas>(), "Temp/RitualPC.png");
                    Require(altar.TryRedeem(responseCode) && !altar.IsOpen && Time.timeScale == 1f && rig.IsFirstPerson,
                        "Recompensa válida restaura la partida y su perspectiva");
                    Require(!altar.TryRedeem(responseCode) && shield.Charges == 3, "Una recompensa no puede canjearse dos veces");
                    Require(!GameObject.Find("SelloDelPacto"), "El sello del ritual queda abierto");
                    initialHealth = health.Current;
                    health.TakeDamage(2);
                    Require(shield.Charges == 2 && health.Current == initialHealth, "Primer impacto: consume una carga y protege la vida");
                    health.TakeDamage(2);
                    Require(shield.Charges == 2, "Impactos simultáneos respetan el intervalo de protección");
                }
                else if (stage == 1 || stage == 2)
                {
                    if (stage == 2) CaptureRelic();
                    health.TakeDamage(2);
                    Require(shield.Charges == 2 - stage && health.Current == initialHealth, "Carga de escudo " + (stage + 1) + " absorbida");
                }
                else if (stage == 3)
                {
                    health.TakeDamage(1);
                    Require(health.Current == initialHealth - 1, "Con el escudo agotado vuelve el daño normal");
                    GameManager.Instance.OnPlayerDied();
                    GameManager.Instance.RestartLevel();
                }
                else if (stage == 4)
                {
                    Require(RitualProgress.Claimed && GameManager.Instance.EnemiesDefeated == 19 && GameManager.Instance.Score == 1900,
                        "Reintentar conserva el pacto, puntaje y progreso previo");
                    Require(Vector3.Distance(player.transform.position, new Vector3(80f, 0f, 5f)) < 1f && shield.Charges == 3,
                        "Reaparece ante el jefe con tres cargas sin repetir AR");
                    foreach (EnemyAI enemy in Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None))
                        if (enemy.isBoss) enemy.GetComponent<Health>().TakeDamage(100);
                    Require(GameManager.Instance.State == GameState.Won, "Derrotar al jefe completa la aventura después del ritual");
                    EditorApplication.isPlaying = false;
                    return;
                }
                stage++;
                since = EditorApplication.timeSinceStartup;
                sinceGame = Time.time;
            }
            catch (Exception ex)
            {
                failed = true;
                File.AppendAllText(Report, "ERROR: " + ex + "\n");
                Debug.LogException(ex);
                EditorApplication.isPlaying = false;
            }
        }

        internal static void CaptureCanvas(Canvas canvas, string path)
        {
            Camera camera = Camera.main;
            RenderMode mode = canvas.renderMode;
            Camera oldCamera = canvas.worldCamera;
            float distance = canvas.planeDistance;
            var target = RenderTexture.GetTemporary(1920, 1080, 24);
            RenderTexture previous = RenderTexture.active;
            camera.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
            canvas.renderMode = mode;
            canvas.worldCamera = oldCamera;
            canvas.planeDistance = distance;
            camera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(image);
        }

        private static void CaptureRelic()
        {
            RitualRelic relic = Object.FindFirstObjectByType<RitualRelic>();
            Transform[] children = relic.GetComponentsInChildren<Transform>();
            int[] layers = new int[children.Length];
            for (int i = 0; i < children.Length; i++) { layers[i] = children[i].gameObject.layer; children[i].gameObject.layer = 31; }
            var camera = new GameObject("RelicPreview").AddComponent<Camera>();
            camera.cullingMask = 1 << 31;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = RitualUI.Ink;
            camera.orthographic = true;
            camera.orthographicSize = 0.65f;
            camera.transform.position = relic.transform.TransformPoint(0, 0, 3f);
            camera.transform.LookAt(relic.transform.position);
            var target = RenderTexture.GetTemporary(900, 900, 24);
            RenderTexture old = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var texture = new Texture2D(900, 900, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 900, 900), 0, 0);
            texture.Apply();
            File.WriteAllBytes("Temp/Egida3D.png", texture.EncodeToPNG());
            RenderTexture.active = old;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(texture);
            Object.Destroy(camera.gameObject);
            for (int i = 0; i < children.Length; i++) children[i].gameObject.layer = layers[i];
        }

        private static void CaptureError(string message, string trace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            failed = true;
            File.AppendAllText(Report, "UNITY ERROR: " + message + "\n" + trace + "\n");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            File.AppendAllText(Report, "OK: " + message + "\n");
        }
    }
}
#endif
