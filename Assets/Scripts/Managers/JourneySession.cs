using System;
using JourneyHome.Data;
using JourneyHome.UI;
using UnityEngine;

namespace JourneyHome.Managers
{
    [DefaultExecutionOrder(-50)]
    public sealed class JourneySession : MonoBehaviour
    {
        public const string DefaultSaveKey = "JourneyHome.Journey.v1";
        [SerializeField] private DevelopmentStage[] stages = Array.Empty<DevelopmentStage>();
        [SerializeField] private HomeScreenView home;
        [SerializeField] private DevelopmentScreenView development;
        [SerializeField] private string saveKey = DefaultSaveKey;
        private JourneyProgress progress;
        public JourneyProgress Progress => progress ?? (progress = JourneyProgress.Load(saveKey));
        public event Action Changed;

        public DevelopmentStage PersonalizedStage => FindStage(Progress.developmentalWeek);

        public void Configure(DevelopmentStage[] stageAssets, HomeScreenView homeView, DevelopmentScreenView developmentView)
        {
            stages = stageAssets; home = homeView; development = developmentView;
        }

        private void Awake() { var loaded = Progress; }
        private void Start() => ApplyStage();

        public DevelopmentStage FindStage(int week)
        {
            if (week < 23 || week > 52) return null;
            foreach (var stage in stages)
                if (stage != null && week >= stage.MinimumWeeks && week <= stage.MaximumWeeks) return stage;
            // The last existing educational asset explicitly includes 40+ weeks.
            if (stages.Length > 0 && week > 40) return stages[stages.Length - 1];
            return null;
        }

        public bool SetWeek(int week)
        {
            if (FindStage(week) == null) return false;
            Progress.developmentalWeek = week;
            ApplyStage();
            Commit();
            return true;
        }

        public void ApplyStage()
        {
            var stage = PersonalizedStage;
            if (stage == null) return;
            if (home != null) home.SetStage(stage);
            if (development != null) development.SelectStageAsset(stage);
        }

        public void Commit()
        {
            Progress.Save(saveKey);
            Changed?.Invoke();
        }
    }
}
