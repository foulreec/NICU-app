using System;
using System.Linq;
using JourneyHome.Data;
using JourneyHome.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace JourneyHome.UI
{
    // Adds a runtime panel without rebuilding the user's saved scene or prefabs.
    public sealed class InfantCarePanel : MonoBehaviour
    {
        private InfantCareSession session;
        private RectTransform content;
        private TMP_FontAsset font;
        private Sprite buttonSprite;
        private ScrollRect scroll;
        private int activeTab;
        public int ActiveTab => activeTab;
        public void ShowTab(int tab) { activeTab = Mathf.Clamp(tab, 0, 3); Render(); scroll.verticalNormalizedPosition = 1; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var navigation = root.GetComponentInChildren<AppNavigation>(true);
                if (navigation != null) ModernAppLayout.Attach(navigation, Attach(navigation));
            }
        }

        public static InfantCarePanel Attach(AppNavigation navigation)
        {
            var existing = navigation.GetComponentInChildren<InfantCarePanel>(true);
            if (existing != null) return existing;
            var dashboard = navigation.transform.Find("Safe Area/Screens/Dashboard/Viewport/Content");
            if (dashboard == null) return null;
            var session = navigation.GetComponent<InfantCareSession>();
            if (session == null) session = navigation.gameObject.AddComponent<InfantCareSession>();
            var rect = Rect("My Baby Panel", navigation.transform.Find("Safe Area"));
            rect.gameObject.SetActive(false);
            Stretch(rect);
            rect.offsetMin = new Vector2(0, 76);
            rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            rect.gameObject.AddComponent<Image>().color = ForestTheme.Background;
            var view = rect.gameObject.AddComponent<InfantCarePanel>();
            view.session = session;
            view.font = dashboard.GetComponentInChildren<TMP_Text>(true).font;
            view.buttonSprite = dashboard.GetComponentInChildren<Button>(true).GetComponent<Image>().sprite;
            view.BuildShell(rect);
            var open = view.Button(dashboard, "My baby's journey", () =>
            {
                view.Open();
            });
            open.name = "Open My Baby";
            // Place the profile entry before the existing education and game sections.
            open.transform.SetSiblingIndex(4);
            session.Changed += view.Render;
            return view;
        }

        public void Open()
        {
            transform.SetAsLastSibling(); gameObject.SetActive(true);
            Render(); scroll.verticalNormalizedPosition = 1;
        }
        public void Close() => gameObject.SetActive(false);

        private void BuildShell(RectTransform root)
        {
            var layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 10; layout.padding = new RectOffset(0, 0, 0, 8);
            layout.childControlHeight = layout.childControlWidth = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            var back = Button(root, "Back to overview", Close); back.name = "Back to dashboard";
            var scrollRect = Rect("Care Scroll", root);
            var size = scrollRect.gameObject.AddComponent<LayoutElement>(); size.flexibleHeight = 1; size.minHeight = 0;
            scroll = scrollRect.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 24;
            var viewport = Rect("Viewport", scrollRect); Stretch(viewport);
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1); content.sizeDelta = Vector2.zero;
            var column = content.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 14; column.padding = new RectOffset(8, 8, 8, 24);
            column.childControlHeight = column.childControlWidth = true;
            column.childForceExpandHeight = false; column.childForceExpandWidth = true;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport; scroll.content = content;
        }

        private void Render()
        {
            if (!gameObject.activeInHierarchy) return;
            // Detach immediately so layout never includes the old, deferred-destroyed controls.
            foreach (Transform child in content.Cast<Transform>().ToArray())
            { child.gameObject.SetActive(false); child.SetParent(null, false); Destroy(child.gameObject); }
            Text(content, "Your baby", 28, true);
            var selected = session.Database.Selected;
            Text(content, selected == null ? "Keep your family's updates in one place." : selected.profile.nickname +
                (selected.profile.developmentalWeek == 0 ? " · Week not entered" : " · " + selected.profile.developmentalWeek + " weeks"), 17, true);
            var status = Text(content, session.Message, 14); status.name = "Care Feedback";
            var widgets = new JourneyGameUI(font, buttonSprite);
            var row = widgets.Row("Baby sections", content, 4);
            string[] labels = { "Updates", "History", "Details", "Account" };
            for (int i = 0; i < labels.Length; i++)
            {
                int tab = i;
                var button = widgets.Button(row, labels[i], () => ShowTab(tab), 48);
                button.GetComponentInChildren<TMP_Text>().fontSize = 13;
                button.GetComponent<Image>().color = i == activeTab ? ForestTheme.Selected : ForestTheme.Button;
                button.interactable = !session.Busy;
            }
            if (activeTab == 3) { CloudControls(); return; }
            if (activeTab == 2 || selected == null) { Details(); return; }
            if (activeTab == 1) { History(selected); return; }
            Text(content, "Today's observations", 20, true);
            Text(content, "Record the support your care team described. Each update stays in your baby's history.", 14);
            Track(selected, "breathing", CareStates.Breathing);
            Track(selected, "feeding", CareStates.Feeding);
            Button(content, "Switch baby or edit details", () => ShowTab(2));
        }

        private void Details()
        {
            Text(content, "Your babies", 21, true);
            if (session.Database.infants.Count == 0) Text(content, "Add a baby to start recording updates and exploring matching information.");
            foreach (var infant in session.Database.infants)
            {
                string id = infant.profile.id;
                Button(content, (id == session.Database.selectedInfantId ? "Selected: " : "Choose: ") + infant.profile.nickname,
                    async () => await session.SelectInfant(id));
            }
            var create = Card("Add a baby");
            var nickname = Input(create, "New Baby Nickname", "Nickname (avoid full names in the demo)", "", 40);
            var week = Input(create, "New Baby Week", "Developmental week, or leave blank", "", 2, true);
            Button(create, "Add baby", async () =>
            {
                if (!TryWeek(week.text, out int value)) return;
                await session.AddInfant(nickname.text, value);
            }, session.CanWrite);
            var selected = session.Database.Selected;
            if (selected == null) return;
            var profile = Card("About " + selected.profile.nickname);
            var editName = Input(profile, "Baby Nickname", "Nickname", selected.profile.nickname, 40);
            var editWeek = Input(profile, "Baby Week", "Developmental week, or leave blank",
                selected.profile.developmentalWeek == 0 ? "" : selected.profile.developmentalWeek.ToString(), 2, true);
            Text(profile, "Use the developmental week your care team uses. Age does not determine feeding or breathing status.", 14);
            Button(profile, "Save baby profile", async () =>
            {
                if (!TryWeek(editWeek.text, out int value)) return;
                await session.SaveProfile(editName.text, value);
            }, session.CanWrite);
        }

        private void History(InfantRecord selected)
        {
            Text(content, "Recent updates", 21, true);
            Text(content, "Updates are parent-reported. They can change in either direction and do not establish readiness for treatment or discharge.", 14);
            if (selected.updates.Count == 0) Text(content, "No updates recorded yet.");
            foreach (var update in selected.updates.OrderByDescending(update => DateTimeOffset.Parse(update.effectiveAtUtc))
                .ThenByDescending(update => DateTimeOffset.Parse(update.recordedAtUtc)).Take(12))
                Text(content, update.track + ": " + CareStates.Label(update.state) + "\n" +
                    DateTimeOffset.Parse(update.effectiveAtUtc).ToLocalTime().ToString("g") + " • Parent-reported", 14);
            if (selected.updates.Count > 12) Text(content, "Showing the 12 most recent updates. Earlier updates remain stored.", 13);
        }

        private void CloudControls()
        {
            var card = Card(session.IsCloud ? "Account" : "Connect your account");
            if (session.IsCloud)
            {
                Text(card, "Online changes are saved as you submit them. Local demo records are kept separate.", 14);
                Button(card, "Reload online records", async () => await session.Refresh());
                Button(card, "Sign out", session.SignOut);
                return;
            }
            if (session.Settings == null || !session.Settings.IsConfigured)
            {
                Text(card, "You're exploring a fictional demo. Online accounts aren't available yet.", 14);
                return;
            }
            var email = Input(card, "Account Email", "Email", "", 254);
            email.contentType = TMP_InputField.ContentType.EmailAddress;
            var password = Input(card, "Account Password", "Password", "", 128);
            password.contentType = TMP_InputField.ContentType.Password;
            Button(card, "Sign in", async () =>
            { string secret = password.text; password.SetTextWithoutNotify(""); await session.SignIn(email.text, secret, false); });
            Button(card, "Create account", async () =>
            { string secret = password.text; password.SetTextWithoutNotify(""); await session.SignIn(email.text, secret, true); });
            Text(card, "Demo records stay separate. Sign in again when you reopen the app to view your online records.", 13);
        }

        private void Track(InfantRecord selected, string track, string[] choices)
        {
            var card = Card(track == "breathing" ? "Breathing" : "Feeding");
            string current = selected.CurrentState(track);
            Text(card, "Recorded status: " + CareStates.Label(current), 17, true);
            var last = selected.Latest(track);
            Text(card, last == null ? "No status has been recorded." :
                "Parent-reported • " + DateTimeOffset.Parse(last.effectiveAtUtc).ToLocalTime().ToString("g"), 13);
            Text(card, "Record the support your care team described today. Choose 'Not entered / unsure' if you do not know.", 14);
            int choice = Math.Max(0, Array.IndexOf(choices, current));
            RectTransform options = null;
            Button picker = null;
            picker = Button(card, "Choose status: " + CareStates.Label(choices[choice]), () =>
            {
                options.gameObject.SetActive(!options.gameObject.activeSelf);
            });
            options = Rect("Status Options", card);
            var column = options.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 6; column.childControlHeight = column.childControlWidth = true;
            column.childForceExpandHeight = false; column.childForceExpandWidth = true;
            for (int index = 0; index < choices.Length; index++)
            {
                int selectedIndex = index;
                Button(options, CareStates.Label(choices[index]), () =>
                {
                    choice = selectedIndex;
                    picker.GetComponentInChildren<TMP_Text>().text = "Choose status: " + CareStates.Label(choices[choice]);
                    options.gameObject.SetActive(false);
                });
            }
            options.gameObject.SetActive(false);
            Button(card, "Save " + track + " update", async () => await session.Record(track, choices[choice]), session.CanWrite);
        }

        private bool TryWeek(string text, out int week)
        {
            week = 0;
            if (string.IsNullOrWhiteSpace(text)) return true;
            if (int.TryParse(text, out week) && week >= 23 && week <= 52) return true;
            content.Find("Care Feedback").GetComponent<TMP_Text>().text = "Enter a week from 23 to 52, or leave it blank.";
            return false;
        }

        private RectTransform Card(string title)
        {
            var card = Rect(title, content);
            var image = card.gameObject.AddComponent<Image>(); image.color = ForestTheme.Surface;
            image.sprite = buttonSprite; image.type = Image.Type.Sliced;
            var group = card.gameObject.AddComponent<VerticalLayoutGroup>();
            group.padding = new RectOffset(14, 14, 14, 14); group.spacing = 10;
            group.childControlHeight = group.childControlWidth = true;
            group.childForceExpandHeight = false; group.childForceExpandWidth = true;
            Text(card, title, 20, true);
            return card;
        }

        private TMP_Text Text(Transform parent, string value, float size = 16, bool bold = false)
        {
            var text = Rect("Text", parent).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font; text.fontSize = size; text.text = value; text.richText = false;
            text.color = bold ? ForestTheme.Accent : ForestTheme.Text;
            text.lineSpacing = 4;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.textWrappingMode = TextWrappingModes.Normal; text.raycastTarget = false;
            return text;
        }

        private Button Button(Transform parent, string label, UnityEngine.Events.UnityAction action, bool enabled = true)
        {
            var root = Rect(label, parent);
            var size = root.gameObject.AddComponent<LayoutElement>(); size.preferredHeight = size.minHeight = 64;
            var image = root.gameObject.AddComponent<Image>(); image.sprite = buttonSprite;
            image.type = Image.Type.Sliced; image.color = ForestTheme.Button;
            var button = root.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            button.colors = ForestTheme.ButtonColors; button.onClick.AddListener(action);
            button.interactable = enabled && !session.Busy;
            var text = Text(root, label, 16); Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(10, 6); text.rectTransform.offsetMax = new Vector2(-10, -6);
            text.alignment = TextAlignmentOptions.Center;
            return button;
        }

        private TMP_InputField Input(Transform parent, string name, string hint, string value, int limit, bool number = false)
        {
            var root = Rect(name, parent);
            var size = root.gameObject.AddComponent<LayoutElement>(); size.minHeight = size.preferredHeight = 64;
            root.gameObject.AddComponent<Image>().color = ForestTheme.Field;
            var viewport = Rect("Text Area", root); Stretch(viewport);
            viewport.offsetMin = new Vector2(10, 6); viewport.offsetMax = new Vector2(-10, -6);
            viewport.gameObject.AddComponent<RectMask2D>();
            var label = Text(viewport, value, 15); Stretch(label.rectTransform); label.alignment = TextAlignmentOptions.MidlineLeft;
            var placeholder = Text(viewport, hint, 14); Stretch(placeholder.rectTransform);
            placeholder.color = ForestTheme.Muted; placeholder.alignment = TextAlignmentOptions.MidlineLeft;
            var input = root.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = viewport; input.textComponent = (TextMeshProUGUI)label; input.placeholder = placeholder;
            input.characterLimit = limit; input.contentType = number ? TMP_InputField.ContentType.IntegerNumber : TMP_InputField.ContentType.Standard;
            input.SetTextWithoutNotify(value); input.interactable = !session.Busy;
            ForestTheme.StyleInput(input);
            return input;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); return rect;
        }
        private static void Stretch(RectTransform rect)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private void OnDestroy() { if (session != null) session.Changed -= Render; }
    }
}
