using System;
using System.Linq;
using JourneyHome.Data;
using JourneyHome.Managers;
using JourneyHome.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace JourneyHome.Editor
{
    // Batch-only smoke check; does not run or change scenes during normal editor use.
    [InitializeOnLoad]
    public static class JourneyHomeFoundationValidation
    {
        private const string ValidationKey = "JourneyHome.BatchValidation";

        static JourneyHomeFoundationValidation()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        public static void BuildAndValidate()
        {
            try
            {
                JourneyHomeFoundationBuilder.Build(BeginValidation);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        public static void UpdateDevelopmentAndValidate()
        {
            try
            {
                JourneyHomeFoundationBuilder.UpdateDevelopmentScreen();
                BeginValidation();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        private static void BeginValidation()
        {
            // Reopen from disk to verify serialization, not only the builder's live objects.
            EditorSceneManager.OpenScene(JourneyHomeFoundationBuilder.ScenePath);
            JourneyDashboardValidation.PrepareIsolatedSave();
            SessionState.SetBool(ValidationKey, true);
            EditorApplication.EnterPlaymode();
        }

        public static void ValidateExistingScene() => BeginValidation();

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (!Application.isBatchMode || !SessionState.GetBool(ValidationKey, false) ||
                state != PlayModeStateChange.EnteredPlayMode) return;
            EditorApplication.delayCall += Validate;
        }

        private static void Validate()
        {
            try
            {
                var navigation = UnityEngine.Object.FindAnyObjectByType<AppNavigation>();
                var home = UnityEngine.Object.FindAnyObjectByType<HomeScreenView>(FindObjectsInactive.Include);
                Require(navigation != null && home != null, "Home and navigation components exist.");
                JourneyDashboardValidation.ValidateFlow(navigation);
                navigation.GetComponent<JourneySession>().SetWeek(23);
                navigation.Show(AppScreen.Home);
                Require(home.Stage != null && home.Stage.IsPlaceholder, "Example stage is bound and marked as placeholder.");
                Require(home.Stage.MinimumWeeks == 23 && home.Stage.MaximumWeeks == 27, "Example stage age range.");
                Require(home.Stage.Senses.Count == 5 && home.Stage.Senses.Select(s => s.Category).Distinct().Count() == 5,
                    "All five distinct sensory categories are serialized.");
                Require(EventSystem.current != null && EventSystem.current.GetComponent<InputSystemUIInputModule>() != null,
                    "Navigation uses the installed Input System.");
                var scaler = navigation.GetComponent<CanvasScaler>();
                Require(scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize && scaler.referenceResolution == new Vector2(390, 844),
                    "Portrait Canvas scaling is configured.");
                var panels = navigation.transform.Find("Safe Area/Screens");
                var nav = navigation.transform.Find("Safe Area/Bottom Navigation");
                Require(panels.childCount == 7 && nav.childCount == 5, "Five educational panels plus Dashboard and Journey, with five educational tabs.");
                for (int i = 0; i < 5; i++)
                {
                    nav.GetChild(i).GetComponent<Button>().onClick.Invoke();
                    Require(navigation.CurrentScreen == (AppScreen)i, "Tab click selects its screen.");
                    for (int j = 0; j < panels.childCount; j++)
                        Require(panels.GetChild(j).gameObject.activeSelf == (i == j), "Only the selected panel is active.");
                }
                navigation.Show(AppScreen.Home);
                panels.GetChild(0).GetComponentsInChildren<Button>().Single().onClick.Invoke();
                Require(navigation.CurrentScreen == AppScreen.Development, "Learn more opens Development.");
                navigation.Show(AppScreen.Home);
                Require(home.GetComponentsInChildren<TMP_Text>().Any(t => t.text == home.Stage.DailyTip), "Home displays the stage asset's tip.");

                var developmentPanel = panels.Find("Development");
                var development = developmentPanel.GetComponent<DevelopmentScreenView>();
                Require(development != null, "Development view is serialized.");
                navigation.Show(AppScreen.Development);
                var stageButtons = developmentPanel.Find("Viewport/Content/Stage Choices").GetComponentsInChildren<Button>();
                string[] expectedLabels = { "23\u201327 weeks", "28\u201329 weeks", "30\u201331 weeks", "32\u201333 weeks", "34\u201335 weeks", "36\u201340+ weeks" };
                Require(stageButtons.Length == 6, "Six stage choices are available.");
                for (int i = 0; i < stageButtons.Length; i++)
                {
                    Require(stageButtons[i].GetComponentInChildren<TMP_Text>().text == expectedLabels[i], "Stage ranges are shown in order.");
                    stageButtons[i].onClick.Invoke();
                    Require(development.SelectedStage.DisplayName == expectedLabels[i] && home.Stage == development.SelectedStage,
                        "A stage button updates Development and Home.");
                    Require(development.SelectedStage.Senses.Count == 5 && development.SelectedStage.Senses.Select(s => s.Category).Distinct().Count() == 5,
                        "Every stage has all five categories.");
                    var cards = development.GetComponentsInChildren<InfoCardView>();
                    Require(cards.Length == 5, "Development uses exactly five sensory cards.");
                    foreach (var sense in development.SelectedStage.Senses)
                        Require(cards.Any(card => card.transform.Find("Body").GetComponent<TMP_Text>().text == sense.Description &&
                            card.transform.Find("Heading").GetComponent<TMP_Text>().text == DevelopmentScreenView.CategoryTitle(sense.Category)),
                            "Card heading and body match the selected data asset.");
                    Require(developmentPanel.Find("Viewport/Content/Source Note").GetComponent<TMP_Text>().text == development.SelectedStage.SourceNote,
                        "Source note follows the selected stage.");
                    navigation.Show(AppScreen.Home);
                    Require(home.GetComponentsInChildren<TMP_Text>().Any(t => t.text == expectedLabels[i]), "Home shows the selected stage.");
                    panels.GetChild(0).GetComponentsInChildren<Button>().Single().onClick.Invoke();
                    Require(development.SelectedStage.DisplayName == expectedLabels[i], "Stage selection survives tab changes and learn-more.");
                }

                // Exercise the layout at several portrait widths and safe-area heights.
                var safe = navigation.transform.Find("Safe Area").GetComponent<RectTransform>();
                safe.GetComponent<SafeAreaLayout>().enabled = false;
                safe.anchorMin = safe.anchorMax = new Vector2(0.5f, 0.5f);
                foreach (var size in new[] { new Vector2(320, 568), new Vector2(390, 760), new Vector2(430, 850) })
                {
                    safe.sizeDelta = size;
                    navigation.Show(AppScreen.Home);
                    LayoutRebuilder.ForceRebuildLayoutImmediate(safe);
                    Canvas.ForceUpdateCanvases();
                    Require(Mathf.Abs(((RectTransform)nav).rect.height - 56) < 1,
                        "Bottom navigation stays at its compact height instead of taking spare page height.");
                    var scroll = home.GetComponent<ScrollRect>();
                    LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
                    foreach (Transform child in nav)
                    {
                        var rect = ((RectTransform)child).rect;
                        Require(rect.width >= 44 && rect.height >= 44, "Navigation tap targets remain usable at " + size);
                        var label = child.GetComponentInChildren<TMP_Text>();
                        label.ForceMeshUpdate();
                        Require(label.textInfo.lineCount == 1 && !label.isTextOverflowing,
                            "Navigation labels fit on one line at " + size);
                    }
                    foreach (var text in home.GetComponentsInChildren<TMP_Text>())
                    {
                        text.ForceMeshUpdate();
                        Require(text.preferredHeight <= text.rectTransform.rect.height + 1, "Home text fits vertically: " + text.name + " at " + size);
                    }
                    foreach (Transform child in scroll.content)
                        Require(((RectTransform)child).rect.width <= scroll.viewport.rect.width + 1, "Home elements stay inside the viewport.");

                    navigation.Show(AppScreen.Development);
                    foreach (var stageButton in stageButtons)
                    {
                        stageButton.onClick.Invoke();
                        LayoutRebuilder.ForceRebuildLayoutImmediate(safe);
                        LayoutRebuilder.ForceRebuildLayoutImmediate(development.GetComponent<ScrollRect>().content);
                        Canvas.ForceUpdateCanvases();
                        foreach (var text in development.GetComponentsInChildren<TMP_Text>())
                        {
                            text.ForceMeshUpdate();
                            Require(text.preferredHeight <= text.rectTransform.rect.height + 1,
                                "Development text fits: " + text.name + " at " + size + " for " + development.SelectedStage.DisplayName);
                        }
                        foreach (var button in stageButtons)
                        {
                            var rect = ((RectTransform)button.transform).rect;
                            Require(rect.width >= 44 && rect.height >= 44, "Stage selector tap targets remain usable.");
                        }
                    }
                }
                Debug.Log("JOURNEY_HOME_VALIDATION_PASSED: serialized scene, six stage selections, five data-bound sensory cards per stage, Home synchronization, tab persistence, and portrait layouts at 320/390/430 widths.");
                JourneyDashboardValidation.CleanIsolatedSave();
                SessionState.SetBool(ValidationKey, false);
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                JourneyDashboardValidation.CleanIsolatedSave();
                SessionState.SetBool(ValidationKey, false);
                EditorApplication.Exit(1);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Foundation validation failed: " + message);
        }
    }
}
