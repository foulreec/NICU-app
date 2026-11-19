using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using JourneyHome.Managers;
using JourneyHome.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace JourneyHome.Editor
{
    [InitializeOnLoad]
    public static class ModernLayoutValidation
    {
        private const string Flag = "JourneyHome.ModernLayoutValidation";
        static ModernLayoutValidation() { EditorApplication.playModeStateChanged += OnPlayMode; }
        public static void ValidateExistingScene()
        {
            EditorSceneManager.OpenScene(JourneyHomeFoundationBuilder.ScenePath);
            JourneyDashboardValidation.PrepareIsolatedSave();
            SessionState.SetBool(Flag, true); EditorApplication.EnterPlaymode();
        }
        private static void OnPlayMode(PlayModeStateChange state)
        {
            if (Application.isBatchMode && SessionState.GetBool(Flag, false) && state == PlayModeStateChange.EnteredPlayMode)
                EditorApplication.delayCall += Validate;
        }
        private static async void Validate()
        {
            try
            {
                var nav = UnityEngine.Object.FindAnyObjectByType<AppNavigation>();
                var care = nav.GetComponent<InfantCareSession>();
                care.Initialize(Path.Combine(Application.dataPath, "../Temp/LayoutDemo-" + Guid.NewGuid().ToString("N") + ".json"));
                Require(nav.GetComponent<ModernAppLayout>() != null, "The saved scene receives the new shell automatically.");
                JourneyDashboardValidation.ValidateFlow(nav);
                JourneyBoardValidation.ValidateRules(); JourneyBoardValidation.ValidatePuzzles();
                var safe = (RectTransform)nav.transform.Find("Safe Area");
                var workspace = nav.GetComponentInChildren<JourneyWorkspace>(true);
                var panel = nav.GetComponentInChildren<InfantCarePanel>(true);
                foreach (var screen in new[] { AppScreen.Dashboard, AppScreen.Home, AppScreen.Development, AppScreen.Journey })
                {
                    nav.Show(screen);
                    Require(safe.Find("Main navigation").gameObject.activeInHierarchy &&
                        !safe.Find("Bottom Navigation").gameObject.activeSelf && !safe.Find("Back to Dashboard").gameObject.activeSelf,
                        "One main navigation remains visible across all destinations.");
                }
                Require(await care.AddInfant("Little traveler", 30), "A fictional baby can be added.");
                Require(await care.Record("breathing", "cpap") && await care.Record("feeding", "tube"), "Independent observations save.");
                nav.Show(AppScreen.Dashboard);
                Require(nav.GetComponentsInChildren<TMP_Text>().Any(text => text.text.Contains("CPAP support") && text.text.Contains("Tube feeding")),
                    "Overview reflects the selected baby's actual recorded statuses.");
                panel.Open(); panel.ShowTab(0);
                Require(panel.GetComponentsInChildren<VerticalLayoutGroup>().Any(group => group.name == "Breathing") &&
                    !panel.GetComponentsInChildren<TMP_InputField>().Any(input => input.name == "New Baby Nickname"),
                    "Observation forms are separated from profile creation.");
                nav.Show(AppScreen.Home);
                Require(!panel.gameObject.activeSelf, "Main navigation closes the baby overlay.");
                nav.Show(AppScreen.Journey);
                for (int section = 0; section < 4; section++)
                {
                    workspace.Show(section);
                    Require(workspace.Selected == section, "Each play section can be selected.");
                    Require(nav.GetComponentInChildren<JourneyBoardPanel>() != null == (section == 0), "The board appears only in Path.");
                }
                foreach (var size in new[] { new Vector2(320, 568), new Vector2(390, 844), new Vector2(430, 932) })
                {
                    safe.GetComponent<SafeAreaLayout>().enabled = false;
                    safe.anchorMin = safe.anchorMax = new Vector2(0.5f, 0.5f); safe.sizeDelta = size;
                    foreach (var screen in new[] { AppScreen.Dashboard, AppScreen.Home, AppScreen.Development, AppScreen.Journey })
                    {
                        nav.Show(screen);
                        if (screen == AppScreen.Journey)
                            for (int section = 0; section < 4; section++)
                            { workspace.Show(section); await CheckVisible(nav, safe, size); }
                        else await CheckVisible(nav, safe, size);
                    }
                    panel.Open();
                    for (int section = 0; section < 4; section++) { panel.ShowTab(section); await CheckVisible(nav, safe, size); }
                    panel.Close();
                }
                if (Environment.GetCommandLineArgs().Contains("-modernLayoutPreview")) await Capture(nav, panel, workspace);
                SessionState.SetBool(Flag, false); JourneyDashboardValidation.CleanIsolatedSave();
                Debug.Log("JOURNEY_MODERN_LAYOUT_VALIDATION_PASSED"); EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error); SessionState.SetBool(Flag, false);
                JourneyDashboardValidation.CleanIsolatedSave(); EditorApplication.Exit(1);
            }
        }
        private static async Task CheckVisible(AppNavigation nav, RectTransform safe, Vector2 size)
        {
            for (int pass = 0; pass < 3; pass++)
            { Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate(safe); await Task.Yield(); }
            foreach (var button in nav.GetComponentsInChildren<Button>())
            {
                var rect = ((RectTransform)button.transform).rect;
                Require(rect.width >= 44 && rect.height >= 44, "Touch target at " + size + ": " + button.name + " " + rect.size);
            }
            foreach (var text in nav.GetComponentsInChildren<TMP_Text>())
            {
                if (text.GetComponentInParent<TMP_InputField>() != null) continue;
                text.ForceMeshUpdate(); Require(!text.isTextOverflowing, "Text fits at " + size + ": " + text.text +
                    " rect " + text.rectTransform.rect.size + " preferred " + text.GetPreferredValues());
            }
        }
        private static async Task Capture(AppNavigation nav, InfantCarePanel babies, JourneyWorkspace workspace)
        {
            var safe = (RectTransform)nav.transform.Find("Safe Area"); safe.sizeDelta = new Vector2(390, 844);
            var canvas = nav.GetComponent<Canvas>();
            var camera = new GameObject("Layout Preview Camera").AddComponent<Camera>();
            camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = ForestTheme.Background; camera.transform.position = new Vector3(0, 0, -10);
            var texture = new RenderTexture(390, 844, 24); camera.targetTexture = texture;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            var result = new Texture2D(1950, 844, TextureFormat.RGB24, false);
            for (int page = 0; page < 5; page++)
            {
                nav.Show(page == 0 || page == 4 ? AppScreen.Dashboard : page == 1 ? AppScreen.Home : AppScreen.Journey);
                if (page == 2 || page == 3) workspace.Show(page == 2 ? 0 : 1);
                if (page == 4) { babies.Open(); babies.ShowTab(0); }
                for (int pass = 0; pass < 3; pass++)
                { Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate(safe); await Task.Yield(); }
                foreach (var scroll in nav.GetComponentsInChildren<ScrollRect>()) scroll.verticalNormalizedPosition = 1;
                foreach (var text in nav.GetComponentsInChildren<TMP_Text>()) text.ForceMeshUpdate();
                Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = texture;
                result.ReadPixels(new Rect(0, 0, 390, 844), page * 390, 0);
            }
            result.Apply(); RenderTexture.active = null;
            File.WriteAllBytes(Path.GetFullPath("../modern-layout-preview.png"), result.EncodeToPNG());
            UnityEngine.Object.Destroy(result); UnityEngine.Object.Destroy(texture); UnityEngine.Object.Destroy(camera.gameObject);
        }
        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
