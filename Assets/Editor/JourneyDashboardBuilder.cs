using JourneyHome.Data;
using JourneyHome.Managers;
using JourneyHome.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static JourneyHome.Editor.JourneyHomeFoundationBuilder;

namespace JourneyHome.Editor
{
    public static class JourneyDashboardBuilder
    {
        [MenuItem("Journey Home/Update Dashboard and Game")]
        public static void UpdateFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) UpdateScene();
        }

        // Idempotent upgrade of the saved foundation; existing educational objects are retained.
        public static void UpdateScene()
        {
            if (!PrepareDashboardResources(UpdateScene)) return;
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var navigation = Object.FindAnyObjectByType<AppNavigation>();
            var home = Object.FindAnyObjectByType<HomeScreenView>(FindObjectsInactive.Include);
            Populate(navigation, home, LoadDevelopmentStages());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Journey Home dashboard and game updated: " + ScenePath);
        }

        internal static void Populate(AppNavigation navigation, HomeScreenView home, DevelopmentStage[] stages)
        {
            Transform safe = navigation.transform.Find("Safe Area");
            Transform screens = safe.Find("Screens");
            foreach (string name in new[] { "Dashboard", "Journey" })
            {
                Transform previous = screens.Find(name);
                if (previous != null) Object.DestroyImmediate(previous.gameObject);
            }
            Transform oldBack = safe.Find("Back to Dashboard");
            if (oldBack != null) Object.DestroyImmediate(oldBack.gameObject);
            var back = ButtonInstance(ButtonPath, safe, "Back to dashboard");
            back.name = "Back to Dashboard";
            back.transform.SetAsFirstSibling();
            back.GetComponent<LayoutElement>().preferredHeight = 44;
            back.GetComponent<LayoutElement>().minHeight = 44;
            back.GetComponent<Image>().color = ForestTheme.Surface;
            back.GetComponentInChildren<TMP_Text>().fontSize = 15;

            var session = navigation.GetComponent<JourneySession>();
            if (session == null) session = navigation.gameObject.AddComponent<JourneySession>();
            session.Configure(stages, home, screens.Find("Development").GetComponent<DevelopmentScreenView>());

            var dashboard = ScrollScreen("Dashboard", screens, out var dashboardPanel);
            dashboard.GetComponent<VerticalLayoutGroup>().spacing = 12;
            Text("Brand", dashboard, "JOURNEY HOME  /  YOUR DASHBOARD", 12, FontStyles.Bold);
            var greeting = Text("Welcome", dashboard, "Welcome to your journey", 29, FontStyles.Bold);
            var summary = Text("Personalized Summary", dashboard, "A little support, at your own pace.", 17);
            var weekCard = Card(dashboard, "Make this space yours", "Your baby's current developmental week\nUse the week your care team uses, including time since birth; for example, 30 weeks.");
            var week = Input("Developmental Week", weekCard.transform, "Enter week (23-52)", false);
            week.contentType = TMP_InputField.ContentType.IntegerNumber;
            week.characterLimit = 2;
            var save = ButtonInstance(ButtonPath, weekCard.transform, "Save my baby's week");
            var message = Text("Week Feedback", weekCard.transform, "You can explore first and add your baby's week later.", 13);
            Card(dashboard, "Learn & feel supported", "Your familiar Home, Development, Connect, Learn, and Calm space.");
            var education = ButtonInstance(ButtonPath, dashboard, "Open educational app");
            Card(dashboard, "A little adventure together", "Carry your lantern through six gentle worlds. Learn, collect stars, and make room for rest.");
            var play = ButtonInstance(ButtonPath, dashboard, "Enter Journey Home game");
            var progress = Text("Journey Summary", dashboard, "Your Journey Lantern is ready. Begin at Welcome Harbor.", 14);
            Text("Local Storage", dashboard, "Your week, game progress, and optional reflection are saved on this device.", 12);
            dashboardPanel.AddComponent<DashboardScreenView>().Configure(session, navigation, greeting, summary,
                message, progress, week, save, education, play);

            var content = ScrollScreen("Journey", screens, out var journeyPanel);
            content.GetComponent<VerticalLayoutGroup>().spacing = 14;
            Text("Brand", content, "JOURNEY HOME  /  PLAY & LEARN", 12, FontStyles.Bold);
            Text("Title", content, "Every tiny step matters", 28, FontStyles.Bold);
            var light = Text("Lantern", content, "JOURNEY LANTERN  |  0 / 6 learning stars", 15, FontStyles.Bold);
            var mapRect = Rect("Traveler Map", content);
            Size(mapRect, 150);
            var map = mapRect.gameObject.AddComponent<JourneyMapGraphic>();
            map.color = Color.white;
            map.raycastTarget = false;
            Text("Map Caption", content, "Your little traveler carries a lantern toward Home Bridge. Stars mark learning in the app.", 14);
            var story = Card(content, "Welcome Harbor", JourneyWorld.All[0].Story);
            Text("Check In Heading", content, "How does today feel?", 19, FontStyles.Bold);
            Text("Check In Help", content, "Choose a sky for your feelings. You can change it anytime.", 14);
            string[] skies = { "Sunny moments", "Foggy feelings", "A resting day" };
            var weatherButtons = new Button[skies.Length];
            for (int i = 0; i < skies.Length; i++) weatherButtons[i] = ButtonInstance(ButtonPath, content, skies[i]);
            var sky = Text("Weather", content, "A quiet start\nEvery tiny step matters. Go at your own pace.", 15);
            var missionCard = Card(content, "One tiny mission", "Explore a developmental stage with your care team.");
            var dailyMission = missionCard.transform.Find("Body").GetComponent<TMP_Text>();
            var learnStage = ButtonInstance(ButtonPath, missionCard.transform, "Explore my baby's stage");
            var question = Card(content, JourneyWorld.All[0].Activity, JourneyWorld.All[0].Question);
            var answers = new Button[2];
            for (int i = 0; i < answers.Length; i++)
            {
                answers[i] = ButtonInstance(ButtonPath, content, JourneyWorld.All[0].Choices[i]);
                answers[i].name = "Answer " + (i + 1);
                answers[i].GetComponent<LayoutElement>().preferredHeight = 88;
                answers[i].GetComponent<LayoutElement>().minHeight = 88;
                var label = answers[i].GetComponentInChildren<TMP_Text>();
                label.fontSize = 15;
                label.margin = new Vector4(12, 0, 12, 0);
            }
            var response = Text("Answer Feedback", content, "Take a tiny learning step whenever you feel ready.", 16);
            var next = ButtonInstance(ButtonPath, content, "Continue the journey");
            next.interactable = false;
            Text("World Heading", content, "Your learning pathway", 21, FontStyles.Bold);
            var worlds = new Button[JourneyWorld.All.Length];
            for (int i = 0; i < worlds.Length; i++)
            {
                worlds[i] = ButtonInstance(ButtonPath, content, JourneyWorld.All[i].Name);
                worlds[i].name = "World " + i;
                worlds[i].GetComponentInChildren<TMP_Text>().fontSize = 15;
                worlds[i].GetComponent<Image>().color = ForestTheme.Surface;
            }
            var badgesCard = Card(content, "Your keepsakes", "Your first keepsake will appear after a learning moment.");
            var badges = badgesCard.transform.Find("Body").GetComponent<TMP_Text>();
            var journalCard = Card(content, "A moment to reflect", "What is one small thing you want to remember? There is no right answer.");
            var journal = Input("Reflection", journalCard.transform, "A small moment from today...", true);
            journal.characterLimit = 600;
            var saveJournal = ButtonInstance(ButtonPath, journalCard.transform, "Save my reflection");
            var reflectionMessage = Text("Reflection Status", journalCard.transform, "Optional. Your note stays on this device.", 13);
            Card(content, "Alongside your care team", "This is a learning adventure. Stars and worlds do not measure your baby's health or readiness to go home. Ask your care team about clinical milestones and discharge preparation.");
            journeyPanel.AddComponent<JourneyScreenView>().Configure(session, navigation, light, sky, dailyMission,
                response, badges, reflectionMessage, story, question, worlds, weatherButtons, answers,
                next, learnStage, saveJournal, journal, map);
            navigation.ConfigureDashboard(new ScreenBinding { screen = AppScreen.Dashboard, panel = dashboardPanel },
                new ScreenBinding { screen = AppScreen.Journey, panel = journeyPanel },
                safe.Find("Bottom Navigation").gameObject, back);
        }

        private static TMP_InputField Input(string name, Transform parent, string placeholder, bool multiline)
        {
            var root = Rect(name, parent);
            Size(root, multiline ? 150 : 54);
            root.gameObject.AddComponent<Image>().color = ForestTheme.Field;
            var viewport = Rect("Text Area", root);
            Stretch(viewport);
            viewport.offsetMin = new Vector2(12, 10);
            viewport.offsetMax = new Vector2(-12, -10);
            viewport.gameObject.AddComponent<RectMask2D>();
            var value = Text("Text", viewport, "", 16);
            Stretch(value.rectTransform);
            var hint = Text("Placeholder", viewport, placeholder, 16);
            Stretch(hint.rectTransform);
            hint.color = ForestTheme.Muted;
            var input = root.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = viewport;
            input.textComponent = (TextMeshProUGUI)value;
            input.placeholder = hint;
            input.lineType = multiline ? TMP_InputField.LineType.MultiLineNewline : TMP_InputField.LineType.SingleLine;
            ForestTheme.StyleInput(input);
            return input;
        }
    }
}
