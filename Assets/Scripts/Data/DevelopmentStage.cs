using System;
using UnityEngine;

namespace JourneyHome.Data
{
    public enum SensoryCategory { Touch, Hearing, Smell, Seeing, MovementAndBodyAwareness }

    [Serializable]
    public sealed class SensoryContent
    {
        [SerializeField] private SensoryCategory category;
        [SerializeField, TextArea(2, 6)] private string description;

        public SensoryCategory Category => category;
        public string Description => description;
    }

    [CreateAssetMenu(fileName = "DevelopmentStage", menuName = "Journey Home/Development Stage")]
    public sealed class DevelopmentStage : ScriptableObject
    {
        [SerializeField, Min(0)] private int minimumWeeks = 23;
        [SerializeField, Min(0)] private int maximumWeeks = 27;
        [SerializeField] private string displayName;
        [SerializeField, TextArea(2, 5)] private string encouragement;
        [SerializeField, TextArea(2, 5)] private string dailyTip;
        [SerializeField] private string activityTitle;
        [SerializeField, TextArea(2, 5)] private string activityDescription;
        [SerializeField, TextArea(2, 5)] private string careTeamGuidance;
        [SerializeField, TextArea(2, 4)] private string sourceNote;
        [SerializeField] private bool isPlaceholder = true;
        [SerializeField] private SensoryContent[] senses = Array.Empty<SensoryContent>();

        public int MinimumWeeks => minimumWeeks;
        public int MaximumWeeks => maximumWeeks;
        public string DisplayName => displayName;
        public string Encouragement => encouragement;
        public string DailyTip => dailyTip;
        public string ActivityTitle => activityTitle;
        public string ActivityDescription => activityDescription;
        public string CareTeamGuidance => careTeamGuidance;
        public string SourceNote => sourceNote;
        public bool IsPlaceholder => isPlaceholder;
        public System.Collections.Generic.IReadOnlyList<SensoryContent> Senses => senses;
    }
}
