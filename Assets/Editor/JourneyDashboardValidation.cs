using System;
using System.Linq;
using JourneyHome.Data;
using JourneyHome.Managers;
using JourneyHome.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace JourneyHome.Editor
{
    public static class JourneyDashboardValidation
    {
        private const string TestKey = "JourneyHome.Validation.DashboardOnly";

        // Run in an isolated project copy: upgrades the scene, then runs the complete regression suite.
        public static void UpdateAndValidate()
        {
            try
            {
                JourneyDashboardBuilder.UpdateScene();
                JourneyHomeFoundationValidation.ValidateExistingScene();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                CleanIsolatedSave();
                EditorApplication.Exit(1);
            }
        }

        internal static void PrepareIsolatedSave()
        {
            var session = UnityEngine.Object.FindAnyObjectByType<JourneySession>();
            if (session == null) return;
            CleanIsolatedSave();
            // This in-memory override is deliberately never saved to the checked-in scene.
            var serialized = new SerializedObject(session);
            serialized.FindProperty("saveKey").stringValue = TestKey;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void CleanIsolatedSave()
        {
            PlayerPrefs.DeleteKey(TestKey);
            PlayerPrefs.Save();
        }

        internal static void ValidateFlow(AppNavigation navigation)
        {
            var session = navigation.GetComponent<JourneySession>();
            var screens = navigation.transform.Find("Safe Area/Screens");
            var dashboard = screens.Find("Dashboard").GetComponent<DashboardScreenView>();
            var journey = screens.Find("Journey").GetComponent<JourneyScreenView>();
            var bottomNav = navigation.transform.Find("Safe Area/Bottom Navigation");
            var back = navigation.transform.Find("Safe Area/Back to Dashboard").GetComponent<Button>();
            var home = screens.Find("Home").GetComponent<HomeScreenView>();
            var development = screens.Find("Development").GetComponent<DevelopmentScreenView>();
            var week = dashboard.GetComponentsInChildren<TMP_InputField>(true).Single(input => input.name == "Developmental Week");
            bool modern = navigation.GetComponent<ModernAppLayout>() != null;
            Require(navigation.CurrentScreen == AppScreen.Dashboard && !session.Progress.HasWeek,
                "A fresh user starts on Dashboard without an invented age.");
            Require(!bottomNav.gameObject.activeSelf && !back.gameObject.activeSelf, "Dashboard has no education tabs or redundant back link.");
            foreach (string invalid in new[] { "", "22", "53", "-1", "abc" })
            {
                week.SetTextWithoutNotify(invalid);
                Require(!dashboard.TrySaveWeek() && !session.Progress.HasWeek, "Invalid week is rejected: " + invalid);
            }
            int[] weeks = { 23, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 40, 41, 52 };
            int[] minimums = { 23, 23, 28, 28, 30, 30, 32, 32, 34, 34, 36, 36, 36, 36 };
            for (int i = 0; i < weeks.Length; i++)
            {
                week.SetTextWithoutNotify(weeks[i].ToString());
                Require(dashboard.TrySaveWeek(), "Week saves: " + weeks[i]);
                Require(home.Stage.MinimumWeeks == minimums[i] && development.SelectedStage == home.Stage,
                    "Week maps to the same personalized stage in Home and Development: " + weeks[i]);
            }
            week.SetTextWithoutNotify("30");
            ButtonNamed(dashboard.transform, "Open educational app").onClick.Invoke();
            var welcome = navigation.GetComponentInChildren<WelcomeVideoPlayer>();
            Require(welcome != null && welcome.IsPresenting && navigation.CurrentScreen == AppScreen.Dashboard,
                "Entering a new week starts the welcome before opening education.");
            welcome.Skip();
            Require(navigation.CurrentScreen == AppScreen.Home && (modern ? !bottomNav.gameObject.activeSelf && !back.gameObject.activeSelf : bottomNav.gameObject.activeSelf && back.gameObject.activeSelf),
                "Dashboard education route enables the existing five tabs.");
            back.onClick.Invoke();
            Require(navigation.CurrentScreen == AppScreen.Dashboard, "Education returns to Dashboard.");
            ButtonNamed(dashboard.transform, "Enter Journey Home game").onClick.Invoke();
            Require(navigation.GetComponentInChildren<WelcomeVideoPlayer>() == null,
                "Opening the game with an unchanged saved week does not replay the video.");
            Require(navigation.CurrentScreen == AppScreen.Journey && !bottomNav.gameObject.activeSelf,
                "Dashboard game route hides the education tabs.");
            journey.GetComponent<JourneyWorkspace>()?.Show(2);
            Require(journey.CurrentWorld == 0 && session.Progress.Stars == 0, "Traveler starts at Welcome Harbor.");
            journey.SelectWorld(5);
            Require(journey.CurrentWorld == 0, "Locked worlds cannot be selected.");
            for (int world = 0; world < JourneyWorld.All.Length; world++)
            {
                Require(journey.CurrentWorld == world, "Continue opens the next world.");
                var next = ButtonNamed(journey.transform, "Continue the journey");
                Require(!next.interactable, "Learning step is required to continue.");
                int answer = JourneyWorld.All[world].Answer;
                ButtonNamed(journey.transform, "Answer " + (2 - answer)).onClick.Invoke();
                Require(session.Progress.Stars == world && !next.interactable, "A retry changes no progress.");
                Require(navigation.GetComponentInChildren<StarCelebrationPlayer>() == null,
                    "An incorrect answer does not start the star celebration.");
                ButtonNamed(journey.transform, "Answer " + (answer + 1)).onClick.Invoke();
                Require(session.Progress.Stars == world + 1 && next.interactable, "Correct learning step awards one star.");
                var celebration = navigation.GetComponentInChildren<StarCelebrationPlayer>();
                Require(celebration != null && celebration.IsPresenting,
                    "Each newly earned star starts the supplied celebration.");
                Require(JourneyProgress.Load(TestKey).IsComplete(world), "The star is saved before playback starts.");
                journey.Answer(answer);
                Require(session.Progress.Stars == world + 1, "Replaying never duplicates stars.");
                Require(navigation.GetComponentsInChildren<StarCelebrationPlayer>().Length == 1,
                    "Repeated answers do not overlap celebrations.");
                celebration.transform.Find("Safe Area/Skip Video").GetComponent<Button>().onClick.Invoke();
                Require(!celebration.IsPresenting && navigation.CurrentScreen == AppScreen.Journey && journey.CurrentWorld == world,
                    "Continue dismisses the celebration and keeps the completed challenge visible.");
                journey.Answer(answer);
                Require(navigation.GetComponentInChildren<StarCelebrationPlayer>() == null,
                    "Revisiting an earned star never replays the celebration.");
                journey.SetWeather("A resting day");
                journey.SetWeather("Foggy feelings");
                Require(session.Progress.Stars == world + 1, "Weather never removes stars.");
                next.onClick.Invoke();
            }
            Require(navigation.CurrentScreen == AppScreen.Dashboard, "Completed learning route returns to Dashboard.");
            ButtonNamed(dashboard.transform, "Enter Journey Home game").onClick.Invoke();
            var reflection = journey.GetComponentsInChildren<TMP_InputField>(true).Single(input => input.name == "Reflection");
            reflection.text = "A small moment worth remembering.";
            ButtonNamed(journey.transform, "Save my reflection").onClick.Invoke();
            journey.SelectWorld(3);
            ButtonNamed(journey.transform, "Explore my baby's stage").onClick.Invoke();
            Require(navigation.CurrentScreen == AppScreen.Development && development.SelectedStage.MinimumWeeks == 30,
                "Game mission opens personalized Development.");
            back.onClick.Invoke();
            ButtonNamed(dashboard.transform, "Enter Journey Home game").onClick.Invoke();
            Require(journey.CurrentWorld == 3, "Game position survives switching modes.");
            var restored = JourneyProgress.Load(TestKey);
            Require(restored.developmentalWeek == 30 && restored.Stars == 6 && restored.currentWorld == 3 &&
                restored.weather == "Foggy feelings" && restored.reflection == reflection.text,
                "Week, route, stars, weather, and reflection round-trip through persistent storage.");
            PlayerPrefs.SetString(TestKey, "invalid json");
            Require(!JourneyProgress.Load(TestKey).HasWeek, "Damaged storage falls back to a fresh profile.");
            PlayerPrefs.SetString(TestKey, "{\"version\":1,\"developmentalWeek\":999,\"completedWorlds\":32,\"currentWorld\":5}");
            restored = JourneyProgress.Load(TestKey);
            Require(!restored.HasWeek && restored.Stars == 0 && restored.currentWorld == 0,
                "Invalid profile fields and gaps in progress are repaired.");
            session.Commit();
            ValidateLayouts(navigation, dashboard, journey);
            Debug.Log("JOURNEY_DASHBOARD_VALIDATION_PASSED: first launch, invalid and boundary weeks, mode navigation, six worlds, retries, no duplicate stars, weather without penalties, stage missions, saved reflections, persistence and portrait layouts.");
        }

        private static void ValidateLayouts(AppNavigation navigation, DashboardScreenView dashboard, JourneyScreenView journey)
        {
            var safe = navigation.transform.Find("Safe Area").GetComponent<RectTransform>();
            safe.GetComponent<SafeAreaLayout>().enabled = false;
            safe.anchorMin = safe.anchorMax = new Vector2(0.5f, 0.5f);
            foreach (var size in new[] { new Vector2(320, 568), new Vector2(390, 760), new Vector2(430, 850) })
            {
                safe.sizeDelta = size;
                foreach (var screen in new[] { AppScreen.Dashboard, AppScreen.Journey })
                {
                    navigation.Show(screen);
                    var view = screen == AppScreen.Dashboard ? dashboard.transform : journey.transform;
                    var scroll = view.GetComponent<ScrollRect>();
                    LayoutRebuilder.ForceRebuildLayoutImmediate(safe);
                    LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
                    Canvas.ForceUpdateCanvases();
                    foreach (var button in view.GetComponentsInChildren<Button>())
                    {
                        var rect = ((RectTransform)button.transform).rect;
                        Require(rect.width >= 44 && rect.height >= 44, "Usable tap target: " + button.name + " at " + size + " dimensions " + rect.size);
                    }
                    foreach (var text in view.GetComponentsInChildren<TMP_Text>())
                    {
                        if (text.GetComponentInParent<TMP_InputField>() != null) continue;
                        text.ForceMeshUpdate();
                        Require(text.preferredHeight <= text.rectTransform.rect.height + 1,
                            screen + " text fits: " + text.name + " at " + size);
                    }
                    foreach (Transform child in scroll.content)
                    {
                        if (!child.gameObject.activeSelf) continue;
                        Require(((RectTransform)child).rect.width <= scroll.viewport.rect.width + 1,
                            "Content fits the viewport: " + child.name);
                    }
                }
            }
        }

        private static Button ButtonNamed(Transform root, string name)
        {
            foreach (var button in root.GetComponentsInChildren<Button>(true))
                if (button.name == name) return button;
            throw new InvalidOperationException("Missing button: " + name);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Dashboard validation failed: " + message);
        }
    }
}
