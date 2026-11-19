using System.Collections.Generic;
using System.Linq;

namespace JourneyHome.Data
{
    public static class NicuContentCatalog
    {
        // Drafts are visible only in the local demo. Firebase reads published content only.
        public static List<NicuContent> CreateDrafts(IEnumerable<DevelopmentStage> stages)
        {
            var result = new List<NicuContent>
            {
                Prompt("breathing-questions", "Understanding breathing support",
                    "Ask your baby's nurse: What breathing support is my baby receiving today? What does it help with? Who should I ask about changes?"),
                Prompt("feeding-questions", "Understanding today's feeding plan",
                    "Ask your baby's nurse or feeding specialist: How is my baby receiving nutrition today? What can I learn about the current plan?"),
                Prompt("cpap-questions", "Questions about CPAP",
                    "Ask the care team what CPAP is doing for your baby and how you can be involved in care today.", new[] { "cpap" }),
                Prompt("tube-feeding-questions", "Questions about tube feeding",
                    "Ask the care team to explain your baby's feeding tube and which ways of participating in care suit your baby today.",
                    null, new[] { "tube", "tube_and_oral" })
            };
            foreach (var stage in stages.Where(stage => stage != null).Distinct())
            {
                result.Add(new NicuContent
                {
                    id = "development-" + stage.MinimumWeeks, title = stage.DisplayName + ": sensory learning",
                    body = string.Join("\n\n", stage.Senses.Select(sense => sense.Category + ": " + sense.Description)),
                    minimumWeeks = stage.MinimumWeeks, maximumWeeks = stage.MaximumWeeks >= 40 ? 52 : stage.MaximumWeeks,
                    sourceNote = stage.SourceNote, published = false
                });
            }
            return result;
        }

        private static NicuContent Prompt(string id, string title, string body, string[] breathing = null, string[] feeding = null) =>
            new NicuContent { id = id, title = title, body = body,
                sourceNote = "Draft conversation prompt; requires NICU team review before publication.",
                breathingStates = breathing ?? System.Array.Empty<string>(), feedingStates = feeding ?? System.Array.Empty<string>() };
    }
}
