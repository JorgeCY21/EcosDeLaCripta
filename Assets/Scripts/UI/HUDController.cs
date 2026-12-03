using System.Collections;
using EcosDeLaCripta.Core;
using EcosDeLaCripta.Player;
using EcosDeLaCripta.Ritual;
using UnityEngine;
using UnityEngine.UI;

namespace EcosDeLaCripta.UI
{
    /// <summary>Conecta el GameManager/Health del jugador con el HUD y las pantallas de victoria/derrota del Nivel 1.</summary>
    public class HUDController : MonoBehaviour
    {
        [Header("HUD en partida")]
        [SerializeField] private Slider healthSlider;
        [SerializeField] private Text healthText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text objectiveText;
        [SerializeField] private Text pickupAnnouncementText;

        [Header("Paneles de estado")]
        [SerializeField] private GameObject wonPanel;
        [SerializeField] private GameObject lostPanel;
        [SerializeField] private Button retryWonButton;
        [SerializeField] private Button retryLostButton;
        [SerializeField] private Button menuWonButton;
        [SerializeField] private Button menuLostButton;
        [SerializeField] private Button surveyWonButton;
        [SerializeField] private Button surveyLostButton;

        private Health playerHealth;
        private PlayerController playerController;
        private Coroutine pickupRoutine;
        private GUESS18Survey survey;
        private CryptJourney journey;
        private Text finalScore;
        public bool IsSurveyOpen => survey != null && survey.IsOpen;

        /// <summary>Usado por el LevelBuilder de editor para enlazar todos los elementos del HUD generados.</summary>
        public void Bind(Slider hpSlider, Text hpText, Text score, Text objective, Text pickupAnnouncement,
            GameObject won, GameObject lost,
            Button wonRetryBtn, Button lostRetryBtn, Button wonMenuBtn, Button lostMenuBtn,
            Button wonSurveyBtn, Button lostSurveyBtn)
        {
            healthSlider = hpSlider;
            healthText = hpText;
            scoreText = score;
            objectiveText = objective;
            pickupAnnouncementText = pickupAnnouncement;
            wonPanel = won;
            lostPanel = lost;
            retryWonButton = wonRetryBtn;
            retryLostButton = lostRetryBtn;
            menuWonButton = wonMenuBtn;
            menuLostButton = lostMenuBtn;
            surveyWonButton = wonSurveyBtn;
            surveyLostButton = lostSurveyBtn;
        }

        private void Start()
        {
            journey = gameObject.AddComponent<CryptJourney>();
            BuildEpilogue();
            if (retryWonButton != null) retryWonButton.onClick.AddListener(() => GameManager.Instance.RestartLevel());
            if (retryLostButton != null) retryLostButton.onClick.AddListener(() => GameManager.Instance.RestartLevel());
            if (menuWonButton != null) menuWonButton.onClick.AddListener(() => GameManager.Instance.ReturnToMenu());
            if (menuLostButton != null) menuLostButton.onClick.AddListener(() => GameManager.Instance.ReturnToMenu());
            survey = gameObject.AddComponent<GUESS18Survey>();
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
            if (canvas != null) survey.Configure(canvas.transform, CloseSurvey);
            if (surveyWonButton != null) surveyWonButton.onClick.AddListener(() => OpenSurvey("victoria"));
            if (surveyLostButton != null) surveyLostButton.onClick.AddListener(() => OpenSurvey("derrota"));

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnScoreChanged += HandleScoreChanged;
                GameManager.Instance.OnProgressChanged += HandleProgressChanged;
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                HandleStateChanged(GameManager.Instance.State);
                HandleScoreChanged(GameManager.Instance.Score);
                HandleProgressChanged(GameManager.Instance.EnemiesDefeated, GameManager.Instance.TotalEnemies);
            }

            FindPlayer();
        }

        private void FindPlayer()
        {
            var go = GameObject.FindGameObjectWithTag("Player");
            if (go == null) return;
            playerHealth = go.GetComponent<Health>();
            playerController = go.GetComponent<PlayerController>();
            if (playerController != null) playerController.OnPowerUpCollected += HandlePowerUpCollected;
            if (playerHealth != null)
            {
                playerHealth.OnChanged += HandleHealthChanged;
                HandleHealthChanged(playerHealth.Current, playerHealth.MaxHealth);
            }
        }

        private void HandleHealthChanged(int current, int max)
        {
            if (healthSlider != null)
            {
                healthSlider.maxValue = max;
                healthSlider.value = current;
            }
            if (healthText != null) healthText.text = $"Vida: {current}/{max}";
        }

        private void HandleScoreChanged(int score)
        {
            if (scoreText != null) scoreText.text = $"Puntaje: {score}";
        }

        private void HandlePowerUpCollected(string label)
        {
            if (pickupAnnouncementText == null) return;
            if (pickupRoutine != null) StopCoroutine(pickupRoutine);
            pickupRoutine = StartCoroutine(ShowPickupAnnouncement(label));
        }

        private IEnumerator ShowPickupAnnouncement(string label)
        {
            pickupAnnouncementText.gameObject.SetActive(true);
            pickupAnnouncementText.text = "✦  " + label.ToUpperInvariant() + "  ✦";
            Color baseColor = new Color(1f, 0.78f, 0.24f, 1f);
            float t = 0f;
            while (t < 0.2f)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / 0.2f);
                pickupAnnouncementText.transform.localScale = Vector3.Lerp(Vector3.one * 0.72f, Vector3.one, p);
                pickupAnnouncementText.color = baseColor;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(1.25f);
            t = 0f;
            while (t < 0.5f)
            {
                t += Time.unscaledDeltaTime;
                baseColor.a = 1f - Mathf.Clamp01(t / 0.5f);
                pickupAnnouncementText.color = baseColor;
                yield return null;
            }
            pickupAnnouncementText.gameObject.SetActive(false);
            pickupRoutine = null;
        }

        private void HandleProgressChanged(int defeated, int total)
        {
            if (objectiveText == null) return;
            if (defeated < 2) objectiveText.text = $"I  ANTESALA DE LOS ECOS  •  {defeated}/2";
            else if (defeated < 5) objectiveText.text = $"II  GALERÍA DE CUCHILLAS  •  {defeated - 2}/3";
            else if (defeated < 15) objectiveText.text = $"III  ENJAMBRE DE ALMAS  •  {defeated - 5}/10";
            else if (defeated < 18) objectiveText.text = $"IV  SANTUARIO DEL BRUTO  •  {defeated - 15}/3";
            else if (defeated < 19) objectiveText.text = "V  ARENA DE LA TRAYECTORIA  •  0/1";
            else objectiveText.text = "VI  DERROTA AL GUARDIÁN DE LA CRIPTA";
        }

        private void HandleStateChanged(GameState state)
        {
            if (state == GameState.Won && healthSlider != null) healthSlider.transform.parent.gameObject.SetActive(false);
            if (wonPanel != null) wonPanel.SetActive(state == GameState.Won && journey != null && journey.EndingComplete);
            if (lostPanel != null) lostPanel.SetActive(state == GameState.Lost);
            if (finalScore != null && GameManager.Instance != null) finalScore.text =
                $"PUNTAJE FINAL   {GameManager.Instance.Score}     |     ALMAS LIBERADAS   10 / 10";
        }

        public void RefreshResultPanels() { if (GameManager.Instance != null) HandleStateChanged(GameManager.Instance.State); }

        private void BuildEpilogue()
        {
            if (wonPanel == null) return;
            wonPanel.GetComponent<Image>().color = new Color(.025f, .045f, .065f, 1);
            Text title = wonPanel.transform.Find("Title")?.GetComponent<Text>();
            if (title != null)
            {
                title.text = "LAS ALMAS DESCANSAN";
                title.fontSize = 48;
                title.color = RitualUI.Gold;
                title.rectTransform.anchoredPosition = new Vector2(0, 225);
                title.rectTransform.sizeDelta = new Vector2(1400, 90);
            }
            Transform plate = wonPanel.transform.Find("CompletionAltar");
            if (plate != null)
            {
                var rect = (RectTransform)plate;
                rect.anchorMin = new Vector2(.12f, .1f); rect.anchorMax = new Vector2(.88f, .9f);
            }
            RitualUI.Label(wonPanel.transform, "Epilogo", "El guardián cayó. Su promesa dejó de ser una prisión.\nLas voces encontraron el camino y la cripta, por fin, guardó silencio.\n\nLa Égida se apagó al cumplir su propósito.\nTú conservaste aquello que ninguna piedra podía encerrar: su recuerdo.",
                27, new Vector2(1240, 240), new Vector2(0, 55), CryptUITheme.Parchment);
            finalScore = RitualUI.Label(wonPanel.transform, "ResultadoFinal", "", 24, new Vector2(1300, 60), new Vector2(0, -100), RitualUI.Teal);
            if (retryWonButton != null)
            {
                retryWonButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(-330, -205);
                retryWonButton.GetComponentInChildren<Text>().color = CryptUITheme.Parchment;
            }
            if (menuWonButton != null) menuWonButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(330, -205);
            if (surveyWonButton != null) surveyWonButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -295);
            var credits = RitualUI.Panel(wonPanel.transform, "Creditos", new Vector2(1920, 1080), Vector2.zero, new Color(.025f, .045f, .075f, 1));
            RitualUI.Label(credits, "Title", "TRIAS GAMES", 52, new Vector2(1400, 90), new Vector2(0, 310), RitualUI.Gold);
            RitualUI.Label(credits, "Equipo", "Jorge Enrique Condorios Yllpuma\nGeraldine Marjorie Umasi Coaguila\nCarlo Joaquin Valdivia Luna", 32, new Vector2(1350, 180), new Vector2(0, 130), CryptUITheme.Parchment);
            RitualUI.Label(credits, "Reconocimientos", "Desarrollo de Software para Juegos — UNSA\nDocente: José Alfredo Sulla Torres\n\nModelos y efectos: Kenney, Mini Dungeon y RPG Audio (CC0)\nMotor: Unity   |   Realidad aumentada: Vuforia Engine\nEvaluación de experiencia: GUESS-18, Keebler y colaboradores (2020)",
                24, new Vector2(1450, 240), new Vector2(0, -120), RitualUI.Muted);
            RitualUI.Button(credits, "Volver", "VOLVER AL DESENLACE", new Vector2(460, 65), new Vector2(0, -340), () => credits.gameObject.SetActive(false));
            credits.gameObject.SetActive(false);
            RitualUI.Button(wonPanel.transform, "VerCreditos", "CRÉDITOS", new Vector2(280, 64), new Vector2(0, -205), () => { credits.gameObject.SetActive(true); credits.SetAsLastSibling(); });
        }

        private void OpenSurvey(string outcome)
        {
            if (surveyWonButton != null) surveyWonButton.interactable = false;
            if (surveyLostButton != null) surveyLostButton.interactable = false;
            survey?.Open(outcome);
        }

        private void CloseSurvey()
        {
            if (surveyWonButton != null) surveyWonButton.interactable = true;
            if (surveyLostButton != null) surveyLostButton.interactable = true;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnScoreChanged -= HandleScoreChanged;
                GameManager.Instance.OnProgressChanged -= HandleProgressChanged;
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
            }
            if (playerHealth != null) playerHealth.OnChanged -= HandleHealthChanged;
            if (playerController != null) playerController.OnPowerUpCollected -= HandlePowerUpCollected;
        }
    }
}
