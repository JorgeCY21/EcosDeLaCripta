using System;
using EcosDeLaCripta.Ritual;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Vuforia;
using Image = UnityEngine.UI.Image;

namespace EcosDeLaCripta.AR
{
    /// <summary>Ritual móvil: seguimiento real, secuencia reproducible y recompensa vinculada al desafío de PC.</summary>
    public class RitualARController : MonoBehaviour
    {
        [SerializeField] private ImageTargetBehaviour target;
        private Transform content;
        private RitualRelic relic;
        private RectTransform introduction, result;
        private RectTransform header, footer;
        private Text status, instructions, resultCode, feedback;
        private InputField challengeInput;
        private readonly Button[] runeButtons = new Button[3];
        private readonly Image[] runeImages = new Image[3];
        private readonly Transform[] souls = new Transform[8];
        private Material soulMaterial;
        private float completionTime;
        private readonly RitualPuzzle puzzle = new RitualPuzzle();
        private string challenge => puzzle.Challenge;
        private int[] sequence => puzzle.Sequence;
        private bool tracking => puzzle.Tracking;
        private bool linked => puzzle.Linked;
        private bool solved => puzzle.Solved;
        private float revealTime => puzzle.RevealTime;
        private float errorTime => puzzle.ErrorTime;
        private int progress => puzzle.Progress;
        public bool Solved => solved;
        public bool Tracking => tracking;
        public string RewardCode => solved ? RitualProtocol.Reward(challenge) : "";
        public int Progress => progress;

        public void Configure(ImageTargetBehaviour imageTarget) => target = imageTarget;

        private void Start()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            BuildUI();
            content = new GameObject("ReliquiaAR").transform;
            content.SetParent(target.transform, false);
            content.localPosition = Vector3.up * 0.025f;
            relic = RitualRelic.Create(content, 0.15f);
            relic.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            soulMaterial = new Material(Shader.Find("Sprites/Default")) { color = RitualUI.Teal };
            for (int i = 0; i < souls.Length; i++)
            {
                GameObject soul = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(soul.GetComponent<Collider>());
                souls[i] = soul.transform;
                souls[i].SetParent(content, false);
                souls[i].localScale = new Vector3(0.009f, 0.015f, 0.009f);
                soul.GetComponent<Renderer>().sharedMaterial = soulMaterial;
            }
            var defaultHandler = target.GetComponent<DefaultObserverEventHandler>();
            if (defaultHandler != null) defaultHandler.enabled = false;
            target.OnTargetStatusChanged += TargetChanged;
            SetTracking(target.TargetStatus.Status == Status.TRACKED);
            VuforiaApplication.Instance.OnVuforiaInitialized += VuforiaInitialized;
        }

        private void VuforiaInitialized(VuforiaInitError error)
        {
            if (error != VuforiaInitError.NONE)
            {
                feedback.text = "No se pudo iniciar la cámara AR. Revisa el permiso de cámara y reinicia la app.\n" + error;
                status.text = "CÁMARA NO DISPONIBLE";
            }
        }

        private void BuildUI()
        {
            RectTransform canvas = RitualUI.Canvas("RitualAR_UI", new Vector2(1080, 1920));
            header = RitualUI.Panel(canvas, "Cabecera", new Vector2(1080, 310), new Vector2(0, 780), RitualUI.Ink);
            RitualUI.Label(header, "Brand", "ECOS DE LA CRIPTA", 28, new Vector2(960, 55), new Vector2(0, 75), RitualUI.Gold);
            RitualUI.Label(header, "Title", "LA ÉGIDA DE LAS ALMAS", 42, new Vector2(1000, 70), new Vector2(0, 5), Color.white);
            status = RitualUI.Label(header, "Tracking", "BUSCANDO EL SELLO", 25, new Vector2(980, 55), new Vector2(0, -75), RitualUI.Teal);
            footer = RitualUI.Panel(canvas, "Runas", new Vector2(1080, 435), new Vector2(0, -710), RitualUI.Ink);
            instructions = RitualUI.Label(footer, "Instrucciones", "Enfoca el sello que aparece en tu PC.", 29,
                new Vector2(960, 110), new Vector2(0, 115), Color.white);
            string[] captions = { "SOL", "LUNA", "ECO" };
            for (int i = 0; i < 3; i++)
            {
                int rune = i;
                runeButtons[i] = RitualUI.Button(footer, "Runa_" + i, captions[i], new Vector2(285, 100), new Vector2((i - 1) * 315f, -20), () => SelectRune(rune));
                runeImages[i] = runeButtons[i].GetComponent<Image>();
            }
            feedback = RitualUI.Label(footer, "Feedback", "", 24, new Vector2(960, 85), new Vector2(0, -125), RitualUI.Muted);
            introduction = RitualUI.Panel(canvas, "VincularPartida", new Vector2(1080, 1920), Vector2.zero, RitualUI.Ink);
            RitualUI.Label(introduction, "Small", "UN PACTO ENTRE DOS MUNDOS", 26, new Vector2(960, 60), new Vector2(0, 700), RitualUI.Teal);
            RitualUI.Label(introduction, "Title", "LA ÉGIDA\nDE LAS ALMAS", 70, new Vector2(960, 220), new Vector2(0, 510), RitualUI.Gold);
            var preview = RitualUI.Rect(introduction, "Sello", new Vector2(365, 365), new Vector2(0, 170)).gameObject.AddComponent<RawImage>();
            preview.texture = Resources.Load<Texture2D>("RitualSeal");
            RitualUI.Label(introduction, "Description", "En la PC, llega al altar anterior al jefe y pulsa E.\nIntroduce aquí el desafío de seis dígitos.", 31,
                new Vector2(900, 150), new Vector2(0, -110), Color.white);
            challengeInput = RitualUI.Input(introduction, "Desafio", "Código de la partida", 6, new Vector2(850, 100), new Vector2(0, -280));
            RitualUI.Button(introduction, "Vincular", "DESPERTAR EL ESCUDO", new Vector2(850, 100), new Vector2(0, -430), BeginFromInput);
            RitualUI.Label(introduction, "Hint", "Después enfoca con la cámara el sello del monitor.\nMemoriza las runas y repítelas para restaurar la reliquia.", 27,
                new Vector2(900, 140), new Vector2(0, -620), RitualUI.Muted);
            result = RitualUI.Panel(canvas, "Recompensa", new Vector2(1010, 1100), Vector2.zero, RitualUI.Ink);
            RitualUI.Label(result, "Eyebrow", "PACTO COMPLETADO", 28, new Vector2(950, 60), new Vector2(0, 430), RitualUI.Teal);
            RitualUI.Label(result, "Title", "EL ESCUDO ES TUYO", 48, new Vector2(950, 90), new Vector2(0, 320), RitualUI.Gold);
            resultCode = RitualUI.Label(result, "Codigo", "", 80, new Vector2(950, 130), new Vector2(0, 140), Color.white);
            RitualUI.Label(result, "Instructions", "Introduce estos 8 dígitos en el altar de tu PC.\nLa Égida absorberá tres impactos.\nTu aventura continúa donde la dejaste.", 30,
                new Vector2(900, 200), new Vector2(0, -80), RitualUI.Muted);
            RitualUI.Button(result, "Copiar", "COPIAR CÓDIGO", new Vector2(850, 90), new Vector2(0, -270), () => GUIUtility.systemCopyBuffer = RewardCode);
            RitualUI.Button(result, "OtraPartida", "VINCULAR OTRA PARTIDA", new Vector2(850, 90), new Vector2(0, -400), ResetLink);
            result.gameObject.SetActive(false);
            header.gameObject.SetActive(false);
            footer.gameObject.SetActive(false);
        }

        private void BeginFromInput()
        {
            if (Begin(challengeInput.text)) return;
            var hint = introduction.Find("Description").GetComponent<Text>();
            hint.text = "Escribe el desafío de seis dígitos que muestra el altar en tu PC.";
            hint.color = new Color(1f, 0.55f, 0.4f);
        }

        public bool Begin(string input)
        {
            if (!puzzle.Begin(input)) return false;
            completionTime = 0f;
            relic.SetFragments(0);
            introduction.gameObject.SetActive(false);
            result.gameObject.SetActive(false);
            header.gameObject.SetActive(true);
            footer.gameObject.SetActive(true);
            feedback.text = "DESAFÍO " + challenge + "  ·  0 / 3 RUNAS";
            return true;
        }

        private void ResetLink()
        {
            puzzle.Reset();
            result.gameObject.SetActive(false);
            introduction.gameObject.SetActive(true);
            header.gameObject.SetActive(false);
            footer.gameObject.SetActive(false);
            content.gameObject.SetActive(false);
        }

        private void TargetChanged(ObserverBehaviour observer, TargetStatus targetStatus) => SetTracking(targetStatus.Status == Status.TRACKED);

        public void SetTracking(bool value)
        {
            puzzle.Tracking = value;
            if (content != null) content.gameObject.SetActive(tracking && linked);
        }

        private void Update()
        {
            if (status == null) return;
            status.text = tracking ? "SELLO RECONOCIDO  ·  DESAFÍO " + challenge : "ENFOCA EL SELLO DEL MONITOR";
            if (content != null) content.gameObject.SetActive(tracking && linked);
            bool ready = linked && tracking && !solved;
            puzzle.Tick(Time.deltaTime);
            if (solved)
            {
                completionTime += Time.deltaTime;
                if (completionTime >= 1.8f) result.gameObject.SetActive(true);
            }
            float duration = 4.5f;
            for (int i = 0; i < 3; i++)
            {
                runeButtons[i].interactable = ready && revealTime >= duration && errorTime <= 0f;
                bool highlight = ready && errorTime <= 0f && revealTime >= 0.6f && revealTime < 3.6f &&
                    sequence[Mathf.Clamp(Mathf.FloorToInt(revealTime - 0.6f), 0, 2)] == i &&
                    (revealTime - 0.6f) % 1f < 0.7f;
                runeImages[i].color = highlight ? RitualUI.Gold : new Color(0.08f, 0.25f, 0.25f);
            }
            instructions.text = !tracking ? "Acerca la cámara al sello.\nEl ritual conserva tu progreso." :
                !linked ? "Introduce el desafío de tu partida." :
                solved ? "Las almas han restaurado la Égida." :
                errorTime > 0f ? "La runa no era esa. Observa otra vez." :
                revealTime < duration ? "Memoriza el orden de las tres runas…" : "Repite la secuencia: " + progress + " / 3";
            if (!tracking || !linked) return;
            for (int i = 0; i < souls.Length; i++)
            {
                float angle = Time.time * 0.6f + i * Mathf.PI * 2f / souls.Length;
                float radius = solved ? 0.08f : 0.15f - progress * 0.015f;
                souls[i].localPosition = new Vector3(Mathf.Cos(angle) * radius, 0.025f + Mathf.Sin(angle * 2f) * 0.01f, Mathf.Sin(angle) * radius);
            }
        }

        public bool SelectRune(int rune)
        {
            if (!puzzle.Ready || rune < 0 || rune > 2) return false;
            if (!puzzle.Select(rune))
            {
                relic.SetFragments(0);
                feedback.text = "INTÉNTALO OTRA VEZ  ·  El desafío sigue siendo el mismo.";
                return false;
            }
            relic.SetFragments(progress);
            feedback.text = "DESAFÍO " + challenge + "  ·  " + progress + " / 3 RUNAS";
            if (progress == 3)
            {
                resultCode.text = RitualProtocol.FormatReward(RewardCode);
                feedback.text = "ÉGIDA RESTAURADA  ·  Las almas han sellado el pacto.";
            }
            return true;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SetTracking(false);
        }

        private void OnDestroy()
        {
            if (target != null) target.OnTargetStatusChanged -= TargetChanged;
            VuforiaApplication.Instance.OnVuforiaInitialized -= VuforiaInitialized;
            if (soulMaterial != null) Destroy(soulMaterial);
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }
    }
}
