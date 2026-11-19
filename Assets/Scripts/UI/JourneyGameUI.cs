using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace JourneyHome.UI
{
    // Shared runtime controls use the existing scene's font and sliced button artwork.
    internal sealed class JourneyGameUI
    {
        private readonly TMP_FontAsset font;
        private readonly Sprite sprite;
        public JourneyGameUI(TMP_FontAsset font, Sprite sprite) { this.font = font; this.sprite = sprite; }
        public static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); return rect;
        }
        public static void Stretch(RectTransform rect)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        public static void Height(RectTransform rect, float height)
        { var size = rect.gameObject.AddComponent<LayoutElement>(); size.minHeight = size.preferredHeight = height; }
        public RectTransform Column(string name, Transform parent, bool card = false)
        {
            var rect = Rect(name, parent);
            if (card)
            {
                var image = rect.gameObject.AddComponent<Image>(); image.sprite = sprite;
                image.type = Image.Type.Sliced; image.color = ForestTheme.Surface;
            }
            var group = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandHeight = false; group.childForceExpandWidth = true;
            group.spacing = 10; group.padding = card ? new RectOffset(14, 14, 14, 14) : new RectOffset();
            return rect;
        }
        public RectTransform Row(string name, Transform parent, float spacing = 8)
        {
            var rect = Rect(name, parent);
            var group = rect.gameObject.AddComponent<HorizontalLayoutGroup>(); group.spacing = spacing;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = true; group.childForceExpandHeight = false;
            return rect;
        }
        public TMP_Text Text(Transform parent, string value, float size = 16, Color? color = null)
        {
            var text = Rect("Text", parent).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font; text.fontSize = size; text.text = value; text.richText = false;
            text.color = color ?? ForestTheme.Text; text.textWrappingMode = TextWrappingModes.Normal;
            text.lineSpacing = 4;
            text.raycastTarget = false; return text;
        }
        public Button Button(Transform parent, string label, UnityAction action, float height = 52)
        {
            var root = Rect(label, parent); Height(root, height);
            var sizing = root.GetComponent<LayoutElement>(); sizing.minWidth = 0; sizing.preferredWidth = 0; sizing.flexibleWidth = 1;
            var image = root.gameObject.AddComponent<Image>(); image.sprite = sprite;
            image.type = Image.Type.Sliced; image.color = ForestTheme.Button;
            var button = root.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            button.colors = ForestTheme.ButtonColors; if (action != null) button.onClick.AddListener(action);
            var text = Text(root, label); Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(8, 4); text.rectTransform.offsetMax = new Vector2(-8, -4);
            text.alignment = TextAlignmentOptions.Center; return button;
        }
        public TMP_InputField Input(Transform parent)
        {
            var root = Rect("Crossword answer", parent); Height(root, 54);
            root.gameObject.AddComponent<Image>().color = ForestTheme.Field;
            var area = Rect("Text Area", root); Stretch(area);
            area.offsetMin = new Vector2(12, 6); area.offsetMax = new Vector2(-12, -6);
            area.gameObject.AddComponent<RectMask2D>();
            var text = Text(area, "", 21); Stretch(text.rectTransform); text.alignment = TextAlignmentOptions.MidlineLeft;
            var hint = Text(area, "Type a word…", 16, ForestTheme.Muted); Stretch(hint.rectTransform);
            hint.alignment = TextAlignmentOptions.MidlineLeft;
            var input = root.gameObject.AddComponent<TMP_InputField>(); input.textViewport = area;
            input.textComponent = (TextMeshProUGUI)text; input.placeholder = hint;
            input.characterLimit = 12; input.contentType = TMP_InputField.ContentType.Alphanumeric;
            ForestTheme.StyleInput(input); return input;
        }
        public static void Cell(RectTransform rect, int cell, int side)
        {
            int row = cell / side, col = cell % side;
            rect.anchorMin = new Vector2((float)col / side, 1f - (float)(row + 1) / side);
            rect.anchorMax = new Vector2((float)(col + 1) / side, 1f - (float)row / side);
            float gap = side == 5 ? 1 : 3;
            rect.offsetMin = new Vector2(gap, gap); rect.offsetMax = new Vector2(-gap, -gap);
        }
    }
}
