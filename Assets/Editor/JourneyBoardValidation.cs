using System;
using System.Linq;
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
    public static class JourneyBoardValidation
    {
        private const string Flag = "JourneyHome.BoardValidation.Active";
        private const string SaveKey = "JourneyHome.Validation.Board";
        static JourneyBoardValidation() { EditorApplication.playModeStateChanged += OnPlayMode; }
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
        private static void Validate()
        {
            try
            {
                ValidateRules(); ValidatePuzzles();
                var navigation = UnityEngine.Object.FindAnyObjectByType<AppNavigation>();
                // Also exercise the existing learning-world stars, celebration, and dashboard routes.
                JourneyDashboardValidation.ValidateFlow(navigation);
                navigation.Show(AppScreen.Journey);
                var screen = navigation.GetComponentInChildren<JourneyScreenView>();
                var session = navigation.GetComponent<JourneySession>();
                screen.GetComponent<JourneyWorkspace>()?.Show(0);
                var board = screen.GetComponentInChildren<JourneyBoardPanel>(true);
                Require(board != null && JourneyBoardPanel.Attach(screen, session) == board, "Runtime attachment is idempotent.");
                Require(board.Games != null && board.Games.Flow != null, "Both puzzles are built in the saved scene.");
                int stars = session.Progress.Stars;
                board.Roll();
                Require(session.Progress.boardInterlude && session.Progress.boardTurns == 1, "A turn saves an interlude before animation.");
                navigation.Show(AppScreen.Dashboard); navigation.Show(AppScreen.Journey);
                Require(session.Progress.boardTurns == 1, "Leaving mid-animation preserves the outcome.");
                board.EndInterlude();
                Require(!session.Progress.boardInterlude && session.Progress.Stars == stars, "Skipping a puzzle keeps all earned stars.");
                CheckLayout(board, navigation);
                if (Environment.GetCommandLineArgs().Contains("-journeyBoardPreview")) CapturePreview(board, navigation);
                SessionState.SetBool(Flag, false); PlayerPrefs.DeleteKey(SaveKey); JourneyDashboardValidation.CleanIsolatedSave();
                Debug.Log("JOURNEY_BOARD_VALIDATION_PASSED"); EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error); SessionState.SetBool(Flag, false);
                PlayerPrefs.DeleteKey(SaveKey); JourneyDashboardValidation.CleanIsolatedSave(); EditorApplication.Exit(1);
            }
        }
        internal static void ValidateRules()
        {
            var p = new JourneyProgress { boardPosition = 1, completedWorlds = 7 };
            Require(JourneyBoardRules.Roll(p, 2) == 3 && p.boardPosition == 9, "A bridge moves forward.");
            p.boardPosition = 6; p.boardInterlude = false;
            Require(JourneyBoardRules.Roll(p, 2) == 8 && p.boardPosition == 4 && p.Stars == 3, "A trail moves back without losing learning stars.");
            int turns = p.boardTurns; JourneyBoardRules.Roll(p, 1);
            Require(p.boardTurns == turns, "Pending interludes cannot be rerolled.");
            p.boardPosition = 28; p.boardInterlude = false; JourneyBoardRules.Roll(p, 3);
            Require(p.boardPosition == 29 && !p.boardInterlude, "Overshooting ends at the final clearing.");
            var baby = new InfantRecord { profile = new InfantProfile { developmentalWeek = 30 } };
            var card = new NicuContent { id = "reviewed-card", version = 1, published = true, journeySteps = -3,
                journeyNote = "A winding route through today's learning topic.", minimumWeeks = 30, maximumWeeks = 31,
                breathingStates = new[] { "cpap" } };
            p.boardPosition = 2;
            Require(!JourneyBoardRules.Apply(card, baby, p), "An unmatched support state cannot move the board.");
            baby.updates.Add(new CareUpdate { id = "observation", track = "breathing", state = "cpap",
                effectiveAtUtc = "2026-01-01T00:00:00Z", recordedAtUtc = "2026-01-01T00:00:00Z" });
            card.published = false;
            Require(!JourneyBoardRules.Apply(card, baby, p), "Drafts cannot become movement cards.");
            card.published = true;
            Require(JourneyBoardRules.Apply(card, baby, p) && p.boardPosition == 0 && p.Stars == 3, "A reviewed matching card clamps at the start and retains stars.");
            p.boardInterlude = false;
            Require(!JourneyBoardRules.Apply(card, baby, p), "A card version applies only once per walk.");
            card.version = 2; card.journeySteps = 6;
            Require(!JourneyBoardRules.Apply(card, baby, p), "Out-of-range card movements are ignored.");
            card.journeySteps = 3; baby.profile.developmentalWeek = 0;
            Require(!JourneyBoardRules.Apply(card, baby, p), "Unknown ages do not match age-bounded cards.");
            p.boardPosition = 14; p.boardInterlude = true; p.boardPuzzle = 1; p.Save(SaveKey);
            var restored = JourneyProgress.Load(SaveKey);
            Require(restored.boardPosition == 14 && restored.boardInterlude && restored.boardPuzzle == 1 &&
                restored.boardCards.SequenceEqual(p.boardCards) && restored.Stars == 3, "Board and old learning saves round-trip together.");
        }
        internal static void ValidatePuzzles()
        {
            for (int variant = 0; variant < 8; variant++)
            {
                var flow = new JourneyFlowPuzzle(variant);
                Require(!flow.Touch(-1) && !flow.Touch(25), "Flow input rejects cells outside the grid.");
                int cursor = 0;
                foreach (int length in new[] { 7, 6, 6, 6 })
                    for (int i = 0; i < length; i++) Require(flow.Touch(flow.Solution[cursor++]), "A generated path accepts adjacent input.");
                Require(flow.Complete, "Flow variant " + variant + " has a complete, noncrossing solution.");
            }
            var invalid = new JourneyFlowPuzzle(0); invalid.Touch(invalid.Solution[0]);
            Require(!invalid.Touch(14), "A path cannot jump over squares.");
            var words = new JourneyCrossword();
            Require(!words.Submit(0, "wrong") && !words.Complete, "Incorrect words leave the puzzle open.");
            for (int w = 0; w < words.Words.Length; w++)
                Require(words.Submit(w, " " + words.Words[w].Answer.ToLowerInvariant() + " "), "Word input tolerates case and outer whitespace.");
            Require(words.Complete, "All crossword answers complete the puzzle.");
            foreach (var word in words.Words)
                for (int i = 0; i < word.Answer.Length; i++)
                    Require(words.Letter(word.Cell(i)) == word.Answer[i], "Every crossword intersection agrees.");
        }
        private static void CheckLayout(JourneyBoardPanel board, AppNavigation navigation)
        {
            var safe = (RectTransform)navigation.transform.Find("Safe Area");
            safe.GetComponent<SafeAreaLayout>().enabled = false; safe.anchorMin = safe.anchorMax = new Vector2(0.5f, 0.5f);
            foreach (var size in new[] { new Vector2(320, 568), new Vector2(390, 844), new Vector2(430, 932) })
            {
                safe.sizeDelta = size;
                for (int game = 0; game < 2; game++)
                {
                    board.Games.Show(game);
                    for (int pass = 0; pass < 3; pass++)
                    { Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate(safe); }
                    foreach (var button in board.GetComponentsInChildren<Button>())
                    {
                        var rect = ((RectTransform)button.transform).rect;
                        Require(rect.width >= 44 && rect.height >= 44, "Usable board/puzzle touch target at " + size + ": " + button.name + " " + rect.size);
                    }
                    foreach (var text in board.GetComponentsInChildren<TMP_Text>())
                    { text.ForceMeshUpdate(); Require(!text.isTextOverflowing, "Text fits at " + size + ": " + text.text); }
                }
            }
        }
        private static void CapturePreview(JourneyBoardPanel board, AppNavigation navigation)
        {
            var safe = (RectTransform)navigation.transform.Find("Safe Area"); safe.sizeDelta = new Vector2(390, 844);
            var canvas = navigation.GetComponent<Canvas>();
            var camera = new GameObject("Board Preview Camera").AddComponent<Camera>();
            camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = ForestTheme.Background; camera.transform.position = new Vector3(0, 0, -10);
            var texture = new RenderTexture(390, 844, 24); camera.targetTexture = texture;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            var result = new Texture2D(1170, 844, TextureFormat.RGB24, false);
            var scroll = navigation.GetComponentInChildren<JourneyScreenView>().GetComponent<ScrollRect>();
            for (int page = 0; page < 3; page++)
            {
                board.Games.Show(page == 2 ? 1 : 0);
                for (int pass = 0; pass < 3; pass++)
                { Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate(safe); }
                if (page == 0) scroll.verticalNormalizedPosition = 1;
                else
                {
                    var target = (RectTransform)board.Games.transform;
                    float top = -scroll.content.InverseTransformPoint(target.TransformPoint(new Vector3(0, target.rect.yMax, 0))).y;
                    scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01(top / (scroll.content.rect.height - scroll.viewport.rect.height));
                }
                foreach (var text in navigation.GetComponentsInChildren<TMP_Text>()) text.ForceMeshUpdate();
                Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = texture;
                result.ReadPixels(new Rect(0, 0, 390, 844), page * 390, 0);
            }
            result.Apply(); RenderTexture.active = null;
            System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath("../board-preview.png"), result.EncodeToPNG());
            UnityEngine.Object.Destroy(result); UnityEngine.Object.Destroy(texture); UnityEngine.Object.Destroy(camera.gameObject);
        }
        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
