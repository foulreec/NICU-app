using System;
using JourneyHome.Data;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace JourneyHome.UI
{
    [Serializable]
    public sealed class StageOption
    {
        public DevelopmentStage stage;
        public Button button;
        public TMP_Text label;
        [NonSerialized] public UnityAction click;
    }

    [Serializable]
    public sealed class SensoryCardBinding
    {
        public SensoryCategory category;
        public InfoCardView card;
    }

    public sealed class DevelopmentScreenView : MonoBehaviour
    {
        [SerializeField] private StageOption[] stageOptions = Array.Empty<StageOption>();
        [SerializeField] private SensoryCardBinding[] sensoryCards = Array.Empty<SensoryCardBinding>();
        [SerializeField] private HomeScreenView home;
        [SerializeField] private TMP_Text stageLabel;
        [SerializeField] private TMP_Text contentStatus;
        [SerializeField] private TMP_Text careTeamGuidance;
        [SerializeField] private TMP_Text sourceNote;
        [SerializeField] private ScrollRect scrollRect;

        public DevelopmentStage SelectedStage { get; private set; }

        public void Configure(StageOption[] options, SensoryCardBinding[] cards, HomeScreenView homeView,
            TMP_Text title, TMP_Text status, TMP_Text guidance, TMP_Text source, ScrollRect scroll)
        {
            stageOptions = options;
            sensoryCards = cards;
            home = homeView;
            stageLabel = title;
            contentStatus = status;
            careTeamGuidance = guidance;
            sourceNote = source;
            scrollRect = scroll;
            SelectInitialStage();
        }

        private void Awake()
        {
            for (int i = 0; i < stageOptions.Length; i++)
            {
                int index = i;
                stageOptions[i].click = () => SelectStage(index);
                stageOptions[i].button.onClick.AddListener(stageOptions[i].click);
            }
        }

        private void OnEnable()
        {
            if (stageLabel != null) SelectInitialStage();
        }

        private void OnDestroy()
        {
            foreach (var option in stageOptions)
                if (option.button != null && option.click != null)
                    option.button.onClick.RemoveListener(option.click);
        }

        private void SelectInitialStage()
        {
            int index = Array.FindIndex(stageOptions, option => option.stage != null &&
                option.stage == (home != null ? home.Stage : SelectedStage));
            if (index < 0) index = Array.FindIndex(stageOptions, option => option.stage != null);
            if (index >= 0) SelectStage(index);
        }

        public void SelectStage(int index)
        {
            if (index < 0 || index >= stageOptions.Length || stageOptions[index].stage == null) return;
            SelectedStage = stageOptions[index].stage;
            if (home != null) home.SetStage(SelectedStage);
            stageLabel.text = SelectedStage.DisplayName;
            contentStatus.text = SelectedStage.IsPlaceholder ? "Draft handout summary" : "";
            contentStatus.gameObject.SetActive(SelectedStage.IsPlaceholder);
            careTeamGuidance.text = SelectedStage.CareTeamGuidance;
            sourceNote.text = SelectedStage.SourceNote;
            sourceNote.gameObject.SetActive(!string.IsNullOrWhiteSpace(SelectedStage.SourceNote));

            foreach (var option in stageOptions)
            {
                if (option.stage == null) continue;
                bool selected = option.stage == SelectedStage;
                option.label.text = option.stage.DisplayName;
                option.label.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
                ((Image)option.button.targetGraphic).color = selected ? ForestTheme.Selected : ForestTheme.Surface;
            }
            foreach (var binding in sensoryCards)
            {
                string description = "Information for this category will be added here.";
                foreach (var sense in SelectedStage.Senses)
                    if (sense.Category == binding.category)
                    {
                        description = sense.Description;
                        break;
                    }
                binding.card.Bind(CategoryTitle(binding.category), description);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.content);
            scrollRect.StopMovement();
            scrollRect.verticalNormalizedPosition = 1;
        }

        public void SelectStageAsset(DevelopmentStage stage)
        {
            int index = Array.FindIndex(stageOptions, option => option.stage == stage);
            if (index >= 0) SelectStage(index);
        }

        public static string CategoryTitle(SensoryCategory category)
        {
            switch (category)
            {
                case SensoryCategory.MovementAndBodyAwareness: return "Movement & Body Awareness";
                default: return category.ToString();
            }
        }
    }
}
