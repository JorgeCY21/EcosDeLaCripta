using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace EcosDeLaCripta.UI
{
    /// <summary>
    /// Captura anónima de GUESS-18 tras una partida y agrega respuestas a un CSV compatible con Excel.
    /// Los enunciados son una traducción de trabajo al español; no se presenta como validación psicométrica local.
    /// Instrumento: Keebler et al. (2020), GUESS-18; DOI: 10.1007/s12144-020-00647-8.
    /// </summary>
    public sealed class GUESS18Survey : MonoBehaviour
    {
        private static readonly string[] Questions =
        {
            "Los controles del juego me parecieron sencillos.",
            "La interfaz del juego fue fácil de recorrer.",
            "La historia del juego me cautivó desde el comienzo.",
            "Disfruté la fantasía o la historia que presenta el juego.",
            "Mientras jugaba, me sentí desconectado/a del mundo exterior.",
            "Durante el juego, no me preocupaba revisar lo que ocurría en el mundo real.",
            "Me divertí jugando.",
            "Me aburrí mientras jugaba.",
            "El juego me permitió usar mi imaginación.",
            "Me sentí creativo/a mientras jugaba.",
            "Disfruté los efectos de sonido del juego.",
            "El audio del juego (efectos y música) mejoró mi experiencia.",
            "Me concentré mucho en mi propio desempeño.",
            "Quise hacerlo lo mejor posible durante el juego.",
            "El juego facilita la interacción social (por ejemplo, chat) entre jugadores.",
            "Me gustaría jugar este juego con otras personas.",
            "Disfruté los gráficos del juego.",
            "El aspecto visual del juego me pareció atractivo."
        };

        private static readonly string[] Dimensions =
        {
            "Usabilidad/jugabilidad", "Usabilidad/jugabilidad", "Narrativa", "Narrativa",
            "Inmersión", "Inmersión", "Disfrute", "Disfrute", "Libertad creativa",
            "Libertad creativa", "Estética de audio", "Estética de audio",
            "Logro personal", "Logro personal", "Conectividad social", "Conectividad social",
            "Estética visual", "Estética visual"
        };

        private static readonly string[] Choices =
        {
            "1 · Totalmente en desacuerdo", "2 · En desacuerdo", "3 · Algo en desacuerdo",
            "4 · Ni de acuerdo ni en desacuerdo", "5 · Algo de acuerdo", "6 · De acuerdo",
            "7 · Totalmente de acuerdo"
        };

        private static readonly Color Background = new Color(0.025f, 0.018f, 0.025f, 0.97f);
        private static readonly Color PanelColor = new Color(0.055f, 0.04f, 0.045f, 0.985f);
        private static readonly Color Accent = new Color(0.85f, 0.47f, 0.16f, 1f);
        private static readonly Color TextColor = new Color(0.94f, 0.90f, 0.85f, 1f);

        private readonly int[] answers = new int[18];
        private GameObject panel;
        private Text progressText;
        private Text questionText;
        private Text dimensionText;
        private Text statusText;
        private Button[] choiceButtons;
        private Button previousButton;
        private Button nextButton;
        private Button submitButton;
        private Button closeButton;
        private Button folderButton;
        private Action onClose;
        private int questionIndex;
        private string outcome;
        private bool submitted;
        private static Font surveyFont;
        public bool IsOpen => panel != null && panel.activeInHierarchy;

        public void Configure(Transform canvas, Action closed)
        {
            onClose = closed;
            BuildPanel(canvas);
            panel.SetActive(false);
        }

        public void Open(string gameOutcome)
        {
            outcome = gameOutcome;
            questionIndex = 0;
            submitted = false;
            Array.Clear(answers, 0, answers.Length);
            statusText.text = "Encuesta anónima y voluntaria. No solicita datos personales.";
            closeButton.gameObject.SetActive(false);
            folderButton.gameObject.SetActive(false);
            panel.SetActive(true);
            ShowQuestion();
        }

        private void BuildPanel(Transform canvas)
        {
            panel = MakeRect("GUESS18Survey", canvas.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            panel.AddComponent<Image>().color = Background;

            RectTransform card = MakeRect("SurveyCard", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1120f, 780f));
            card.gameObject.AddComponent<Image>().color = PanelColor;
            CryptUITheme.FramePanel(card.gameObject, Accent, 5f);
            AddText(card, "Eyebrow", "INSTRUMENTO DE EVALUACIÓN  /  GUESS-18", 18, new Color(0.76f, 0.68f, 0.60f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(700f, 24f), TextAnchor.MiddleCenter, FontStyle.Bold);
            AddText(card, "Title", "ENCUESTA DE EXPERIENCIA", 32, Accent,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(42f, -52f), new Vector2(-84f, 52f), TextAnchor.MiddleCenter, FontStyle.Bold);
            progressText = AddText(card, "Progress", "PREGUNTA 1 DE 18", 21, TextColor,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(700f, 32f), TextAnchor.MiddleCenter, FontStyle.Bold);
            dimensionText = AddText(card, "Dimension", "", 20, Accent,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -152f), new Vector2(850f, 30f), TextAnchor.MiddleCenter, FontStyle.Bold);
            questionText = AddText(card, "Question", "", 32, TextColor,
                new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.5f), new Vector2(0f, 48f), new Vector2(900f, 150f), TextAnchor.MiddleCenter, FontStyle.Normal);
            AddText(card, "ScaleHelp", "Selecciona una respuesta del 1 al 7", 20, new Color(0.82f, 0.78f, 0.75f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -38f), new Vector2(700f, 30f), TextAnchor.MiddleCenter, FontStyle.Normal);

            choiceButtons = new Button[7];
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                int answer = i + 1;
                Button button = MakeButton(card, "Choice" + answer, answer.ToString(),
                    new Vector2(-435f + i * 145f, -132f), new Vector2(138f, 138f), new Color(0.19f, 0.15f, 0.16f), TextColor, 20);
                button.onClick.AddListener(() => SelectAnswer(answer));
                choiceButtons[i] = button;
            }

            statusText = AddText(card, "Status", "", 18, TextColor,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 125f), new Vector2(1000f, 42f), TextAnchor.MiddleCenter, FontStyle.Normal);
            previousButton = MakeButton(card, "Previous", "‹  ANTERIOR", new Vector2(-340f, -322f), new Vector2(220f, 62f), new Color(0.22f, 0.17f, 0.18f), TextColor, 21);
            previousButton.onClick.AddListener(PreviousQuestion);
            nextButton = MakeButton(card, "Next", "SIGUIENTE  ›", new Vector2(340f, -322f), new Vector2(220f, 62f), Accent, TextColor, 21);
            nextButton.onClick.AddListener(NextQuestion);
            submitButton = MakeButton(card, "Submit", "GUARDAR RESPUESTAS", new Vector2(340f, -322f), new Vector2(300f, 62f), Accent, TextColor, 20);
            submitButton.onClick.AddListener(Submit);
            closeButton = MakeButton(card, "Close", "VOLVER", new Vector2(0f, -322f), new Vector2(220f, 62f), new Color(0.22f, 0.17f, 0.18f), TextColor, 21);
            closeButton.onClick.AddListener(() => { panel.SetActive(false); onClose?.Invoke(); });
            folderButton = MakeButton(card, "OpenFolder", "ABRIR CARPETA CSV", new Vector2(-285f, -322f), new Vector2(300f, 62f), new Color(0.22f, 0.17f, 0.18f), TextColor, 20);
            folderButton.onClick.AddListener(OpenExportFolder);
        }

        private void ShowQuestion()
        {
            progressText.text = $"PREGUNTA {questionIndex + 1} DE {Questions.Length}";
            dimensionText.text = Dimensions[questionIndex].ToUpperInvariant();
            questionText.text = Questions[questionIndex];
            previousButton.gameObject.SetActive(questionIndex > 0);
            nextButton.gameObject.SetActive(questionIndex < Questions.Length - 1);
            submitButton.gameObject.SetActive(questionIndex == Questions.Length - 1 && !submitted);
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                Text label = choiceButtons[i].GetComponentInChildren<Text>();
                label.text = "<b><size=26>" + (i + 1) + "</size></b>\n" + Choices[i].Substring(4);
                label.fontSize = 20;
                label.fontStyle = FontStyle.Normal;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                bool selected = answers[questionIndex] == i + 1;
                choiceButtons[i].GetComponent<Image>().color = selected ? new Color(0.42f, 0.19f, 0.09f) : new Color(0.12f, 0.095f, 0.095f);
                Transform rim = choiceButtons[i].transform.Find("ButtonAccentRim");
                if (rim != null) rim.GetComponent<CryptUIFrame>().color = selected ? new Color(1f, 0.63f, 0.25f) : new Color(0.36f, 0.27f, 0.23f);
            }
        }

        private void SelectAnswer(int value)
        {
            answers[questionIndex] = value;
            ShowQuestion();
        }

        private void PreviousQuestion()
        {
            if (questionIndex <= 0) return;
            questionIndex--;
            ShowQuestion();
        }

        private void NextQuestion()
        {
            if (answers[questionIndex] == 0)
            {
                statusText.text = "Selecciona una respuesta para continuar.";
                return;
            }
            questionIndex = Mathf.Min(questionIndex + 1, Questions.Length - 1);
            statusText.text = "";
            ShowQuestion();
        }

        private void Submit()
        {
            if (answers[questionIndex] == 0)
            {
                statusText.text = "Selecciona una respuesta para guardar la encuesta.";
                return;
            }
            for (int i = 0; i < answers.Length; i++)
            {
                if (answers[i] != 0) continue;
                questionIndex = i;
                statusText.text = "Responde todas las preguntas para guardar.";
                ShowQuestion();
                return;
            }

            try
            {
                string filePath = AppendResponse();
                submitted = true;
                progressText.text = "¡GRACIAS POR TU OPINIÓN!";
                dimensionText.text = "GUESS-18 · RESPUESTA REGISTRADA";
                questionText.text = "Tus respuestas se guardaron de forma anónima.";
                statusText.text = "CSV: " + filePath;
                foreach (Button choice in choiceButtons) choice.gameObject.SetActive(false);
                previousButton.gameObject.SetActive(false);
                nextButton.gameObject.SetActive(false);
                submitButton.gameObject.SetActive(false);
                closeButton.gameObject.SetActive(true);
                folderButton.gameObject.SetActive(true);
            }
            catch (Exception exception)
            {
                statusText.text = "No se pudo guardar. Cierra otros programas que usen el CSV e inténtalo de nuevo.";
                UnityEngine.Debug.LogError("[GUESS18Survey] Error al escribir el CSV: " + exception);
            }
        }

        private string AppendResponse()
        {
            string directory = Path.Combine(Application.persistentDataPath, "Evaluacion");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "GUESS18_respuestas.csv");
            bool createHeader = !File.Exists(path) || new FileInfo(path).Length == 0;
            var csv = new StringBuilder();
            if (createHeader)
            {
                csv.Append("id_anonimo,fecha_utc,resultado_partida");
                for (int i = 0; i < answers.Length; i++) csv.Append(",P").Append((i + 1).ToString("00", CultureInfo.InvariantCulture));
                csv.Append(",Usabilidad_jugabilidad,Narrativa,Inmersion,Disfrute,Libertad_creativa,Estetica_audio,Logro_personal,Conectividad_social,Estetica_visual,Puntaje_total\r\n");
            }

            csv.Append(Guid.NewGuid().ToString("N")).Append(',')
                .Append(DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)).Append(',')
                .Append(outcome);
            for (int i = 0; i < answers.Length; i++) csv.Append(',').Append(answers[i].ToString(CultureInfo.InvariantCulture));

            float total = 0f;
            for (int dimension = 0; dimension < 9; dimension++)
            {
                int first = answers[dimension * 2];
                int second = answers[dimension * 2 + 1];
                if (dimension == 3) second = 8 - second; // Ítem 8: aburrimiento, puntuación inversa.
                float average = (first + second) / 2f;
                total += average;
                csv.Append(',').Append(average.ToString("0.0", CultureInfo.InvariantCulture));
            }
            csv.Append(',').Append(total.ToString("0.0", CultureInfo.InvariantCulture)).Append("\r\n");

            using (var writer = new StreamWriter(path, true, new UTF8Encoding(true))) writer.Write(csv.ToString());
            return path;
        }

        private void OpenExportFolder()
        {
            string directory = Path.Combine(Application.persistentDataPath, "Evaluacion");
            try { Process.Start(new ProcessStartInfo { FileName = directory, UseShellExecute = true }); }
            catch (Exception exception) { UnityEngine.Debug.LogError("[GUESS18Survey] No se pudo abrir la carpeta: " + exception.Message); }
        }

        private static RectTransform MakeRect(string name, GameObject parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent.transform, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            if (anchorMin == Vector2.zero && anchorMax == Vector2.one)
            {
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }
            return rect;
        }

        private static Text AddText(RectTransform parent, string name, string value, int size, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 dimensions, TextAnchor alignment, FontStyle style)
        {
            RectTransform rect = MakeRect(name, parent.gameObject, anchorMin, anchorMax, position, dimensions);
            rect.pivot = pivot;
            Text text = rect.gameObject.AddComponent<Text>();
            if (surveyFont == null) surveyFont = Resources.Load<Font>("SurveyFonts/LiberationSans");
            text.font = surveyFont != null ? surveyFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = style;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private static Button MakeButton(RectTransform parent, string name, string label, Vector2 position, Vector2 size, Color background, Color foreground, int fontSize)
        {
            RectTransform rect = MakeRect(name, parent.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = background;
            Button button = rect.gameObject.AddComponent<Button>();
            CryptUITheme.StyleButton(button, background, name == "Next" || name == "Submit");
            Text text = AddText(rect, "Label", label, fontSize, foreground, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.rectTransform.offsetMin = new Vector2(5f, 3f);
            text.rectTransform.offsetMax = new Vector2(-5f, -3f);
            return button;
        }
    }
}
