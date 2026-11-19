using System.Linq;
using JourneyHome.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JourneyHome.UI
{
    // Upgrades the existing scene in place at runtime, keeping its saved references and data.
    public sealed class ModernAppLayout : MonoBehaviour
    {
        private AppNavigation navigation;
        private InfantCarePanel babies;
        private Transform legacyTabs, legacyBack;
        private Button[] tabs;
        private InfantCareSession care;
        private RectTransform matchedLearning;
        private JourneyGameUI widgets;
        private readonly AppScreen[] destinations = { AppScreen.Dashboard, AppScreen.Home, AppScreen.Journey };

        public static ModernAppLayout Attach(AppNavigation nav, InfantCarePanel carePanel)
        {
            var existing = nav.GetComponent<ModernAppLayout>(); if (existing != null) return existing;
            var view = nav.gameObject.AddComponent<ModernAppLayout>();
            view.navigation = nav; view.babies = carePanel;
            var safe = nav.transform.Find("Safe Area");
            view.legacyTabs = safe.Find("Bottom Navigation"); view.legacyBack = safe.Find("Back to Dashboard");
            var screens = safe.Find("Screens");
            var dashboard = screens.Find("Dashboard").GetComponent<DashboardScreenView>();
            var content = dashboard.transform.Find("Viewport/Content");
            var template = content.GetComponentInChildren<Button>(true);
            var ui = new JourneyGameUI(content.GetComponentInChildren<TMP_Text>(true).font, template.GetComponent<Image>().sprite);
            var bar = ui.Row("Main navigation", safe, 6); JourneyGameUI.Height(bar, 64);
            var image = bar.gameObject.AddComponent<Image>(); image.sprite = template.GetComponent<Image>().sprite;
            image.type = Image.Type.Sliced; image.color = ForestTheme.Surface;
            var padding = bar.GetComponent<HorizontalLayoutGroup>(); padding.padding = new RectOffset(6, 6, 6, 6);
            view.tabs = new Button[3]; string[] labels = { "Overview", "Learn", "Play" };
            for (int i = 0; i < 3; i++)
            {
                int tab = i;
                view.tabs[i] = ui.Button(bar, labels[i], () => nav.Show(view.destinations[tab]), 52);
                view.tabs[i].name = "Main tab " + labels[i];
                view.tabs[i].GetComponentInChildren<TMP_Text>().fontSize = 15;
            }
            dashboard.ApplyOverview(ui, carePanel);
            var learn = screens.Find("Home/Viewport/Content");
            if (learn != null)
            {
                var title = learn.Find("Welcome"); if (title != null) title.GetComponent<TMP_Text>().text = "A little understanding";
                var brand = learn.Find("Brand"); if (brand != null) brand.GetComponent<TMP_Text>().text = "LEARN  /  AT YOUR PACE";
                view.matchedLearning = ui.Column("Learning matched to your baby", learn, true);
                view.matchedLearning.SetSiblingIndex(3);
                view.widgets = ui; view.care = nav.GetComponent<InfantCareSession>();
                if (view.care != null) view.care.Changed += view.RenderLearning;
                view.RenderLearning();
            }
            var development = screens.Find("Development/Viewport/Content");
            if (development != null)
            {
                var back = ui.Button(development, "Back to learning", () => nav.Show(AppScreen.Home), 44);
                back.transform.SetAsFirstSibling();
            }
            nav.Navigated += view.OnNavigate;
            view.OnNavigate(nav.CurrentScreen); return view;
        }

        private void OnNavigate(AppScreen screen)
        {
            legacyTabs.gameObject.SetActive(false); legacyBack.gameObject.SetActive(false);
            babies.Close();
            int selected = screen == AppScreen.Dashboard ? 0 : screen == AppScreen.Journey ? 2 : 1;
            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i].GetComponent<Image>().color = i == selected ? ForestTheme.Selected : ForestTheme.Surface;
                var text = tabs[i].GetComponentInChildren<TMP_Text>();
                text.fontStyle = i == selected ? FontStyles.Bold : FontStyles.Normal;
                text.color = i == selected ? ForestTheme.Accent : ForestTheme.Muted;
            }
        }
        private void RenderLearning()
        {
            if (matchedLearning == null) return;
            foreach (Transform child in matchedLearning.Cast<Transform>().ToArray())
            { child.gameObject.SetActive(false); child.SetParent(null, false); Destroy(child.gameObject); }
            widgets.Text(matchedLearning, "Learning for today", 19, ForestTheme.Accent);
            var baby = care == null ? null : care.Database.Selected;
            if (baby == null)
            { widgets.Text(matchedLearning, "Add a baby in Overview to find topics matched to their recorded age and support.", 14); return; }
            var matches = care.Content.Where(item => item.Matches(baby)).ToArray();
            if (matches.Length == 0) widgets.Text(matchedLearning, "No matching topics yet. You can explore the developmental stages below.", 14);
            foreach (var item in matches)
            {
                var entry = widgets.Column("Learning topic", matchedLearning);
                var details = widgets.Column("Topic details", entry);
                widgets.Text(details, (item.published ? "" : "Demo draft · ") + item.body, 15);
                if (!string.IsNullOrWhiteSpace(item.sourceNote)) widgets.Text(details, item.sourceNote, 12, ForestTheme.Muted);
                details.gameObject.SetActive(false);
                var open = widgets.Button(entry, item.title, () => details.gameObject.SetActive(!details.gameObject.activeSelf), 64);
                open.transform.SetAsFirstSibling(); open.GetComponentInChildren<TMP_Text>().fontSize = 15;
            }
        }
        private void OnDestroy()
        {
            if (navigation != null) navigation.Navigated -= OnNavigate;
            if (care != null) care.Changed -= RenderLearning;
        }
    }
}
