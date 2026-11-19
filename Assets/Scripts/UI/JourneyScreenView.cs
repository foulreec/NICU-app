using JourneyHome.Data;
using JourneyHome.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace JourneyHome.UI
{
    public sealed class JourneyScreenView : MonoBehaviour
    {
        [SerializeField] private JourneySession session;
        [SerializeField] private AppNavigation navigation;
        [SerializeField] private TMP_Text lantern;
        [SerializeField] private TMP_Text weather;
        [SerializeField] private TMP_Text mission;
        [SerializeField] private TMP_Text feedback;
        [SerializeField] private TMP_Text keepsakes;
        [SerializeField] private TMP_Text reflectionStatus;
        [SerializeField] private InfoCardView story;
        [SerializeField] private InfoCardView challenge;
        [SerializeField] private Button[] worldButtons;
        [SerializeField] private Button[] weatherButtons;
        [SerializeField] private Button[] answers;
        [SerializeField] private Button next;
        [SerializeField] private Button exploreStage;
        [SerializeField] private Button saveReflection;
        [SerializeField] private TMP_InputField reflection;
        [SerializeField] private JourneyMapGraphic map;
        private UnityAction[] worldClicks;
        private UnityAction[] weatherClicks;
        private UnityAction[] answerClicks;
        public int CurrentWorld => session.Progress.currentWorld;

        public void Configure(JourneySession state, AppNavigation nav, TMP_Text light, TMP_Text sky,
            TMP_Text dailyMission, TMP_Text response, TMP_Text badges, TMP_Text reflectionMessage,
            InfoCardView narrative, InfoCardView question, Button[] worlds, Button[] skies, Button[] options,
            Button continueButton, Button learnStage, Button save, TMP_InputField journal, JourneyMapGraphic route)
        {
            session = state; navigation = nav; lantern = light; weather = sky; mission = dailyMission;
            feedback = response; keepsakes = badges; reflectionStatus = reflectionMessage; story = narrative;
            challenge = question; worldButtons = worlds; weatherButtons = skies; answers = options;
            next = continueButton; exploreStage = learnStage; saveReflection = save; reflection = journal; map = route;
        }

        private void Awake()
        {
            worldClicks = new UnityAction[worldButtons.Length];
            for (int i = 0; i < worldButtons.Length; i++)
            {
                int world = i;
                worldClicks[i] = () => SelectWorld(world);
                worldButtons[i].onClick.AddListener(worldClicks[i]);
            }
            string[] skies = { "Sunny moments", "Foggy feelings", "A resting day" };
            weatherClicks = new UnityAction[weatherButtons.Length];
            for (int i = 0; i < weatherButtons.Length; i++)
            {
                string sky = skies[i];
                weatherClicks[i] = () => SetWeather(sky);
                weatherButtons[i].onClick.AddListener(weatherClicks[i]);
            }
            answerClicks = new UnityAction[answers.Length];
            for (int i = 0; i < answers.Length; i++)
            {
                int answer = i;
                answerClicks[i] = () => Answer(answer);
                answers[i].onClick.AddListener(answerClicks[i]);
            }
            next.onClick.AddListener(Continue);
            exploreStage.onClick.AddListener(ExploreStage);
            saveReflection.onClick.AddListener(SaveReflection);
            reflection.onValueChanged.AddListener(CacheReflection);
        }

        private void OnEnable()
        {
            if (session == null) return;
            JourneyBoardPanel.Attach(this, session);
            JourneyWorkspace.Attach(this);
            session.Changed += Render;
            reflection.SetTextWithoutNotify(session.Progress.reflection);
            reflectionStatus.text = "Optional. Your note stays on this device.";
            feedback.text = "Take a tiny learning step whenever you feel ready.";
            Render();
        }

        private void OnDisable()
        {
            if (session == null) return;
            session.Changed -= Render;
            // Keep an unfinished reflection when switching modes or pausing the app.
            session.Progress.reflection = reflection.text;
            session.Commit();
        }

        private void OnDestroy()
        {
            for (int i = 0; worldClicks != null && i < worldClicks.Length; i++)
                worldButtons[i].onClick.RemoveListener(worldClicks[i]);
            for (int i = 0; weatherClicks != null && i < weatherClicks.Length; i++)
                weatherButtons[i].onClick.RemoveListener(weatherClicks[i]);
            for (int i = 0; answerClicks != null && i < answerClicks.Length; i++)
                answers[i].onClick.RemoveListener(answerClicks[i]);
            next.onClick.RemoveListener(Continue);
            exploreStage.onClick.RemoveListener(ExploreStage);
            saveReflection.onClick.RemoveListener(SaveReflection);
            reflection.onValueChanged.RemoveListener(CacheReflection);
        }

        public void SelectWorld(int world)
        {
            if (!session.Progress.IsUnlocked(world)) return;
            session.Progress.currentWorld = world;
            feedback.text = session.Progress.IsComplete(world) ? "You can revisit this learning moment anytime." :
                "There is no timer. Choose the answer that feels helpful.";
            session.Commit();
        }

        public void Answer(int answer)
        {
            var world = JourneyWorld.All[CurrentWorld];
            if (answer != world.Answer)
            {
                feedback.text = world.Explanation + "\nYou can try again. Your lantern keeps its light.";
                return;
            }
            bool earned = session.Progress.Complete(CurrentWorld);
            feedback.text = world.Explanation + (earned ? "\nA learning star for your lantern!" : "\nThis star is already in your lantern.");
            session.Commit();
            if (earned) StarCelebrationPlayer.Show(navigation.GetComponent<Canvas>());
        }

        public void SetWeather(string sky)
        {
            session.Progress.weather = sky;
            session.Commit();
        }

        private void Continue()
        {
            if (session.Progress.IsComplete(CurrentWorld) && CurrentWorld < JourneyWorld.All.Length - 1)
                SelectWorld(CurrentWorld + 1);
            else if (session.Progress.Stars == JourneyWorld.All.Length) navigation.Show(AppScreen.Dashboard);
        }

        private void ExploreStage()
        {
            session.ApplyStage();
            navigation.Show(AppScreen.Development);
        }

        private void CacheReflection(string note) => session.Progress.reflection = note;
        private void OnApplicationPause(bool paused) { if (paused) session.Commit(); }
        private void OnApplicationQuit() => session.Commit();
        private void SaveReflection()
        {
            session.Progress.reflection = reflection.text;
            session.Commit();
            reflectionStatus.text = "Saved on this device. Every small moment can matter.";
        }

        private void Render()
        {
            var progress = session.Progress;
            var current = JourneyWorld.All[CurrentWorld];
            lantern.text = "JOURNEY LANTERN  |  " + progress.Stars + " / 6 learning stars";
            weather.text = progress.weather + (progress.weather == "Foggy feelings" || progress.weather == "A resting day" ?
                "\nThere is room to pause. Your stars stay with you." : "\nEvery tiny step matters. Go at your own pace.");
            story.Bind(current.Name, current.Story);
            challenge.Bind(current.Activity, current.Question);
            var stage = session.PersonalizedStage;
            mission.text = stage == null ? "A tiny mission: explore a developmental stage, or ask your nurse which week fits your baby." :
                "A tiny mission for " + stage.DisplayName + ":\n" + stage.DailyTip;
            for (int i = 0; i < worldButtons.Length; i++)
            {
                bool selected = i == CurrentWorld;
                var label = worldButtons[i].GetComponentInChildren<TMP_Text>();
                label.text = (progress.IsComplete(i) ? "[Star] " : progress.IsUnlocked(i) ? "" : "[Locked] ") + JourneyWorld.All[i].Name;
                label.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
                worldButtons[i].interactable = progress.IsUnlocked(i);
                ((Image)worldButtons[i].targetGraphic).color = selected ? ForestTheme.Selected : ForestTheme.Surface;
            }
            for (int i = 0; i < answers.Length; i++) answers[i].GetComponentInChildren<TMP_Text>().text = current.Choices[i];
            for (int i = 0; i < weatherButtons.Length; i++)
                ((Image)weatherButtons[i].targetGraphic).color = weatherButtons[i].GetComponentInChildren<TMP_Text>().text == progress.weather ?
                    ForestTheme.Selected : ForestTheme.Surface;
            next.interactable = progress.IsComplete(CurrentWorld);
            next.GetComponentInChildren<TMP_Text>().text = CurrentWorld == JourneyWorld.All.Length - 1 ? "Return to dashboard" : "Continue the journey";
            string badges = "";
            for (int i = 0; i < JourneyWorld.All.Length; i++)
                if (progress.IsComplete(i)) badges += (badges.Length > 0 ? "\n" : "") + JourneyWorld.All[i].Badge;
            keepsakes.text = badges.Length == 0 ? "Your first keepsake will appear after a learning moment." : badges;
            if (progress.Stars == JourneyWorld.All.Length)
                keepsakes.text += "\n\nYour learning journey is complete. Your care team guides the next steps toward home.";
            map.SetProgress(CurrentWorld, progress.completedWorlds);
        }
    }
}
