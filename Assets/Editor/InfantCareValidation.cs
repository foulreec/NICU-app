using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using JourneyHome.Data;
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
    public static class InfantCareValidation
    {
        private const string Key = "JourneyHome.CareValidation";
        static InfantCareValidation() { EditorApplication.playModeStateChanged += OnPlayMode; }

        public static void ValidateExistingScene()
        {
            EditorSceneManager.OpenScene(JourneyHomeFoundationBuilder.ScenePath);
            JourneyDashboardValidation.PrepareIsolatedSave();
            InfantCareSetup.ExportDrafts();
            SessionState.SetBool(Key, true);
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayMode(PlayModeStateChange state)
        {
            if (Application.isBatchMode && SessionState.GetBool(Key, false) && state == PlayModeStateChange.EnteredPlayMode)
                EditorApplication.delayCall += Validate;
        }

        private static async void Validate()
        {
            try
            {
                var navigation = UnityEngine.Object.FindAnyObjectByType<AppNavigation>();
                Require(navigation != null, "Existing navigation is available.");
                // Exercise the previous dashboard, developmental, and game flows before the new feature.
                JourneyDashboardValidation.ValidateFlow(navigation);
                var panel = InfantCarePanel.Attach(navigation);
                Require(panel != null && InfantCarePanel.Attach(navigation) == panel, "Panel attachment is idempotent.");
                var session = navigation.GetComponent<InfantCareSession>();
                string path = Path.Combine(Application.dataPath, "../Temp/CareValidation-" + Guid.NewGuid().ToString("N") + ".json");
                session.Initialize(path);
                Require(await session.AddInfant("Demo A", 30), "First profile saves.");
                string first = session.Database.selectedInfantId;
                Require(await session.Record("breathing", "cpap"), "Breathing observation saves.");
                Require(await session.Record("feeding", "tube"), "Feeding observation saves independently.");
                Require(await session.Record("breathing", "room_air"), "Changed breathing support saves.");
                Require(await session.Record("breathing", "cpap"), "Support can change in either direction.");
                Require(session.Database.Selected.CurrentState("breathing") == "cpap" &&
                    session.Database.Selected.CurrentState("feeding") == "tube" && session.Database.Selected.updates.Count == 4,
                    "Current statuses stay independent and full history is retained.");
                Require(!await session.Record("feeding", "cpap"), "Cross-track states are rejected.");
                Require(!await session.AddInfant(" ", 30) && !await session.SaveProfile("Demo A", 53), "Invalid profiles are rejected.");
                Require(session.Database.Selected.updates.Count == 4, "Rejected input does not mutate saved data.");
                Require(await session.AddInfant("Demo B", 0), "Multiple babies and an unknown week are supported.");
                string second = session.Database.selectedInfantId;
                Require(session.Database.Selected.CurrentState("breathing") == "unknown", "New babies do not inherit another baby's status.");
                Require(await session.SelectInfant(first), "First baby can be reselected.");
                var loaded = new LocalCareRepository(path).Load();
                Require(loaded.infants.Count == 2 && loaded.selectedInfantId == first && loaded.Selected.updates.Count == 4,
                    "Profiles, selection, and history survive storage round-trip.");
                Require(File.Exists(path + ".bak"), "An earlier local save is retained as a backup.");

                var record = loaded.Selected;
                record.updates.Add(new CareUpdate { id = "backdated", infantId = first, track = "breathing", state = "ventilator",
                    effectiveAtUtc = "2020-01-01T00:00:00Z", recordedAtUtc = DateTimeOffset.UtcNow.AddMinutes(1).ToString("O"), recordedBy = "local-demo" });
                Require(record.CurrentState("breathing") == "cpap", "A backdated observation does not replace the current effective status.");
                var cpap = new NicuContent { breathingStates = new[] { "cpap" }, minimumWeeks = 30, maximumWeeks = 31 };
                Require(cpap.Matches(record) && !cpap.Matches(loaded.infants.Find(item => item.profile.id == second)),
                    "Content matching uses each baby's own age and independent statuses.");
                cpap.feedingStates = new[] { "oral" };
                Require(!cpap.Matches(record), "Combined eligibility conditions are all required.");
                Require(session.Content.All(item => !item.published), "Bundled examples remain drafts.");

                navigation.Show(AppScreen.Dashboard);
                ButtonNamed(navigation.transform, "View baby updates").onClick.Invoke();
                panel.ShowTab(2);
                Require(panel.gameObject.activeSelf, "Dashboard opens the new panel.");
                var newName = InputNamed(panel, "New Baby Nickname");
                var newWeek = InputNamed(panel, "New Baby Week");
                newName.SetTextWithoutNotify("Demo C"); newWeek.SetTextWithoutNotify("29");
                ButtonNamed(panel.transform, "Add baby").onClick.Invoke();
                Require(session.Database.infants.Count == 3 && session.Database.Selected.profile.nickname == "Demo C", "Profile form saves a third baby.");
                panel.ShowTab(0);
                var breathing = panel.GetComponentsInChildren<VerticalLayoutGroup>().Single(group => group.name == "Breathing");
                ButtonNamed(breathing.transform, "Choose status: Not entered / unsure").onClick.Invoke();
                ButtonNamed(breathing.transform, "CPAP support").onClick.Invoke();
                ButtonNamed(panel.transform, "Save breathing update").onClick.Invoke();
                Require(session.Database.Selected.updates.Count == 1, "The breathing form submits an observation.");
                Require(session.Database.Selected.CurrentState("breathing") == "cpap", "The status picker saves the selected support type.");
                Require(session.Database.Selected.updates[0].source == "parent_reported", "UI updates cannot claim clinician verification.");
                Require(navigation.GetComponent<JourneySession>().Progress.Stars == 6, "Care updates do not alter game learning stars.");
                CheckLayout(panel, navigation);
                ButtonNamed(panel.transform, "Back to overview").onClick.Invoke();
                Require(!panel.gameObject.activeSelf && navigation.CurrentScreen == AppScreen.Dashboard, "Closing preserves existing navigation.");

                // A damaged save must remain untouched; subsequent writes are blocked.
                string corrupt = path + ".corrupt";
                File.WriteAllText(corrupt, "{broken");
                session.Initialize(corrupt);
                Require(!session.CanWrite && !await session.AddInfant("Do not overwrite", 30) && File.ReadAllText(corrupt) == "{broken",
                    "An unreadable save cannot be silently overwritten.");
                session.Initialize(path);
                Require(await session.Refresh() && session.Database.infants.Count == 3, "Reload restores the persisted records.");
                Debug.Log("JOURNEY_CARE_DATABASE_VALIDATION_PASSED");
                SessionState.SetBool(Key, false);
                EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                SessionState.SetBool(Key, false);
                EditorApplication.Exit(1);
            }
        }

        private static void CheckLayout(InfantCarePanel panel, AppNavigation navigation)
        {
            var safe = navigation.transform.Find("Safe Area").GetComponent<RectTransform>();
            safe.GetComponent<SafeAreaLayout>().enabled = false;
            safe.anchorMin = safe.anchorMax = new Vector2(0.5f, 0.5f);
            foreach (var size in new[] { new Vector2(320, 568), new Vector2(390, 760), new Vector2(430, 850) })
            {
                safe.sizeDelta = size;
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(safe);
                foreach (var group in panel.GetComponentsInChildren<VerticalLayoutGroup>())
                    LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)group.transform);
                Canvas.ForceUpdateCanvases();
                foreach (var button in panel.GetComponentsInChildren<Button>())
                {
                    var rect = ((RectTransform)button.transform).rect;
                    Require(rect.width >= 44 && rect.height >= 44, "Care buttons retain usable touch targets at " + size);
                }
                foreach (var text in panel.GetComponentsInChildren<TMP_Text>())
                {
                    text.ForceMeshUpdate();
                    Require(!text.isTextOverflowing, "Care text fits at " + size + ": " + text.text);
                }
            }
        }

        private static TMP_InputField InputNamed(InfantCarePanel panel, string name) =>
            panel.GetComponentsInChildren<TMP_InputField>().Single(input => input.name == name);
        private static Button ButtonNamed(Transform parent, string label) => parent.GetComponentsInChildren<Button>(true)
            .Single(button => button.GetComponentInChildren<TMP_Text>(true).text == label);
        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException("Care validation failed: " + message); }
    }
}
