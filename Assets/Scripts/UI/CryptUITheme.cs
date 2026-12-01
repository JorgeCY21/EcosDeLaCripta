using UnityEngine;
using UnityEngine.UI;

namespace EcosDeLaCripta.UI
{
    /// <summary>Estilo compartido para placas, botones y paneles de Ecos de la Cripta.</summary>
    public static class CryptUITheme
    {
        public static readonly Color Ember = new Color(0.83f, 0.39f, 0.13f, 1f);
        public static readonly Color Wine = new Color(0.43f, 0.12f, 0.13f, 1f);
        public static readonly Color Iron = new Color(0.24f, 0.19f, 0.18f, 1f);
        public static readonly Color Parchment = new Color(0.91f, 0.84f, 0.72f, 1f);

        public static void FramePanel(GameObject panel, Color accent, float thickness = 3f)
        {
            if (panel == null || panel.GetComponent<CryptUIFrame>() != null) return;
            AddFrame(panel.transform, "OuterGothicRim", new Color(0.035f, 0.025f, 0.026f, 1f), thickness + 2f, 24f);
            AddFrame(panel.transform, "InnerGothicRim", accent, thickness, 17f, 7f);
        }

        public static void StyleButton(Button button, Color accent, bool primary = false)
        {
            if (button == null) return;
            Image image = button.targetGraphic as Image;
            if (image == null) image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = Darken(accent, primary ? 0.64f : 0.78f);
                image.raycastTarget = true;
                Shadow shadow = image.GetComponent<Shadow>();
                if (shadow == null) shadow = image.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.72f);
                shadow.effectDistance = new Vector2(0f, -4f);
                shadow.useGraphicAlpha = true;
            }
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.79f, 0.55f, 1f);
            colors.pressedColor = new Color(0.67f, 0.57f, 0.48f, 1f);
            colors.selectedColor = new Color(1f, 0.86f, 0.65f, 1f);
            colors.disabledColor = new Color(0.48f, 0.44f, 0.41f, 0.55f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.12f;
            button.colors = colors;
            AddFrame(button.transform, "ButtonOuterRim", new Color(0.025f, 0.02f, 0.02f, 0.96f), 3f, 12f);
            AddFrame(button.transform, "ButtonAccentRim", accent, 2f, 9f, 5f);
            Text label = button.GetComponentInChildren<Text>();
            if (label != null) label.color = primary && accent == Ember ? new Color(0.98f, 0.88f, 0.71f) : Parchment;
        }

        private static Color Darken(Color color, float factor) => new Color(color.r * factor, color.g * factor, color.b * factor, color.a);

        private static void AddFrame(Transform parent, string name, Color tint, float thickness, float cut, float inset = 0f)
        {
            GameObject frame = new GameObject(name, typeof(RectTransform));
            frame.transform.SetParent(parent, false);
            frame.transform.SetAsFirstSibling();
            RectTransform rt = frame.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.one * inset; rt.offsetMax = Vector2.one * -inset;
            CryptUIFrame graphic = frame.AddComponent<CryptUIFrame>();
            graphic.color = tint;
            graphic.raycastTarget = false;
            graphic.maskable = false;
            graphic.Configure(thickness, cut);
        }
    }
}
