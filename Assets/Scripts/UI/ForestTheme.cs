using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JourneyHome.UI
{
    // Shared by the saved UI, scene builders, and controls created during play.
    public static class ForestTheme
    {
        public static readonly Color Background = new Color32(14, 33, 27, 255);
        public static readonly Color Surface = new Color32(26, 52, 43, 255);
        public static readonly Color Field = new Color32(18, 41, 31, 255);
        public static readonly Color Button = new Color32(49, 93, 70, 255);
        public static readonly Color Selected = new Color32(66, 109, 83, 255);
        public static readonly Color Text = new Color32(231, 235, 221, 255);
        public static readonly Color Muted = new Color32(181, 201, 182, 255);
        public static readonly Color Accent = new Color32(197, 221, 180, 255);
        public static readonly Color Gold = new Color32(213, 184, 122, 255);

        public static ColorBlock ButtonColors
        {
            get
            {
                var colors = ColorBlock.defaultColorBlock;
                colors.highlightedColor = new Color(0.88f, 0.96f, 0.88f);
                colors.selectedColor = new Color(0.90f, 1f, 0.90f);
                colors.pressedColor = new Color(0.70f, 0.85f, 0.75f);
                colors.disabledColor = new Color(0.58f, 0.70f, 0.62f, 0.85f);
                colors.fadeDuration = 0.18f;
                return colors;
            }
        }

        public static Color TextColor(string name)
        {
            switch (name)
            {
                case "Heading": case "Title": case "Welcome": case "Selected Stage":
                case "Brand": case "Section": case "Lantern": case "World Heading": case "Check In Heading":
                    return Accent;
                case "Placeholder": case "Source Note": case "Content Status": case "Local Storage":
                case "Map Caption": case "Week Feedback": case "Reflection Status": case "Care Team Guidance":
                    return Muted;
                default: return Text;
            }
        }

        public static void StyleInput(TMP_InputField input)
        {
            input.customCaretColor = true;
            input.caretColor = Accent;
            input.selectionColor = new Color(0.43f, 0.65f, 0.47f, 0.45f);
            input.colors = ButtonColors;
        }

        public static void ApplyTo(GameObject root)
        {
            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                // Transparent scroll viewports must remain transparent.
                if (image.color.a == 0) continue;
                if (image.GetComponent<Canvas>() != null) image.color = Background;
                else if (image.GetComponent<TMP_InputField>() != null) image.color = Field;
                else if (image.GetComponent<InfoCardView>() != null) image.color = Surface;
                else if (image.GetComponent<Button>() != null) image.color = Button;
            }
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                text.color = TextColor(text.name);
            foreach (var button in root.GetComponentsInChildren<Button>(true))
                button.colors = ButtonColors;
            foreach (var input in root.GetComponentsInChildren<TMP_InputField>(true)) StyleInput(input);
        }
    }
}
