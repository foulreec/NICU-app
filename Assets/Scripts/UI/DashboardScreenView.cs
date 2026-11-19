using JourneyHome.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JourneyHome.UI
{
    public sealed class DashboardScreenView : MonoBehaviour
    {
        [SerializeField] private JourneySession session;
        [SerializeField] private AppNavigation navigation;
        [SerializeField] private TMP_Text greeting;
        [SerializeField] private TMP_Text summary;
        [SerializeField] private TMP_Text feedback;
        [SerializeField] private TMP_Text journeySummary;
        [SerializeField] private TMP_InputField weekInput;
        [SerializeField] private Button saveWeek;
        [SerializeField] private Button education;
        [SerializeField] private Button journey;

        public void Configure(JourneySession state, AppNavigation nav, TMP_Text welcome, TMP_Text stage,
            TMP_Text message, TMP_Text progress, TMP_InputField week, Button save, Button learn, Button play)
        {
            session = state; navigation = nav; greeting = welcome; summary = stage; feedback = message;
            journeySummary = progress; weekInput = week; saveWeek = save; education = learn; journey = play;
        }

        private void Awake()
        {
            saveWeek.onClick.AddListener(SaveWeek);
            education.onClick.AddListener(OpenEducation);
            journey.onClick.AddListener(OpenJourney);
        }

        private void OnEnable()
        {
            if (session == null) return;
            session.Changed += Render;
            weekInput.SetTextWithoutNotify(session.Progress.HasWeek ? session.Progress.developmentalWeek.ToString() : "");
            feedback.text = "You can explore first and add your baby's week later.";
            Render();
        }

        private void OnDisable() { if (session != null) session.Changed -= Render; }
        private void OnDestroy()
        {
            saveWeek.onClick.RemoveListener(SaveWeek);
            education.onClick.RemoveListener(OpenEducation);
            journey.onClick.RemoveListener(OpenJourney);
        }

        public bool TrySaveWeek()
        {
            if (!int.TryParse(weekInput.text.Trim(), out int week) || !session.SetWeek(week))
            {
                feedback.text = "Enter a whole week from 23 to 52. Ask your nurse for your baby's current developmental week if you are unsure.";
                return false;
            }
            feedback.text = "Saved on this device. Your learning suggestions now match this week.";
            return true;
        }

        private void SaveWeek()
        {
            if (TrySaveWeek()) PlayWelcome(AppScreen.Journey);
        }
        private void OpenEducation() => Open(AppScreen.Home);
        private void OpenJourney() => Open(AppScreen.Journey);
        private void Open(AppScreen screen)
        {
            bool weekChanged = int.TryParse(weekInput.text.Trim(), out int week) &&
                week != session.Progress.developmentalWeek;
            if (!string.IsNullOrWhiteSpace(weekInput.text) && !TrySaveWeek()) return;
            session.ApplyStage();
            if (weekChanged) PlayWelcome(screen);
            else navigation.Show(screen);
        }

        private void PlayWelcome(AppScreen destination)
        {
            weekInput.DeactivateInputField();
            WelcomeVideoPlayer.Show(navigation.GetComponent<Canvas>(), () => navigation.Show(destination));
        }

        private void Render()
        {
            greeting.text = session.Progress.HasWeek ? "Welcome back" : "Welcome to your journey";
            var stage = session.PersonalizedStage;
            summary.text = stage == null ? "A little support, at your own pace." :
                "Your baby: " + session.Progress.developmentalWeek + " weeks\nSuggested learning: " + stage.DisplayName;
            journeySummary.text = session.Progress.Stars == 0 ?
                "Your Journey Lantern is ready. Begin at Welcome Harbor." :
                session.Progress.Stars + " of 6 learning stars collected. Your lantern is waiting for you.";
        }
    }
}
