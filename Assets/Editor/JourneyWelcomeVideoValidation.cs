using System;
using System.Linq;
using JourneyHome.Managers;
using JourneyHome.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace JourneyHome.Editor
{
    // Uses a real graphics device to check decoding, rendering, and the end-of-video route.
    [InitializeOnLoad]
    public static class JourneyWelcomeVideoValidation
    {
        private const string ValidationKey = "JourneyHome.BatchWelcomeVideoValidation";
        private static AppNavigation navigation;
        private static JourneySession session;
        private static int stars;
        private static int world;
        private static double started;
        private static bool sawFrames;
        private static bool celebrating;
        private static double expectedDuration;
        private static bool reloadLocked;

        static JourneyWelcomeVideoValidation()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        public static void ValidateExistingScene()
        {
            try
            {
                EditorSceneManager.OpenScene(JourneyHomeFoundationBuilder.ScenePath);
                JourneyDashboardValidation.PrepareIsolatedSave();
                SessionState.SetBool(ValidationKey, true);
                EditorApplication.EnterPlaymode();
            }
            catch (Exception exception) { Fail(exception); }
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (!Application.isBatchMode || !SessionState.GetBool(ValidationKey, false) ||
                state != PlayModeStateChange.EnteredPlayMode) return;
            EditorApplication.delayCall += Begin;
        }

        private static void Begin()
        {
            try
            {
                // Package define changes can otherwise reload the domain mid-playback and lose the update callback.
                EditorApplication.LockReloadAssemblies();
                reloadLocked = true;
                navigation = UnityEngine.Object.FindAnyObjectByType<AppNavigation>();
                JourneyDashboardValidation.ValidateFlow(navigation);
                session = navigation.GetComponent<JourneySession>();
                stars = session.Progress.Stars;
                world = session.Progress.currentWorld;
                navigation.Show(AppScreen.Dashboard);
                var dashboard = navigation.GetComponentInChildren<DashboardScreenView>();
                var preferences = dashboard.transform.Find("Viewport/Content/Learning preferences");
                if (preferences != null) preferences.GetComponent<Button>().onClick.Invoke();
                var week = dashboard.GetComponentsInChildren<TMP_InputField>(true).First(input => input.name == "Developmental Week");
                var button = FindSave(dashboard);
                foreach (string invalid in new[] { "", "22", "53", "abc" })
                {
                    week.SetTextWithoutNotify(invalid);
                    button.onClick.Invoke();
                    Require(navigation.GetComponentInChildren<WelcomeVideoPlayer>() == null,
                        "Invalid input must not launch a video.");
                }
                week.SetTextWithoutNotify("31");
                button.onClick.Invoke();
                var welcome = navigation.GetComponentInChildren<WelcomeVideoPlayer>();
                Require(welcome != null && welcome.IsPresenting, "Saving a valid week launches the video.");
                button.onClick.Invoke();
                Require(navigation.GetComponentsInChildren<WelcomeVideoPlayer>().Length == 1,
                    "Repeated clicks cannot launch overlapping videos.");
                Require(session.Progress.developmentalWeek == 31 && navigation.CurrentScreen == AppScreen.Dashboard,
                    "The week saves before playback, and the game waits for the video.");
                Require(Resources.Load<VideoClip>(WelcomeVideoPlayer.ResourcePath) != null,
                    "The supplied video is packaged as a runtime resource.");
                expectedDuration = Resources.Load<VideoClip>(WelcomeVideoPlayer.ResourcePath).length;
                started = EditorApplication.timeSinceStartup;
                sawFrames = false;
                celebrating = false;
                EditorApplication.update += CheckPlayback;
            }
            catch (Exception exception) { Fail(exception); }
        }

        private static void CheckPlayback()
        {
            try
            {
                Require(EditorApplication.timeSinceStartup - started < 35, "Video finishes within the timeout.");
                var welcome = navigation.GetComponentInChildren<JourneyVideoPlayer>();
                if (welcome != null)
                {
                    var player = welcome.GetComponent<VideoPlayer>();
                    if (player != null && player.isPrepared && player.frame > 2)
                    {
                        var image = welcome.GetComponentInChildren<RawImage>();
                        Require(image != null && image.enabled && image.texture != null && image.texture.width > 0,
                            "Decoded frames are bound to the visible video image.");
                        var aspect = image.GetComponent<AspectRatioFitter>();
                        Require(Mathf.Abs(aspect.aspectRatio - (float)player.width / player.height) < 0.01f,
                            "Video keeps its original aspect ratio.");
                        if (!sawFrames)
                            Debug.Log((celebrating ? "STAR_ANIMATION_DECODING: " : "WELCOME_VIDEO_DECODING: ") +
                                player.width + "x" + player.height + ", " + player.length + " seconds.");
                        sawFrames = true;
                    }
                    return;
                }
                Require(sawFrames, "The video displayed advancing frames before finishing.");
                double elapsed = EditorApplication.timeSinceStartup - started;
                Require(elapsed >= expectedDuration - 0.25 && elapsed <= expectedDuration + 5,
                    "Playback finishes naturally after the complete animation.");
                if (celebrating)
                {
                    Require(navigation.CurrentScreen == AppScreen.Journey && session.Progress.currentWorld == 0 &&
                        session.Progress.Stars == 1, "Celebration returns to the same challenge with its star preserved.");
                    var journey = navigation.GetComponentInChildren<JourneyScreenView>();
                    journey.Answer(JourneyHome.Data.JourneyWorld.All[0].Answer);
                    Require(navigation.GetComponentInChildren<StarCelebrationPlayer>() == null,
                        "An already-earned star cannot replay the completed animation.");
                    Debug.Log("JOURNEY_STAR_ANIMATION_VALIDATION_PASSED: supplied GIF conversion, real decoded frames, full playback, return to game, saved star, and no replay.");
                    Finish(0);
                    return;
                }
                Require(navigation.CurrentScreen == AppScreen.Journey, "Natural video completion opens the game.");
                Require(session.Progress.Stars == stars && session.Progress.currentWorld == world,
                    "Playing the intro preserves existing game progress.");

                // A later explicit save can replay the welcome; Skip uses the same completion route.
                navigation.Show(AppScreen.Dashboard);
                var dashboard = navigation.GetComponentInChildren<DashboardScreenView>();
                FindSave(dashboard).onClick.Invoke();
                welcome = navigation.GetComponentInChildren<WelcomeVideoPlayer>();
                Require(welcome != null, "Explicitly saving the week can replay the welcome.");
                welcome.transform.Find("Safe Area/Skip Video").GetComponent<Button>().onClick.Invoke();
                Require(!welcome.IsPresenting && navigation.CurrentScreen == AppScreen.Journey,
                    "Skip stops playback and immediately opens the game.");
                Debug.Log("JOURNEY_WELCOME_VIDEO_VALIDATION_PASSED: invalid input, valid save, duplicate clicks, real decoded frames, aspect ratio, natural completion, skip, unchanged-week routes, and preserved progress.");
                BeginStarPlayback();
            }
            catch (Exception exception) { Fail(exception); }
        }

        private static void BeginStarPlayback()
        {
            // Reset only the isolated validation profile to exercise a newly earned star.
            session.Progress.completedWorlds = 0;
            session.Progress.currentWorld = 0;
            session.Commit();
            var clip = Resources.Load<VideoClip>(StarCelebrationPlayer.ResourcePath);
            Require(clip != null && clip.width == 720 && clip.height == 1280 && Math.Abs(clip.length - 4.42) < 0.05,
                "The converted animation preserves the supplied GIF's size and frame timing.");
            var journey = navigation.GetComponentInChildren<JourneyScreenView>();
            journey.Answer(JourneyHome.Data.JourneyWorld.All[0].Answer);
            Require(navigation.GetComponentInChildren<StarCelebrationPlayer>() != null && session.Progress.Stars == 1,
                "A newly saved star starts the celebration.");
            expectedDuration = clip.length;
            started = EditorApplication.timeSinceStartup;
            sawFrames = false;
            celebrating = true;
        }

        private static Button FindSave(DashboardScreenView dashboard)
        {
            foreach (var button in dashboard.GetComponentsInChildren<Button>())
                if (button.name == "Save my baby's week") return button;
            throw new InvalidOperationException("Missing week save button.");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Welcome video validation failed: " + message);
        }

        private static void Fail(Exception exception)
        {
            Debug.LogException(exception);
            Finish(1);
        }

        private static void Finish(int code)
        {
            EditorApplication.update -= CheckPlayback;
            SessionState.SetBool(ValidationKey, false);
            JourneyDashboardValidation.CleanIsolatedSave();
            if (reloadLocked)
            {
                reloadLocked = false;
                EditorApplication.UnlockReloadAssemblies();
            }
            EditorApplication.Exit(code);
        }
    }
}
