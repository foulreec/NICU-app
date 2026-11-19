using System;
using JourneyHome.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace JourneyHome.Managers
{
    // Append destinations to preserve the five existing serialized tab values.
    public enum AppScreen { Home, Development, Connect, Learn, Calm, Dashboard, Journey }

    [Serializable]
    public sealed class ScreenBinding
    {
        public AppScreen screen;
        public GameObject panel;
        public Button button;
        public TMP_Text label;
        [NonSerialized] public UnityAction click;
    }

    public sealed class AppNavigation : MonoBehaviour
    {
        [SerializeField] private ScreenBinding[] screens = Array.Empty<ScreenBinding>();
        [SerializeField] private Button learnMoreButton;
        [SerializeField] private GameObject educationNavigation;
        [SerializeField] private Button dashboardButton;

        public AppScreen CurrentScreen { get; private set; }
        public event Action<AppScreen> Navigated;

        public void Configure(ScreenBinding[] bindings, Button learnMore)
        {
            screens = bindings;
            learnMoreButton = learnMore;
            Show(HasScreen(AppScreen.Dashboard) ? AppScreen.Dashboard : AppScreen.Home);
        }

        public void ConfigureDashboard(ScreenBinding dashboard, ScreenBinding journey,
            GameObject educationTabs, Button backToDashboard)
        {
            var bindings = new System.Collections.Generic.List<ScreenBinding>(screens);
            bindings.RemoveAll(binding => binding.screen == AppScreen.Dashboard || binding.screen == AppScreen.Journey);
            bindings.Add(dashboard);
            bindings.Add(journey);
            screens = bindings.ToArray();
            educationNavigation = educationTabs;
            dashboardButton = backToDashboard;
            Show(AppScreen.Dashboard);
        }

        private bool HasScreen(AppScreen screen) => Array.Exists(screens, binding => binding.screen == screen);

        private void Awake()
        {
            ForestTheme.ApplyTo(gameObject);
            foreach (var binding in screens)
            {
                var destination = binding.screen;
                binding.click = () => Show(destination);
                if (binding.button != null) binding.button.onClick.AddListener(binding.click);
            }
            if (learnMoreButton != null) learnMoreButton.onClick.AddListener(OpenDevelopment);
            if (dashboardButton != null) dashboardButton.onClick.AddListener(OpenDashboard);
            Show(HasScreen(AppScreen.Dashboard) ? AppScreen.Dashboard : AppScreen.Home);
        }

        private void OnDestroy()
        {
            foreach (var binding in screens)
                if (binding.button != null && binding.click != null)
                    binding.button.onClick.RemoveListener(binding.click);
            if (learnMoreButton != null) learnMoreButton.onClick.RemoveListener(OpenDevelopment);
            if (dashboardButton != null) dashboardButton.onClick.RemoveListener(OpenDashboard);
        }

        private void OpenDevelopment() => Show(AppScreen.Development);
        private void OpenDashboard() => Show(AppScreen.Dashboard);

        public void Show(AppScreen destination)
        {
            if (!HasScreen(destination)) return;
            CurrentScreen = destination;
            if (educationNavigation != null)
                educationNavigation.SetActive(destination <= AppScreen.Calm);
            if (dashboardButton != null) dashboardButton.gameObject.SetActive(destination != AppScreen.Dashboard);
            foreach (var binding in screens)
            {
                bool selected = binding.screen == destination;
                binding.panel.SetActive(selected);
                if (binding.button != null && binding.button.targetGraphic is Image image)
                    image.color = selected ? ForestTheme.Selected : ForestTheme.Surface;
                if (binding.label != null) binding.label.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
            }
            Navigated?.Invoke(destination);
        }
    }
}
