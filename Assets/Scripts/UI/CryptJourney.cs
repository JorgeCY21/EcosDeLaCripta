using System.Collections;
using EcosDeLaCripta.Core;
using EcosDeLaCripta.Enemy;
using EcosDeLaCripta.Player;
using EcosDeLaCripta.Ritual;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EcosDeLaCripta.UI
{
    /// <summary>Relato, cartografía descubierta y desenlace de la aventura. No modifica el combate.</summary>
    public sealed class CryptJourney : MonoBehaviour
    {
        public static CryptJourney Instance { get; private set; }
        public static bool IntroRequested { get; set; }
        public bool BlocksRestart => introOpen || EndingInProgress;
        public bool EndingInProgress { get; private set; }
        public bool EndingComplete { get; private set; }
        public int DiscoveredCount { get { int count = 0; foreach (bool value in discovered) if (value) count++; return count; } }
        public bool AltarDiscovered { get; private set; }
        public static readonly string[] RoomTitles = {
            "ANTESALA DE LOS ECOS", "GALERÍA DE CUCHILLAS", "OSARIO DE LAS ALMAS",
            "SANTUARIO DEL BRUTO", "ARENA DE LA TRAYECTORIA", "CÁMARA DEL ÚLTIMO ECO" };
        private static readonly string[] RoomStories = {
            "Los sellos aún obedecen al guardián. Rompe el primero y encuentra el origen de las voces.",
            "Estos centinelas juraron proteger a los muertos. Ahora impiden que nadie los libere.",
            "Las almas han olvidado quiénes fueron. Rompe su corrupción para que puedan recordar.",
            "Al otro lado aguarda el custodio del altar. Las voces ya no te piden ayuda: te acompañan.",
            "Aprende su recorrido y esquiva sus disparos. Tras él descansa la reliquia que las almas recuerdan.",
            "GUARDIÁN: «Fuera de estos muros solo les espera el olvido. Aquí permanecerán a salvo. Para siempre.»" };
        private static readonly float[] RoomLeft = { 0, 16, 30, 48, 64, 82 };
        private static readonly float[] RoomRight = { 10, 26, 44, 58, 76, 94 };
        private static readonly int[] SealKills = { 2, 5, 15, 18, 19, 22 };
        private readonly bool[] discovered = new bool[6];
        private Image[] nodes, gates;
        private Text[] numbers;
        private RectTransform canvas, map, playerDot, altarDot, card, intro, ending;
        private Text mapStatus, cardTitle, cardBody, introTitle, introBody, introProgress, endingText;
        private CanvasGroup cardAlpha;
        private HUDController hud;
        private GameManager gm;
        private PlayerController player;
        private CameraFollow cameraRig;
        private RitualAltar altar;
        private bool introOpen, priorPlayerEnabled, priorCameraEnabled, priorPerspective, claimedSeen, soulsFreed;
        private float priorTimeScale, cardTime;
        private int introPage, currentRoom = -1;
        private Material endingMaterial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession() { IntroRequested = false; Instance = null; }

        private IEnumerator Start()
        {
            Instance = this;
            hud = GetComponent<HUDController>();
            yield return null;
            gm = GameManager.Instance;
            player = FindFirstObjectByType<PlayerController>();
            cameraRig = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
            altar = FindFirstObjectByType<RitualAltar>();
            if (gm == null || player == null || cameraRig == null) yield break;
            BuildInterface();
            gm.OnStateChanged += OnStateChanged;
            if (RitualProgress.WasRestored)
            {
                for (int i = 0; i < 5; i++) discovered[i] = true;
                AltarDiscovered = soulsFreed = claimedSeen = true;
            }
            bool showIntro = IntroRequested && !RitualProgress.WasRestored;
            IntroRequested = false;
            if (showIntro) OpenIntroduction();
            UpdateMap();
        }

        private void BuildInterface()
        {
            canvas = RitualUI.Canvas("ElUltimoEco_UI", new Vector2(1920, 1080), 30);
            map = RitualUI.Panel(canvas, "Minimapa", new Vector2(460, 180), new Vector2(700, 325), RitualUI.Ink);
            CryptUITheme.FramePanel(map.gameObject, CryptUITheme.Ember, 2);
            RitualUI.Label(map, "Title", "CARTOGRAFÍA DE LA CRIPTA", 17, new Vector2(420, 28), new Vector2(0, 61), RitualUI.Gold);
            nodes = new Image[6]; gates = new Image[5]; numbers = new Text[6];
            for (int i = 0; i < 6; i++)
            {
                float x = -185 + i * 74;
                nodes[i] = RitualUI.Panel(map, "Sala_" + (i + 1), new Vector2(44, 44), new Vector2(x, 5), Color.gray).GetComponent<Image>();
                nodes[i].raycastTarget = false;
                numbers[i] = RitualUI.Label(nodes[i].transform, "Numero", (i + 1).ToString(), 20, new Vector2(38, 38), Vector2.zero, RitualUI.Ink);
                if (i < 5)
                {
                    gates[i] = RitualUI.Panel(map, "Sello_" + (i + 1), new Vector2(16, 5), new Vector2(x + 37, 5), CryptUITheme.Wine).GetComponent<Image>();
                    gates[i].raycastTarget = false;
                }
            }
            playerDot = RitualUI.Panel(map, "TuPosicion", new Vector2(9, 9), new Vector2(-185, 5), Color.white);
            playerDot.GetComponent<Image>().raycastTarget = false;
            playerDot.localRotation = Quaternion.Euler(0, 0, 45);
            altarDot = RitualUI.Rect(map, "AltarDescubierto", new Vector2(25, 25), new Vector2(149, 36));
            RitualUI.Label(altarDot, "Simbolo", "A", 17, new Vector2(25, 25), Vector2.zero, RitualUI.Gold);
            altarDot.gameObject.SetActive(false);
            mapStatus = RitualUI.Label(map, "Estado", "Blanco: tú   Dorado: despejada   Rojo: sello", 14, new Vector2(430, 35), new Vector2(0, -59), RitualUI.Muted);
            map.GetComponent<Image>().raycastTarget = false;

            card = RitualUI.Panel(canvas, "VocesDeLaCripta", new Vector2(1180, 145), new Vector2(-100, -345), RitualUI.Ink);
            CryptUITheme.FramePanel(card.gameObject, RitualUI.Teal, 2);
            card.GetComponent<Image>().raycastTarget = false;
            cardAlpha = card.gameObject.AddComponent<CanvasGroup>();
            cardAlpha.blocksRaycasts = false;
            cardTitle = RitualUI.Label(card, "Title", "", 22, new Vector2(1100, 35), new Vector2(0, 42), RitualUI.Gold);
            cardBody = RitualUI.Label(card, "Relato", "", 25, new Vector2(1080, 78), new Vector2(0, -14), CryptUITheme.Parchment);
            card.gameObject.SetActive(false);

            intro = RitualUI.Panel(canvas, "Prologo", new Vector2(1920, 1080), Vector2.zero, new Color(.018f, .027f, .04f, .98f));
            var introPlate = RitualUI.Panel(intro, "Pergamino", new Vector2(1300, 740), Vector2.zero, RitualUI.Ink);
            CryptUITheme.FramePanel(introPlate.gameObject, RitualUI.Gold, 3);
            RitualUI.Label(introPlate, "Eyebrow", "ECOS DE LA CRIPTA", 24, new Vector2(1100, 45), new Vector2(0, 270), RitualUI.Teal);
            introTitle = RitualUI.Label(introPlate, "Title", "", 54, new Vector2(1140, 100), new Vector2(0, 165), RitualUI.Gold);
            introBody = RitualUI.Label(introPlate, "Historia", "", 32, new Vector2(1050, 240), new Vector2(0, -15), CryptUITheme.Parchment);
            introProgress = RitualUI.Label(introPlate, "Pagina", "", 18, new Vector2(400, 40), new Vector2(0, -195), RitualUI.Muted);
            RitualUI.Button(introPlate, "Continuar", "CONTINUAR", new Vector2(370, 66), new Vector2(240, -282), AdvanceIntroduction);
            RitualUI.Button(introPlate, "Omitir", "OMITIR HISTORIA", new Vector2(370, 66), new Vector2(-240, -282), CloseIntroduction);
            intro.gameObject.SetActive(false);

            ending = RitualUI.Panel(canvas, "Desenlace", new Vector2(1920, 180), new Vector2(0, -430), new Color(.018f, .027f, .04f, .94f));
            endingText = RitualUI.Label(ending, "Despedida", "LOS SELLOS HAN CAÍDO", 34, new Vector2(1600, 80), new Vector2(0, 12), RitualUI.Gold);
            RitualUI.Label(ending, "Omitir", "Espacio o Esc para continuar", 18, new Vector2(700, 30), new Vector2(0, -55), RitualUI.Muted);
            ending.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (canvas == null || gm == null) return;
            Keyboard keyboard = Keyboard.current;
            if (introOpen)
            {
                if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) CloseIntroduction();
                else if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame) AdvanceIntroduction();
                return;
            }
            bool inPlay = gm.State == GameState.Playing;
            bool ritualOpen = altar != null && altar.IsOpen;
            map.gameObject.SetActive(inPlay && !ritualOpen);
            if (!inPlay || ritualOpen) { card.gameObject.SetActive(false); return; }
            UpdateMap();
            if (gm.EnemiesDefeated >= 15 && !soulsFreed)
            {
                soulsFreed = true;
                Tell("DIEZ VOCES, UNA PROMESA", "La corrupción se desvanece. Las almas recuerdan el pacto: «Te esperaremos junto al último altar.»");
            }
            if (RitualProgress.Claimed && !claimedSeen)
            {
                claimedSeen = true;
                Tell("LA ÉGIDA DE LAS ALMAS", "«Ya no caminas a solas.» Las tres runas guardan la promesa de quienes has liberado.");
            }
            if (cardTime > 0)
            {
                cardTime -= Time.deltaTime;
                card.gameObject.SetActive(true);
                cardAlpha.alpha = Mathf.Clamp01(cardTime / .8f);
            }
            else card.gameObject.SetActive(false);
        }

        private void UpdateMap()
        {
            Vector3 position = player.transform.position;
            int room = RoomAt(position);
            if (room >= 0)
            {
                if (!discovered[room]) Tell(RoomTitles[room], RoomStories[room]);
                discovered[room] = true;
                currentRoom = room;
            }
            if (position.x >= 77 && position.x <= 81 && Mathf.Abs(position.z - 5) <= 2 && discovered[4]) AltarDiscovered = true;
            altarDot.gameObject.SetActive(AltarDiscovered);
            for (int i = 0; i < nodes.Length; i++)
            {
                nodes[i].gameObject.SetActive(discovered[i]);
                bool cleared = gm.EnemiesDefeated >= SealKills[i];
                nodes[i].color = i == currentRoom ? RitualUI.Teal : cleared ? RitualUI.Gold : new Color(.4f, .46f, .5f);
                if (i < gates.Length)
                {
                    gates[i].gameObject.SetActive(discovered[i]);
                    gates[i].color = cleared ? RitualUI.Gold : new Color(.8f, .22f, .2f);
                }
            }
            // Interpolación por sala y pasillo: la posición sigue al jugador también entre nodos.
            float mapX = -185;
            float[] centers = { 5, 21, 37, 53, 70, 88 };
            for (int i = 0; i < 5; i++)
                if (position.x >= centers[i]) mapX = -185 + (i + Mathf.Clamp01((position.x - centers[i]) / (centers[i + 1] - centers[i]))) * 74;
            playerDot.anchoredPosition = new Vector2(mapX, 5 + Mathf.Clamp(position.z - 5, -7, 7) * 1.6f);
        }

        public static int RoomAt(Vector3 position)
        {
            for (int i = 0; i < RoomLeft.Length; i++)
            {
                float minZ = i == 2 ? -2 : i >= 4 ? -1 : 0;
                float maxZ = i == 2 ? 12 : i >= 4 ? 11 : 10;
                if (position.x >= RoomLeft[i] - .45f && position.x <= RoomRight[i] + .45f && position.z >= minZ - .45f && position.z <= maxZ + .45f) return i;
            }
            return -1;
        }

        private void Tell(string title, string body)
        {
            cardTitle.text = title;
            cardBody.text = body;
            cardTime = 8f;
            cardAlpha.alpha = 1;
        }

        public void OpenIntroduction()
        {
            if (intro == null || introOpen || gm.State != GameState.Playing || (altar != null && altar.IsOpen)) return;
            introOpen = true;
            introPage = 0;
            priorTimeScale = Time.timeScale;
            priorPlayerEnabled = player.enabled;
            priorCameraEnabled = cameraRig.enabled;
            priorPerspective = cameraRig.IsFirstPerson;
            cameraRig.SetFirstPersonMode(false);
            player.enabled = cameraRig.enabled = false;
            Time.timeScale = 0;
            map.gameObject.SetActive(false);
            card.gameObject.SetActive(false);
            intro.gameObject.SetActive(true);
            ShowIntroPage();
        }

        private void ShowIntroPage()
        {
            string[] titles = { "EL ÚLTIMO ECO", "LA PROMESA DEL CUSTODIO", "QUE LAS ALMAS DESCANSEN" };
            string[] bodies = {
                "La cripta se levantó para proteger a los muertos.\nSu guardián temió dejarlos partir… y convirtió su refugio en una prisión.",
                "Eres el último custodio que aún escucha sus voces.\nHas descendido para romper los sellos y devolverles el descanso que les fue negado.",
                "Libera a las almas del osario. Restaura su Égida en el altar.\nDespués, enfrenta al Guardián de la Cripta.\nNo has venido a conquistar este lugar. Has venido a cumplir una promesa." };
            introTitle.text = titles[introPage];
            introBody.text = bodies[introPage];
            introProgress.text = (introPage + 1) + " / 3    —    Espacio para continuar";
        }

        public void AdvanceIntroduction()
        {
            if (!introOpen) return;
            if (++introPage >= 3) CloseIntroduction(); else ShowIntroPage();
        }

        public void CloseIntroduction()
        {
            if (!introOpen) return;
            introOpen = false;
            intro.gameObject.SetActive(false);
            Time.timeScale = priorTimeScale;
            player.enabled = priorPlayerEnabled;
            cameraRig.enabled = priorCameraEnabled;
            cameraRig.SetFirstPersonMode(priorPerspective);
        }

        private void OnStateChanged(GameState state)
        {
            if (state == GameState.Won && !EndingInProgress && !EndingComplete) StartCoroutine(PlayEnding());
        }

        private IEnumerator PlayEnding()
        {
            EndingInProgress = true;
            hud.RefreshResultPanels();
            map.gameObject.SetActive(false);
            card.gameObject.SetActive(false);
            cameraRig.SetFirstPersonMode(false);
            cameraRig.enabled = false;
            player.enabled = false;
            player.GetComponent<Health>().SetInvulnerable(10000);
            Time.timeScale = 0;
            var camera = Camera.main;
            camera.orthographic = true;
            Vector3 initialPosition = camera.transform.position;
            Quaternion initialRotation = camera.transform.rotation;
            float initialSize = camera.orthographicSize;
            var exit = new GameObject("SalidaIluminada");
            exit.transform.position = new Vector3(92.5f, 0, 5);
            Light light = exit.AddComponent<Light>();
            light.type = LightType.Point; light.range = 9; light.color = RitualUI.Gold; light.intensity = 0;
            endingMaterial = new Material(Shader.Find("Sprites/Default"));
            var arch = exit.AddComponent<LineRenderer>();
            arch.sharedMaterial = endingMaterial;
            arch.useWorldSpace = false;
            arch.startWidth = arch.endWidth = .15f;
            arch.startColor = arch.endColor = new Color(.8f, 1, .85f, .95f);
            arch.positionCount = 25;
            for (int i = 0; i < 25; i++)
            {
                float angle = i / 24f * Mathf.PI;
                arch.SetPosition(i, new Vector3(0, .1f + Mathf.Sin(angle) * 2.7f, Mathf.Cos(angle) * 1.2f));
            }
            EnemyAI[] remainingEnemies = FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
            foreach (EnemyAI enemy in remainingEnemies)
            {
                Animator animator = enemy.GetComponentInChildren<Animator>();
                if (animator != null) animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            }
            foreach (TextMesh label in FindObjectsByType<TextMesh>(FindObjectsSortMode.None))
                if (label.gameObject.name == "DamageNumber") label.gameObject.SetActive(false);
            for (int i = 0; i < 12; i++) ReleasedSoul.Spawn(new Vector3(84 + i % 5 * 1.6f, .8f, 2 + i / 5 * 2), 7f);
            ending.gameObject.SetActive(true);
            float elapsed = 0;
            while (elapsed < 8)
            {
                elapsed += Time.unscaledDeltaTime;
                if (elapsed > 1.2f)
                    foreach (EnemyAI enemy in remainingEnemies) if (enemy != null && enemy.gameObject.activeSelf) enemy.gameObject.SetActive(false);
                float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / 3));
                camera.transform.position = Vector3.Lerp(initialPosition, new Vector3(88, 12, -4), t);
                camera.transform.rotation = Quaternion.Slerp(initialRotation, Quaternion.LookRotation(new Vector3(88, 0, 5) - new Vector3(88, 12, -4)), t);
                camera.orthographicSize = Mathf.Lerp(initialSize, 8.5f, t);
                light.intensity = Mathf.Lerp(0, 8, t);
                RenderSettings.ambientLight = Color.Lerp(new Color(.025f, .025f, .025f), new Color(.32f, .31f, .26f), t);
                endingText.text = elapsed < 3 ? "LOS SELLOS HAN CAÍDO" : "«Gracias, custodio. Ya podemos partir.»";
                Keyboard keyboard = Keyboard.current;
                if (elapsed > .8f && keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)) break;
                yield return null;
            }
            ending.gameObject.SetActive(false);
            EndingInProgress = false;
            EndingComplete = true;
            hud.RefreshResultPanels();
        }

        private void OnDestroy()
        {
            if (gm != null) gm.OnStateChanged -= OnStateChanged;
            if (introOpen) Time.timeScale = priorTimeScale;
            if (EndingInProgress || EndingComplete) Time.timeScale = 1;
            if (canvas != null) Destroy(canvas.gameObject);
            if (endingMaterial != null) Destroy(endingMaterial);
            if (Instance == this) Instance = null;
        }
    }
}
