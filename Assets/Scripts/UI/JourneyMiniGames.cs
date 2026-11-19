using System;
using JourneyHome.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JourneyHome.UI
{
    public sealed class JourneyMiniGames : MonoBehaviour
    {
        private static readonly Color[] Ink = {
            new Color32(143, 90, 32, 255), new Color32(33, 113, 124, 255),
            new Color32(116, 84, 123, 255), new Color32(73, 108, 52, 255)
        };
        private JourneyGameUI ui;
        private Action completed;
        private Action<int> choose;
        private RectTransform flowRoot, wordRoot, flowGrid, wordGrid, connections;
        private Image[] flowCells, wordCells;
        private TMP_Text[] flowLabels, wordLabels;
        private Button[] clues;
        private TMP_Text flowStatus, wordStatus, activeClue;
        private TMP_InputField answer;
        private JourneyFlowPuzzle flow;
        private JourneyCrossword crossword;
        private int selectedWord;
        private bool flowCelebrated, wordCelebrated;
        private Button flowSelect, wordSelect;
        public JourneyFlowPuzzle Flow => flow;
        public JourneyCrossword Crossword => crossword;

        internal void Build(JourneyGameUI widgets, int variant, int selected, Action onComplete, Action<int> onChoose)
        {
            ui = widgets; completed = onComplete; choose = onChoose;
            ui.Text(transform, "A little room to breathe", 22, ForestTheme.Accent);
            ui.Text(transform, "Take your time. A puzzle is always optional.", 14, ForestTheme.Muted);
            var picker = ui.Row("Choose a puzzle", transform);
            flowSelect = ui.Button(picker, "Flow Lines", () => Select(0));
            wordSelect = ui.Button(picker, "Learning crossword", () => Select(1));
            flowSelect.GetComponentInChildren<TMP_Text>().fontSize = wordSelect.GetComponentInChildren<TMP_Text>().fontSize = 14;
            BuildFlow(); BuildWords(); ResetForTurn(variant); Show(selected);
        }

        public void ResetForTurn(int variant)
        {
            currentVariant = variant;
            flow = new JourneyFlowPuzzle(variant); crossword = new JourneyCrossword();
            flowCelebrated = wordCelebrated = false; selectedWord = 0;
            answer.SetTextWithoutNotify(""); RenderFlow(); RenderWords();
        }
        private void Select(int game) { Show(game); choose?.Invoke(game); }
        public void Show(int game)
        {
            flowRoot.gameObject.SetActive(game == 0); wordRoot.gameObject.SetActive(game == 1);
            flowSelect.GetComponent<Image>().color = game == 0 ? ForestTheme.Selected : ForestTheme.Button;
            wordSelect.GetComponent<Image>().color = game == 1 ? ForestTheme.Selected : ForestTheme.Button;
            Resize();
        }

        private void BuildFlow()
        {
            flowRoot = ui.Column("Flow Lines puzzle", transform);
            ui.Text(flowRoot, "Connect the matching numbers", 20, ForestTheme.Accent);
            ui.Text(flowRoot, "Tap a number, then neighboring squares. Connect all four pairs without crossing. Fill every square.", 14);
            flowGrid = JourneyGameUI.Rect("Flow grid", flowRoot); JourneyGameUI.Height(flowGrid, 300);
            flowGrid.gameObject.AddComponent<Image>().color = ForestTheme.Field;
            flowCells = new Image[25]; flowLabels = new TMP_Text[25];
            for (int i = 0; i < 25; i++)
            {
                int cell = i;
                var button = ui.Button(flowGrid, "Flow cell " + i, () => TouchFlow(cell));
                button.GetComponent<LayoutElement>().ignoreLayout = true;
                JourneyGameUI.Cell((RectTransform)button.transform, i, 5);
                flowCells[i] = button.GetComponent<Image>(); flowLabels[i] = button.GetComponentInChildren<TMP_Text>();
                flowLabels[i].fontSize = 22;
            }
            connections = JourneyGameUI.Rect("Path connections", flowGrid); JourneyGameUI.Stretch(connections);
            flowStatus = ui.Text(flowRoot, "", 14, ForestTheme.Muted);
            ui.Button(flowRoot, "Clear paths", () => { flow = new JourneyFlowPuzzle(currentVariant); flowCelebrated = false; RenderFlow(); });
        }
        private int currentVariant;
        public void TouchFlow(int cell)
        {
            if (flow.Complete || !flow.Touch(cell)) return;
            RenderFlow();
            if (flow.Complete && !flowCelebrated)
            { flowCelebrated = true; completed?.Invoke(); }
        }
        private void RenderFlow()
        {
            foreach (Transform child in connections)
            { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            for (int i = 0; i < 25; i++)
            {
                int color = flow.Owner(i), endpoint = flow.Endpoints[i];
                flowCells[i].color = color > 0 ? Color.Lerp(ForestTheme.Field, Ink[color - 1], 0.38f) : ForestTheme.Surface;
                flowLabels[i].text = endpoint > 0 ? endpoint.ToString() : "";
                flowLabels[i].color = endpoint > 0 ? Ink[endpoint - 1] : ForestTheme.Text;
            }
            for (int color = 0; color < 4; color++)
            {
                var path = flow.Paths[color];
                for (int i = 1; i < path.Count; i++)
                {
                    int a = path[i - 1], b = path[i];
                    var line = JourneyGameUI.Rect("Connected path", connections);
                    var from = new Vector2((a % 5 + 0.5f) / 5, 1 - (a / 5 + 0.5f) / 5);
                    var to = new Vector2((b % 5 + 0.5f) / 5, 1 - (b / 5 + 0.5f) / 5);
                    line.anchorMin = Vector2.Min(from, to); line.anchorMax = Vector2.Max(from, to);
                    bool horizontal = a / 5 == b / 5;
                    line.offsetMin = horizontal ? new Vector2(9, -4) : new Vector2(-4, 9);
                    line.offsetMax = horizontal ? new Vector2(-9, 4) : new Vector2(4, -9);
                    var image = line.gameObject.AddComponent<Image>(); image.color = Ink[color]; image.raycastTarget = false;
                }
            }
            int filled = 0; foreach (var path in flow.Paths) filled += path.Count;
            flowStatus.text = flow.Complete ? "All four paths found their way. A lovely little pause." :
                filled + " / 25 squares connected" + (flow.Active >= 0 ? " · Drawing path " + (flow.Active + 1) : " · Choose any number to begin");
        }

        private void BuildWords()
        {
            wordRoot = ui.Column("Educational crossword", transform);
            ui.Text(wordRoot, "Words along the way", 20, ForestTheme.Accent);
            ui.Text(wordRoot, "Pick a clue and type your answer. The words are conversation starters for your care team.", 14);
            wordGrid = JourneyGameUI.Rect("Crossword grid", wordRoot); JourneyGameUI.Height(wordGrid, 300);
            wordGrid.gameObject.AddComponent<Image>().color = ForestTheme.Field;
            wordCells = new Image[49]; wordLabels = new TMP_Text[49];
            for (int i = 0; i < 49; i++)
            {
                var cell = JourneyGameUI.Rect("Crossword cell " + i, wordGrid); JourneyGameUI.Cell(cell, i, 7);
                wordCells[i] = cell.gameObject.AddComponent<Image>(); wordCells[i].raycastTarget = false;
                wordLabels[i] = ui.Text(cell, "", 18); JourneyGameUI.Stretch(wordLabels[i].rectTransform);
                wordLabels[i].alignment = TextAlignmentOptions.Center;
            }
            activeClue = ui.Text(wordRoot, "", 16, ForestTheme.Gold);
            answer = ui.Input(wordRoot); answer.onSubmit.AddListener(_ => CheckWord());
            ui.Button(wordRoot, "Check word", CheckWord);
            ui.Button(wordRoot, "Show this word", () =>
            {
                answer.SetTextWithoutNotify(crossword.Words[selectedWord].Answer); CheckWord();
            });
            wordStatus = ui.Text(wordRoot, "", 14, ForestTheme.Muted);
            clues = new Button[4];
            var preview = new JourneyCrossword();
            for (int i = 0; i < 4; i++)
            {
                int word = i;
                clues[i] = ui.Button(wordRoot, preview.Words[i].Clue, () =>
                { selectedWord = word; answer.SetTextWithoutNotify(""); RenderWords(); }, 72);
                clues[i].GetComponentInChildren<TMP_Text>().fontSize = 14;
            }
        }
        public void CheckWord()
        {
            bool correct = crossword.Submit(selectedWord, answer.text);
            RenderWords();
            if (!correct) wordStatus.text = "Take your time. Try another spelling, or use ‘Show this word’.";
            else
            {
                wordStatus.text = crossword.Complete ? "Every word is connected. Your quiet moment is complete." : "That word fits. Choose another clue when you're ready.";
                if (crossword.Complete && !wordCelebrated) { wordCelebrated = true; completed?.Invoke(); }
            }
        }
        private void RenderWords()
        {
            var selected = crossword.Words[selectedWord];
            for (int cell = 0; cell < 49; cell++)
            {
                bool highlighted = false;
                for (int j = 0; j < selected.Answer.Length; j++) if (selected.Cell(j) == cell) highlighted = true;
                wordCells[cell].color = !crossword.Used(cell) ? ForestTheme.Field : highlighted ? ForestTheme.Selected : ForestTheme.Surface;
                char letter = crossword.Letter(cell);
                string label = letter == ' ' ? "" : letter.ToString();
                if (letter == ' ')
                    for (int w = 0; w < 4; w++)
                        if (crossword.Words[w].Cell(0) == cell) label = (w + 1).ToString();
                wordLabels[cell].text = label; wordLabels[cell].color = letter == ' ' ? ForestTheme.Muted : ForestTheme.Accent;
            }
            activeClue.text = selected.Clue;
            for (int i = 0; i < clues.Length; i++)
            {
                clues[i].GetComponent<Image>().color = i == selectedWord ? ForestTheme.Selected : ForestTheme.Button;
                clues[i].GetComponentInChildren<TMP_Text>().text = (crossword.Solved[i] ? "✓ " : "") + crossword.Words[i].Clue;
            }
            wordStatus.text = crossword.Complete ? "Every word is connected. Your quiet moment is complete." : "Hints are always welcome. There are no penalties.";
        }
        private void OnRectTransformDimensionsChange() => Resize();
        private void Resize()
        {
            foreach (var grid in new[] { flowGrid, wordGrid })
                if (grid != null && grid.rect.width > 0)
                { var size = grid.GetComponent<LayoutElement>(); size.preferredHeight = size.minHeight = grid.rect.width; }
        }
    }
}
