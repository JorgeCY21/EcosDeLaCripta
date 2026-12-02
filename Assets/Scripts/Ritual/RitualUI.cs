using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace EcosDeLaCripta.Ritual
{
    /// <summary>Elementos compartidos de la interfaz del pacto. Coordenadas desde el centro.</summary>
    public static class RitualUI
    {
        public static readonly Color Ink = new Color(0.025f, 0.045f, 0.075f, 0.98f);
        public static readonly Color Teal = new Color(0.25f, 0.95f, 0.79f);
        public static readonly Color Gold = new Color(1f, 0.78f, 0.37f);
        public static readonly Color Muted = new Color(0.68f, 0.77f, 0.81f);

        public static RectTransform Canvas(string name, Vector2 resolution, int order = 80)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            go.GetComponent<Canvas>().sortingOrder = order;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = resolution;
            scaler.matchWidthOrHeight = 0.5f;
            return (RectTransform)go.transform;
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 size, Vector2 position)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        public static RectTransform Panel(Transform parent, string name, Vector2 size, Vector2 position, Color color)
        {
            var rect = Rect(parent, name, size, position);
            rect.gameObject.AddComponent<Image>().color = color;
            return rect;
        }

        public static Text Label(Transform parent, string name, string message, int fontSize, Vector2 size, Vector2 position,
            Color color, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var text = Rect(parent, name, size, position).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.text = message;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            return text;
        }

        public static Button Button(Transform parent, string name, string caption, Vector2 size, Vector2 position, UnityAction action)
        {
            RectTransform rect = Panel(parent, name, size, position, new Color(0.08f, 0.25f, 0.25f));
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            var colors = button.colors;
            colors.highlightedColor = new Color(0.65f, 1f, 0.87f);
            colors.pressedColor = new Color(0.35f, 0.7f, 0.62f);
            colors.disabledColor = new Color(0.35f, 0.4f, 0.43f);
            button.colors = colors;
            button.onClick.AddListener(action);
            Label(rect, "Label", caption, 28, size - Vector2.one * 12f, Vector2.zero, Color.white);
            return button;
        }

        public static InputField Input(Transform parent, string name, string placeholder, int digits, Vector2 size, Vector2 position)
        {
            var rect = Panel(parent, name, size, position, new Color(0.075f, 0.105f, 0.14f));
            var input = rect.gameObject.AddComponent<InputField>();
            input.targetGraphic = rect.GetComponent<Image>();
            input.textComponent = Label(rect, "Text", "", 36, size - new Vector2(28f, 8f), Vector2.zero, Color.white);
            input.placeholder = Label(rect, "Placeholder", placeholder, 28, size - new Vector2(28f, 8f), Vector2.zero, Muted);
            input.contentType = InputField.ContentType.IntegerNumber;
            input.characterLimit = digits;
            input.keyboardType = TouchScreenKeyboardType.NumberPad;
            input.selectionColor = new Color(0.2f, 0.7f, 0.6f, 0.5f);
            return input;
        }
    }
}
