using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JourneyHome.UI
{
    public sealed class JourneyWorkspace : MonoBehaviour
    {
        private RectTransform[] sections;
        private Button[] tabs;
        private ScrollRect scroll;
        public int Selected { get; private set; }
        public static JourneyWorkspace Attach(JourneyScreenView screen)
        {
            var existing = screen.GetComponent<JourneyWorkspace>(); if (existing != null) return existing;
            var content = screen.transform.Find("Viewport/Content");
            var board = screen.GetComponentInChildren<JourneyBoardPanel>(true);
            if (content == null || board == null) return null;
            var original = content.Cast<Transform>().ToArray();
            var template = content.GetComponentInChildren<Button>(true);
            var ui = new JourneyGameUI(content.GetComponentInChildren<TMP_Text>(true).font, template.GetComponent<Image>().sprite);
            var view = screen.gameObject.AddComponent<JourneyWorkspace>(); view.scroll = screen.GetComponent<ScrollRect>();
            var row = ui.Row("Play sections", content, 4); row.SetSiblingIndex(3);
            string[] names = { "Path", "Puzzles", "Learning", "Journal" };
            view.sections = new RectTransform[4]; view.tabs = new Button[4];
            for (int i = 0; i < 4; i++)
            {
                int section = i;
                view.sections[i] = ui.Column("Play " + names[i], content);
                view.tabs[i] = ui.Button(row, names[i], () => view.Show(section), 48);
                view.tabs[i].GetComponentInChildren<TMP_Text>().fontSize = 13;
            }
            var journal = screen.GetComponentsInChildren<TMP_InputField>(true).First(input => input.name == "Reflection").transform.parent;
            foreach (var child in original)
            {
                if (child.name == "Brand" || child.name == "Title" || child.name == "Lantern" ||
                    child.name == "Traveler Map" || child.name == "Map Caption" || child == board.transform) continue;
                child.SetParent(child == journal || child == original.Last() ? view.sections[3] : view.sections[2], false);
            }
            board.transform.Find("Today's learning companion").SetParent(view.sections[2], false);
            board.transform.Find("Quiet clearing").SetParent(view.sections[1], false);
            foreach (var text in board.GetComponentsInChildren<TMP_Text>(true))
                if (text.text == "YOUR LEARNING KEEPSAKES" || text.text.StartsWith("Revisit the six learning worlds")) text.gameObject.SetActive(false);
            board.transform.SetParent(view.sections[0], false);
            content.Find("Title").GetComponent<TMP_Text>().text = "Play at your pace";
            content.Find("Brand").GetComponent<TMP_Text>().text = "PLAY  /  A QUIET LITTLE ADVENTURE";
            view.Show(0); return view;
        }
        public void Show(int selected)
        {
            Selected = Mathf.Clamp(selected, 0, 3);
            for (int i = 0; i < sections.Length; i++)
            {
                sections[i].gameObject.SetActive(i == Selected);
                tabs[i].GetComponent<Image>().color = i == Selected ? ForestTheme.Selected : ForestTheme.Button;
            }
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            Canvas.ForceUpdateCanvases(); scroll.StopMovement(); scroll.verticalNormalizedPosition = 1;
        }
    }
}
