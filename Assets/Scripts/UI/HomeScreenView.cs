using JourneyHome.Data;
using TMPro;
using UnityEngine;

namespace JourneyHome.UI
{
    public sealed class HomeScreenView : MonoBehaviour
    {
        [SerializeField] private DevelopmentStage stage;
        [SerializeField] private TMP_Text stageLabel;
        [SerializeField] private TMP_Text encouragement;
        [SerializeField] private TMP_Text contentStatus;
        [SerializeField] private InfoCardView tipCard;
        [SerializeField] private InfoCardView activityCard;
        [SerializeField] private TMP_Text careTeamGuidance;

        public DevelopmentStage Stage => stage;

        public void Configure(DevelopmentStage initialStage, TMP_Text stageText,
            TMP_Text encouragementText, TMP_Text statusText, InfoCardView tip,
            InfoCardView activity, TMP_Text guidanceText)
        {
            stage = initialStage;
            stageLabel = stageText;
            encouragement = encouragementText;
            contentStatus = statusText;
            tipCard = tip;
            activityCard = activity;
            careTeamGuidance = guidanceText;
            Render();
        }

        public void SetStage(DevelopmentStage selectedStage)
        {
            stage = selectedStage;
            Render();
        }

        private void OnEnable()
        {
            // Configure is also used by the editor scene builder before fields are assigned.
            if (stageLabel != null) Render();
        }

        private void Render()
        {
            if (stage == null)
            {
                stageLabel.text = "No stage selected";
                encouragement.text = "Take this journey one moment at a time.";
                contentStatus.gameObject.SetActive(true);
                contentStatus.text = "Choose a stage asset in the Home screen Inspector.";
                tipCard.Bind("Today's gentle tip", "");
                activityCard.Bind("A moment together", "");
                careTeamGuidance.text = "Follow your baby's care team's guidance.";
                return;
            }

            stageLabel.text = stage.DisplayName;
            encouragement.text = stage.Encouragement;
            contentStatus.text = stage.IsPlaceholder ? "Example stage • placeholder content" : "";
            contentStatus.gameObject.SetActive(stage.IsPlaceholder);
            tipCard.Bind("Today's gentle tip", stage.DailyTip);
            activityCard.Bind(stage.ActivityTitle, stage.ActivityDescription);
            careTeamGuidance.text = stage.CareTeamGuidance;
        }
    }
}
