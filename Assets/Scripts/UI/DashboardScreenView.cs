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
        private InfantCareSession care;
        private TMP_Text babySummary, babySource;
        private bool overview;

        internal void ApplyOverview(JourneyGameUI ui, InfantCarePanel babyPanel)
        {
            if (overview) return;
            overview = true; care = navigation.GetComponent<InfantCareSession>();
            var content = greeting.transform.parent;
            var weekCard = weekInput.transform.parent;
            var openBaby = content.Find("Open My Baby");
            foreach (Transform child in content) child.gameObject.SetActive(false);
            var header = ui.Column("Overview greeting", content);
            ui.Text(header, "JOURNEY HOME", 12, ForestTheme.Accent);
            greeting.transform.SetParent(header, false); greeting.gameObject.SetActive(true); greeting.fontSize = 29;
            summary.transform.SetParent(header, false); summary.gameObject.SetActive(true); summary.fontSize = 16;
            var baby = ui.Column("Baby overview", content, true);
            ui.Text(baby, "Your baby, today", 19, ForestTheme.Accent);
            babySummary = ui.Text(baby, "", 17);
            babySource = ui.Text(baby, "", 12, ForestTheme.Muted);
            if (openBaby != null)
            {
                openBaby.SetParent(baby, false); openBaby.gameObject.SetActive(true);
                openBaby.GetComponentInChildren<TMP_Text>().text = "View baby updates";
            }
            else ui.Button(baby, "View baby updates", babyPanel.Open);
            ui.Text(content, "A moment for you", 20, ForestTheme.Accent);
            var actions = ui.Row("Learn and Play", content);
            foreach (var button in new[] { education, journey })
            {
                button.transform.SetParent(actions, false); button.gameObject.SetActive(true);
                var size = button.GetComponent<LayoutElement>(); size.minHeight = size.preferredHeight = 92;
                size.minWidth = size.preferredWidth = 0; size.flexibleWidth = 1;
                var text = button.GetComponentInChildren<TMP_Text>(); text.fontSize = 16;
                text.margin = new Vector4(10, 0, 10, 0);
            }
            education.GetComponentInChildren<TMP_Text>().text = "Learn\nExplore your baby's stage";
            journey.GetComponentInChildren<TMP_Text>().text = "Play\nA quiet little adventure";
            ForestTheme.MakePrimary(education);
            journeySummary.transform.SetParent(content, false); journeySummary.transform.SetAsLastSibling(); journeySummary.gameObject.SetActive(true);
            journeySummary.fontSize = 13; journeySummary.color = ForestTheme.Muted;
            ui.Button(content, "Learning preferences", () => weekCard.gameObject.SetActive(!weekCard.gameObject.activeSelf), 44);
            weekCard.SetParent(content, false);
            weekCard.SetAsLastSibling();
            var heading = weekCard.Find("Heading"); if (heading != null) heading.GetComponent<TMP_Text>().text = "Your learning week";
            var body = weekCard.Find("Body"); if (body != null) body.GetComponent<TMP_Text>().text = "Choose a developmental week for stage suggestions. Use the week your care team uses.";
            saveWeek.GetComponentInChildren<TMP_Text>().text = "Save week and open Play";
            var column = content.GetComponent<VerticalLayoutGroup>(); column.spacing = 16;
            if (isActiveAndEnabled && care != null) care.Changed += Render;
            Render();
        }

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
            if (care != null) care.Changed += Render;
            weekInput.SetTextWithoutNotify(session.Progress.HasWeek ? session.Progress.developmentalWeek.ToString() : "");
            feedback.text = "You can explore first and add your baby's week later.";
            Render();
        }

        private void OnDisable()
        {
            if (session != null) session.Changed -= Render;
            if (care != null) care.Changed -= Render;
        }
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
            journeySummary.text = "Forest path: " + (session.Progress.boardPosition + 1) +
                " / 30 · " + session.Progress.Stars + " of 6 learning stars\nBridges, winding trails, and a quiet puzzle clearing await.";
            if (!overview) return;
            greeting.text = "One moment at a time";
            summary.text = "Your baby's updates, a little learning, and room to pause.";
            var selected = care == null ? null : care.Database.Selected;
            babySummary.text = selected == null ? "Your family's space starts here.\nAdd a baby to keep updates together." :
                selected.profile.nickname + (selected.profile.developmentalWeek == 0 ? " · Week not entered" : " · " + selected.profile.developmentalWeek + " weeks") +
                "\nBreathing: " + JourneyHome.Data.CareStates.Label(selected.CurrentState("breathing")) +
                "\nFeeding: " + JourneyHome.Data.CareStates.Label(selected.CurrentState("feeding"));
            babySource.text = care != null && care.IsCloud ? "Online profile · Parent-reported updates" : "Fictional demo · Saved on this device";
            journeySummary.text = session.Progress.Stars + " / 6 learning keepsakes · Pick up where you left off.";
        }
    }
}
