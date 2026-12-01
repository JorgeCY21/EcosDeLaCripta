#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using EcosDeLaCripta.Combat;
using EcosDeLaCripta.Core;
using EcosDeLaCripta.Enemy;
using EcosDeLaCripta.Environment;
using EcosDeLaCripta.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EcosDeLaCripta.EditorTools
{
    /// <summary>Prueba real de la escena en Play Mode. No cierra el editor ni guarda cambios de la prueba.</summary>
    [InitializeOnLoad]
    public static class SoulFlockValidation
    {
        private const string RequestPath = "Temp/validate_soul_flock.flag";
        private const string ReportPath = "Temp/SoulFlockValidation.txt";
        private const string RunningKey = "Ecos.SoulValidation";
        private static int stage;
        private static float startTime;
        private static SoulFlock flock;
        private static SoulAgent[] souls;
        private static PlayerController player;
        private static Vector3[] initialPositions;
        private static bool failed;

        static SoulFlockValidation()
        {
            EditorApplication.update += CheckRequest;
            EditorApplication.playModeStateChanged += ModeChanged;
        }

        private static void CheckRequest()
        {
            if (!File.Exists(RequestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(RequestPath);
            InstallAndRun();
        }

        [MenuItem("Ecos de la Cripta/Validar enjambre de almas")]
        public static void InstallAndRun()
        {
            if (EditorSceneManager.GetActiveScene().isDirty)
            {
                Debug.LogError("[SoulFlockValidation] Guarda la escena antes de validar el nivel.");
                return;
            }
            File.WriteAllText(ReportPath, "Validación de enjambre de almas\n");
            try
            {
                // Instalar sobre la escena existente conserva los identificadores de los otros encuentros.
                EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity");
                if (Object.FindFirstObjectByType<SoulFlock>() == null)
                {
                    EnemyAI[] previousEnemies = Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)
                        .Where(e => e.transform.position.x > 32f && e.transform.position.x < 43f).ToArray();
                    Require(previousEnemies.Length == 3, "Tres enemigos originales en la sala del enjambre");
                    foreach (EnemyAI enemy in previousEnemies) Object.DestroyImmediate(enemy.gameObject);
                    AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Kenney/RPGAudio/chop.ogg");
                    // El clip ya importado del resto de enemigos sirve también si el pack usa otro formato.
                    if (clip == null)
                    {
                        EnemyAI reference = Object.FindFirstObjectByType<EnemyAI>();
                        clip = (AudioClip)new SerializedObject(reference).FindProperty("attackClip").objectReferenceValue;
                    }
                    LevelBuilder.BuildSoulEncounter(GameObject.Find("Level1").transform, new Vector2Int(30, -2), clip);
                    int[] thresholds = { 2, 5, 15, 18, 19 };
                    KillGate[] gates = Object.FindObjectsByType<KillGate>(FindObjectsSortMode.None).OrderBy(g => g.transform.position.x).ToArray();
                    for (int i = 0; i < gates.Length; i++) gates[i].Configure(thresholds[i]);
                    Object.FindFirstObjectByType<GameManager>().SetTotalEnemies(12 + LevelBuilder.SoulCount);
                    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                    EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
                    AssetDatabase.SaveAssets();
                }
                ExpandSoulArena();
                Level1Validator.Validate();
                EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity");
                Transform soulRoom = GameObject.Find("Level1/Rooms/Room_30").transform;
                Require(soulRoom.Cast<Transform>().Count(t => t.name == "floor") == 225, "Arena de almas de 15 x 15: 225 baldosas");
                SoulFlock configuredFlock = Object.FindFirstObjectByType<SoulFlock>();
                Require(configuredFlock.Contains(new Vector3(31f, 0f, -1f)) &&
                    configuredFlock.Contains(new Vector3(43f, 0f, 11f)), "El flocking utiliza toda la arena ampliada");
                Require(Object.FindFirstObjectByType<GameManager>().TotalEnemies == 22, "Contador total: 22");
                int[] kills = Object.FindObjectsByType<KillGate>(FindObjectsSortMode.None)
                    .OrderBy(g => g.transform.position.x)
                    .Select(g => new SerializedObject(g).FindProperty("requiredKills").intValue).ToArray();
                Require(kills.SequenceEqual(new[] { 2, 5, 15, 18, 19 }), "Umbrales de sellos: 2, 5, 15, 18, 19");
                SessionState.SetBool(RunningKey, true);
                EditorApplication.isPlaying = true;
            }
            catch (Exception ex) { File.AppendAllText(ReportPath, "ERROR: " + ex + "\n"); Debug.LogException(ex); }
        }

        private static void ExpandSoulArena()
        {
            Transform rooms = GameObject.Find("Level1/Rooms").transform;
            Transform oldRoom = rooms.Find("Room_32");
            if (oldRoom == null) return; // La ampliación ya está guardada o se generó con LevelBuilder.
            Object.DestroyImmediate(oldRoom.gameObject);
            LevelBuilder.BuildRoomGrid(rooms, new Vector2Int(30, -2), true, true,
                LevelBuilder.SoulRoomSize, LevelBuilder.SoulRoomSize);
            // Se aprovechan dos celdas de cada pasillo; las demás salas mantienen su ubicación.
            Transform entrance = rooms.Find("Corridor_27");
            foreach (Transform tile in entrance.Cast<Transform>().ToArray())
                if (tile.position.x >= 30f) Object.DestroyImmediate(tile.gameObject);
            Transform exit = rooms.Find("Corridor_43");
            foreach (Transform tile in exit.Cast<Transform>().ToArray())
                if (tile.position.x < 45f) Object.DestroyImmediate(tile.gameObject);
            exit.name = "Corridor_45";
            Transform props = GameObject.Find("Level1/Props").transform;
            foreach (Transform prop in props)
            {
                Vector3 position = prop.position;
                if (position.x < 32f || position.x > 42f) continue;
                float x = Mathf.Abs(position.x - 37f) < 0.1f ? 0f : Mathf.Sign(position.x - 37f) * 2f;
                float z = Mathf.Abs(position.z - 5f) < 0.1f ? 0f : Mathf.Sign(position.z - 5f) * 2f;
                prop.position += new Vector3(x, 0f, z);
            }
            KillGate gate = Object.FindObjectsByType<KillGate>(FindObjectsSortMode.None).OrderBy(g => g.transform.position.x).ElementAt(2);
            gate.transform.position = new Vector3(44f, gate.transform.position.y, 5f);
            SoulFlock flock = Object.FindFirstObjectByType<SoulFlock>();
            AudioClip attack = (AudioClip)new SerializedObject(flock).FindProperty("attackClip").objectReferenceValue;
            flock.Configure(new Vector2(31f, -1f), new Vector2(43f, 11f), attack);
            Transform sign = flock.transform.Find("SoulEncounterSign");
            sign.position = new Vector3(37f, 1.7f, 11f);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
        }

        private static void ModeChanged(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(RunningKey, false)) return;
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                stage = 0;
                failed = false;
                startTime = Time.time;
                Application.logMessageReceived += CaptureError;
                EditorApplication.update += Tick;
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseBool(RunningKey);
                EditorApplication.update -= Tick;
                Application.logMessageReceived -= CaptureError;
                File.AppendAllText(ReportPath, failed ? "RESULTADO: FALLÓ\n" : "RESULTADO: OK\n");
                Debug.Log("[SoulFlockValidation] " + (failed ? "FALLÓ" : "OK") + ": " + ReportPath);
                EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity");
            }
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying || Time.time - startTime < 0.7f) return;
            try
            {
                if (stage == 0)
                {
                    flock = Object.FindFirstObjectByType<SoulFlock>();
                    souls = flock.GetComponentsInChildren<SoulAgent>();
                    player = Object.FindFirstObjectByType<PlayerController>();
                    player.GetComponent<Health>().SetInvulnerable(120f);
                    foreach (EnemyAI enemy in Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) enemy.enabled = false;
                    Require(flock.State == SoulFlockState.Patrol, "Patrulla mientras el jugador está fuera de la sala");
                    initialPositions = souls.Select(s => s.transform.position).ToArray();
                    Teleport(new Vector3(37f, 0f, 3f));
                    Capture("Temp/SoulFlock.png");
                }
                else if (stage == 1)
                {
                    if (Time.time - startTime < 5f) return;
                    Require(flock.State == SoulFlockState.Chase, "Detecta y persigue al jugador dentro de la sala");
                    Require(souls.Count(s => Vector3.Distance(s.transform.position, initialPositions[Array.IndexOf(souls, s)]) > 0.4f) >= 8,
                        "Al menos ocho almas avanzan durante la persecución");
                    Require(souls.All(s => flock.Contains(s.transform.position) && float.IsFinite(s.Velocity.sqrMagnitude)),
                        "Movimiento finito y contenido dentro de la sala");
                    Capture("Temp/SoulFlockChase.png");
                    Teleport(new Vector3(30f, 0f, 5f));
                }
                else if (stage == 2)
                {
                    if (Time.time - startTime < 8f) return;
                    Require(flock.State != SoulFlockState.Chase, "Abandona la persecución al salir de la sala");
                    Require(flock.State == SoulFlockState.Patrol, "Se reagrupa y vuelve a patrullar");
                    flock.enabled = false;
                    foreach (SoulAgent soul in souls) soul.GetComponent<CharacterController>().enabled = false;
                    SoulAgent target = souls[0];
                    CharacterController cc = target.GetComponent<CharacterController>();
                    cc.enabled = false;
                    target.transform.position = new Vector3(37f, 0f, 5f);
                    cc.enabled = true;
                    target.Stop();
                    Physics.SyncTransforms();
                    Projectile prefab = (Projectile)new SerializedObject(player).FindProperty("projectilePrefab").objectReferenceValue;
                    Projectile shot = Object.Instantiate(prefab, target.transform.position + new Vector3(0f, 0.65f, -1.2f), Quaternion.identity);
                    shot.Launch(Vector3.forward, 2, player.gameObject);
                }
                else if (stage == 3)
                {
                    Require(souls[0] == null || !souls[0].IsAlive, "Un proyectil real alcanza y elimina un alma");
                    Require(GameManager.Instance.EnemiesDefeated == 1 && GameManager.Instance.Score == 45,
                        "La baja suma exactamente una vez y entrega 45 puntos");
                    foreach (SoulAgent soul in souls)
                        if (soul != null && soul.IsAlive) soul.GetComponent<CharacterController>().enabled = true;
                    foreach (EnemyAI enemy in Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None))
                        if (enemy.transform.position.x < 32f) enemy.GetComponent<Health>().TakeDamage(100);
                    foreach (SoulAgent soul in souls) if (soul != null && soul.IsAlive) soul.GetComponent<Health>().TakeDamage(100);
                    flock.enabled = true;
                }
                else if (stage == 4)
                {
                    Require(flock.AliveCount == 0, "El enjambre excluye a las almas muertas sin errores");
                    Require(GameManager.Instance.EnemiesDefeated == 15, "Cinco enemigos previos y diez almas contabilizados");
                    KillGate[] gates = Object.FindObjectsByType<KillGate>(FindObjectsSortMode.None).OrderBy(g => g.transform.position.x).ToArray();
                    Require(!gates[2].GetComponent<Collider>().enabled && gates[3].GetComponent<Collider>().enabled,
                        "Abre el sello de almas y mantiene cerrado el siguiente");
                    Require(GameManager.Instance.State == GameState.Playing, "El encuentro permite continuar hacia los guardianes");
                    EditorApplication.isPlaying = false;
                    return;
                }
                stage++;
                startTime = Time.time;
            }
            catch (Exception ex)
            {
                failed = true;
                File.AppendAllText(ReportPath, "ERROR: " + ex + "\n");
                Debug.LogException(ex);
                EditorApplication.isPlaying = false;
            }
        }

        private static void Teleport(Vector3 position)
        {
            CharacterController controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.position = position;
            controller.enabled = true;
        }

        private static void Capture(string path)
        {
            Camera camera = Camera.main;
            Vector3 position = camera.transform.position;
            Quaternion rotation = camera.transform.rotation;
            float size = camera.orthographicSize;
            camera.orthographicSize = 8.6f;
            camera.transform.position = new Vector3(37f, 15f, -5.5f);
            camera.transform.LookAt(new Vector3(37f, 0f, 5f));
            RenderTexture target = RenderTexture.GetTemporary(1280, 900, 24);
            RenderTexture previous = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            Texture2D image = new Texture2D(1280, 900, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 900), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(image);
            camera.transform.SetPositionAndRotation(position, rotation);
            camera.orthographicSize = size;
        }

        private static void CaptureError(string message, string trace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            failed = true;
            File.AppendAllText(ReportPath, "UNITY ERROR: " + message + "\n" + trace + "\n");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            File.AppendAllText(ReportPath, "OK: " + message + "\n");
        }
    }
}
#endif
