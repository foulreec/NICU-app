using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace JourneyHome.Managers
{
    public enum AppScreen { Home, Development, Connect, Learn, Calm }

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
        [SerializeField] private Color selectedColor = new Color(0.79f, 0.88f, 0.84f);
        [SerializeField] private Color idleColor = new Color(0.97f, 0.97f, 0.94f);

        public AppScreen CurrentScreen { get; private set; }

        public void Configure(ScreenBinding[] bindings, Button learnMore)
        {
            screens = bindings;
            learnMoreButton = learnMore;
            Show(AppScreen.Home);
        }

        private void Awake()
        {
            foreach (var binding in screens)
            {
                var destination = binding.screen;
                binding.click = () => Show(destination);
                binding.button.onClick.AddListener(binding.click);
            }
            if (learnMoreButton != null) learnMoreButton.onClick.AddListener(OpenDevelopment);
            Show(AppScreen.Home);
        }

        private void OnDestroy()
        {
            foreach (var binding in screens)
                if (binding.button != null && binding.click != null)
                    binding.button.onClick.RemoveListener(binding.click);
            if (learnMoreButton != null) learnMoreButton.onClick.RemoveListener(OpenDevelopment);
        }

        private void OpenDevelopment() => Show(AppScreen.Development);

        public void Show(AppScreen destination)
        {
            CurrentScreen = destination;
            foreach (var binding in screens)
            {
                bool selected = binding.screen == destination;
                binding.panel.SetActive(selected);
                ((Image)binding.button.targetGraphic).color = selected ? selectedColor : idleColor;
                binding.label.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
            }
        }
    }
}
