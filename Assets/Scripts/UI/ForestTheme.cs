using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JourneyHome.UI
{
    // Shared by the saved UI, scene builders, and controls created during play.
    public static class ForestTheme
    {
        public static readonly Color Background = new Color32(247, 246, 240, 255);
        public static readonly Color Surface = new Color32(255, 255, 252, 255);
        public static readonly Color Field = new Color32(237, 243, 238, 255);
        public static readonly Color Button = new Color32(221, 235, 228, 255);
        public static readonly Color Selected = new Color32(196, 220, 211, 255);
        public static readonly Color Text = new Color32(39, 62, 59, 255);
        public static readonly Color Muted = new Color32(75, 96, 89, 255);
        public static readonly Color Accent = new Color32(42, 102, 94, 255);
        public static readonly Color Gold = new Color32(126, 91, 39, 255);
        public static readonly Color Primary = new Color32(46, 109, 101, 255);
        public static readonly Color OnPrimary = new Color32(255, 255, 250, 255);

        public static ColorBlock ButtonColors
        {
            get
            {
                var colors = ColorBlock.defaultColorBlock;
                colors.highlightedColor = new Color(0.88f, 0.96f, 0.88f);
                colors.selectedColor = new Color(0.90f, 1f, 0.90f);
                colors.pressedColor = new Color(0.70f, 0.85f, 0.75f);
                colors.disabledColor = new Color(0.82f, 0.86f, 0.83f, 1);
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
            {
                text.color = TextColor(text.name);
                text.lineSpacing = 4;
            }
            foreach (var button in root.GetComponentsInChildren<Button>(true))
                button.colors = ButtonColors;
            foreach (var input in root.GetComponentsInChildren<TMP_InputField>(true)) StyleInput(input);
        }

        public static void MakePrimary(Button button)
        {
            button.GetComponent<Image>().color = Primary;
            button.GetComponentInChildren<TMP_Text>().color = OnPrimary;
        }
    }
}
