using System.Collections;
using System.Linq;
using JourneyHome.Data;
using JourneyHome.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JourneyHome.UI
{
    // Attached to the existing saved game at runtime; no scene rebuild is needed.
    public sealed class JourneyBoardPanel : MonoBehaviour
    {
        private JourneySession journey;
        private InfantCareSession care;
        private JourneyGameUI ui;
        private JourneyBoardGraphic board;
        private RectTransform boardRect;
        private JourneyMiniGames games;
        private TMP_Text position, feedback, context, learning, cardNote;
        private Button roll, skip, restart, applyCard;
        private NicuContent offeredCard;
        private bool moving;
        public JourneyMiniGames Games => games;

        public static JourneyBoardPanel Attach(JourneyScreenView screen, JourneySession session)
        {
            var old = screen.GetComponentInChildren<JourneyBoardPanel>(true);
            if (old != null) return old;
            var content = screen.transform.Find("Viewport/Content");
            if (content == null) return null;
            var template = content.GetComponentInChildren<Button>(true);
            var widgets = new JourneyGameUI(content.GetComponentInChildren<TMP_Text>(true).font, template.GetComponent<Image>().sprite);
            var root = widgets.Column("Forest board adventure", content);
            root.SetSiblingIndex(3);
            var panel = root.gameObject.AddComponent<JourneyBoardPanel>();
            panel.journey = session; panel.ui = widgets;
            var navigation = screen.GetComponentInParent<AppNavigation>();
            panel.care = navigation.GetComponent<InfantCareSession>();
            panel.Build();
            session.Changed += panel.Render;
            if (panel.care != null) panel.care.Changed += panel.Render;
            var map = content.Find("Traveler Map"); if (map != null) map.gameObject.SetActive(false);
            var caption = content.Find("Map Caption"); if (caption != null) caption.gameObject.SetActive(false);
            var title = content.Find("Title"); if (title != null) title.GetComponent<TMP_Text>().text = "The winding way";
            panel.Render(); return panel;
        }

        private void Build()
        {
            ui.Text(transform, "BRIDGES & WINDING TRAILS", 12, ForestTheme.Gold);
            ui.Text(transform, "Some days forward. Some days around.", 22, ForestTheme.Accent);
            ui.Text(transform, "Carry your lantern through 30 forest stepping stones. Roll 1–3; golden bridges lift you forward and lilac trails wind back. Your learning stars always stay with you.", 15);
            var mapCard = ui.Column("Forest map card", transform, true);
            position = ui.Text(mapCard, "", 17, ForestTheme.Gold);
            boardRect = JourneyGameUI.Rect("Thirty-space board", mapCard); JourneyGameUI.Height(boardRect, 390);
            board = boardRect.gameObject.AddComponent<JourneyBoardGraphic>(); board.raycastTarget = false;
            for (int i = 0; i < 30; i++)
            {
                var label = ui.Text(boardRect, (i + 1).ToString(), 11, ForestTheme.Muted);
                Vector2 center = JourneyBoardGraphic.Center(i);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = center;
                label.rectTransform.sizeDelta = new Vector2(26, 18);
                label.rectTransform.anchoredPosition = new Vector2(-9, 17);
                label.alignment = TextAlignmentOptions.Center;
            }
            ui.Text(mapCard, "GOLD · bridge forward     LILAC · winding trail back\nThe final clearing celebrates playing; it does not predict going home.", 12, ForestTheme.Muted);
            feedback = ui.Text(transform, "Your lantern is ready. Take a step whenever you like.", 16);
            roll = ui.Button(transform, "Roll the lantern die · 1–3", Roll);
            ui.Button(transform, "Visit the quiet clearing", () => ScrollTo((RectTransform)games.transform));
            skip = ui.Button(transform, "Return to the path · skip this puzzle", EndInterlude);
            restart = ui.Button(transform, "Walk the forest again", () =>
            {
                var progress = journey.Progress;
                progress.boardPosition = progress.boardTurns = 0;
                progress.boardInterlude = false; progress.boardCards = System.Array.Empty<string>();
                feedback.text = "A new walk. All your learning keepsakes are still here.";
                games.ResetForTurn(0); journey.Commit();
            });
            var today = ui.Column("Today's learning companion", transform, true);
            ui.Text(today, "Alongside today's journey", 20, ForestTheme.Accent);
            context = ui.Text(today, "", 14, ForestTheme.Muted);
            learning = ui.Text(today, "", 15);
            cardNote = ui.Text(today, "", 14, ForestTheme.Gold);
            applyCard = ui.Button(today, "Follow this journey card", ApplyCard);
            var clearing = ui.Column("Quiet clearing", transform, true);
            games = clearing.gameObject.AddComponent<JourneyMiniGames>();
            games.Build(ui, journey.Progress.boardTurns, journey.Progress.boardPuzzle, () =>
            {
                feedback.text = "A quiet moment, just for you. The path is ready whenever you are.";
                EndInterlude();
            }, game => { journey.Progress.boardPuzzle = game; journey.Commit(); });
            ui.Button(clearing, "Back to the forest board", () => ScrollTo(boardRect));
            ui.Text(transform, "YOUR LEARNING KEEPSAKES", 12, ForestTheme.Gold);
            ui.Text(transform, "Revisit the six learning worlds below. They keep their own stars, whatever the forest path does.", 14, ForestTheme.Muted);
        }

        public void Roll()
        {
            var progress = journey.Progress;
            if (moving || progress.boardInterlude || progress.boardPosition == JourneyBoardRules.LastSpace) return;
            int from = progress.boardPosition, die = Random.Range(1, 4);
            int landing = JourneyBoardRules.Roll(progress, die), destination = progress.boardPosition;
            feedback.text = "You rolled " + die + ". " + (destination > landing ? "A golden bridge carries your lantern forward." :
                destination < landing ? "A winding trail brings you to a familiar place. Your keepsakes stay with you." :
                destination == 29 ? "You reached the lantern clearing. Thank you for taking this little walk." : "A few small steps through the forest.");
            games.ResetForTurn(progress.boardTurns);
            games.Show(progress.boardPuzzle);
            moving = true;
            // Save the outcome before animating, so leaving the screen cannot reroll the turn.
            journey.Commit(); StartCoroutine(Walk(from, landing, destination));
        }

        private IEnumerator Walk(int from, int landing, int destination)
        {
            for (int space = from; space < landing; space++)
            {
                float elapsed = 0;
                while (elapsed < 0.16f)
                { elapsed += Time.unscaledDeltaTime; board.SetPosition(Mathf.Lerp(space, space + 1, Mathf.Clamp01(elapsed / 0.16f))); yield return null; }
            }
            if (landing != destination)
            {
                float elapsed = 0;
                while (elapsed < 0.7f)
                { elapsed += Time.unscaledDeltaTime; board.SetTransition(landing, destination, Mathf.SmoothStep(0, 1, elapsed / 0.7f)); yield return null; }
            }
            moving = false; Render();
            if (journey.Progress.boardInterlude) ScrollTo((RectTransform)games.transform);
        }

        public void EndInterlude()
        {
            if (moving) return;
            journey.Progress.boardInterlude = false; journey.Commit();
            ScrollTo(boardRect);
        }
        private void ScrollTo(RectTransform target)
        {
            var scroll = GetComponentInParent<ScrollRect>();
            if (scroll == null || target == null) return;
            Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            Canvas.ForceUpdateCanvases();
            float top = -scroll.content.InverseTransformPoint(target.TransformPoint(new Vector3(0, target.rect.yMax, 0))).y;
            float range = scroll.content.rect.height - scroll.viewport.rect.height;
            scroll.StopMovement(); scroll.verticalNormalizedPosition = range > 0 ? 1 - Mathf.Clamp01(top / range) : 1;
        }
        private void ApplyCard()
        {
            if (moving || care == null || care.Busy || !JourneyBoardRules.Apply(offeredCard, care.Database.Selected, journey.Progress)) return;
            feedback.text = offeredCard.journeyNote + "\nYour learning keepsakes stay with you.";
            games.ResetForTurn(journey.Progress.boardTurns); journey.Commit();
        }
        private void OnEnable() { if (journey != null) Render(); }
        private void OnDisable()
        {
            StopAllCoroutines(); moving = false;
            if (board != null && journey != null) board.SetPosition(journey.Progress.boardPosition);
        }
        private void Render()
        {
            if (!gameObject.activeInHierarchy || journey == null || games == null) return;
            var progress = journey.Progress;
            position.text = "LANTERN " + (progress.boardPosition + 1) + " / 30   ·   " + progress.boardTurns + " turns";
            if (!moving) board.SetPosition(progress.boardPosition);
            bool complete = progress.boardPosition == JourneyBoardRules.LastSpace;
            roll.interactable = !moving && !complete && !progress.boardInterlude;
            skip.gameObject.SetActive(progress.boardInterlude); skip.interactable = !moving;
            restart.gameObject.SetActive(complete);
            var baby = care == null ? null : care.Database.Selected;
            if (baby == null)
            {
                context.text = progress.HasWeek ? "Learning companion · week " + progress.developmentalWeek : "An open forest walk · no baby selected";
                var stage = journey.PersonalizedStage;
                learning.text = stage == null ? "Add or select a baby in ‘My baby's journey’ for learning matched to their age and recorded support." : stage.DailyTip;
            }
            else
            {
                context.text = (care.IsCloud ? "Online profile" : "Fictional demo profile") +
                    (baby.profile.developmentalWeek == 0 ? " · week not entered" : " · week " + baby.profile.developmentalWeek) +
                    "\nBreathing: " + CareStates.Label(baby.CurrentState("breathing")) + "\nFeeding: " + CareStates.Label(baby.CurrentState("feeding"));
                var matches = care.Content.Where(item => item.Matches(baby)).ToArray();
                var item = matches.Length == 0 ? null : matches[progress.boardPosition % matches.Length];
                learning.text = item == null ? "There isn't a matching learning card yet. You can still enjoy the forest and puzzles." :
                    (item.published ? "" : "DEMO DRAFT · ") + item.title + "\n\n" + item.body;
            }
            offeredCard = care == null || care.Busy ? null : care.Content.FirstOrDefault(item => JourneyBoardRules.CanApply(item, baby, progress));
            applyCard.gameObject.SetActive(offeredCard != null);
            applyCard.interactable = !moving;
            cardNote.gameObject.SetActive(offeredCard != null);
            if (offeredCard != null)
            {
                cardNote.text = offeredCard.title + "\n" + offeredCard.journeyNote + "\nBoard movement: " +
                    (offeredCard.journeySteps > 0 ? "+" : "") + offeredCard.journeySteps + " spaces. This is a game event.";
            }
            if (complete) feedback.text = "The lantern clearing is yours to enjoy. Keep puzzling, revisit a learning world, or take another walk.";
        }
        private void OnRectTransformDimensionsChange()
        {
            if (boardRect == null || boardRect.rect.width <= 0) return;
            var size = boardRect.GetComponent<LayoutElement>();
            size.preferredHeight = size.minHeight = boardRect.rect.width * 6f / 5f;
        }
        private void OnDestroy()
        {
            if (journey != null) journey.Changed -= Render;
            if (care != null) care.Changed -= Render;
        }
    }
}
