using TMPro;
using UnityEngine;

namespace JourneyHome.UI
{
    public sealed class InfoCardView : MonoBehaviour
    {
        [SerializeField] private TMP_Text heading;
        [SerializeField] private TMP_Text body;

        public void Configure(TMP_Text headingText, TMP_Text bodyText)
        {
            heading = headingText;
            body = bodyText;
        }

        public void Bind(string title, string description)
        {
            heading.text = title;
            body.text = description;
        }
    }
}
