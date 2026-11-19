namespace JourneyHome.Data
{
    // Narrative learning prompts, not medical simulations. Clinical content remains in stage assets.
    public sealed class JourneyWorld
    {
        public string Name { get; }
        public string Story { get; }
        public string Activity { get; }
        public string Question { get; }
        public string[] Choices { get; }
        public int Answer { get; }
        public string Explanation { get; }
        public string Badge { get; }

        private JourneyWorld(string name, string story, string activity, string question,
            string first, string second, int answer, string explanation, string badge)
        {
            Name = name; Story = story; Activity = activity; Question = question;
            Choices = new[] { first, second }; Answer = answer; Explanation = explanation; Badge = badge;
        }

        public static readonly JourneyWorld[] All =
        {
            new JourneyWorld("Welcome Harbor", "Your little traveler arrives at a harbor of warm lights. Pick up your Journey Lantern; you can explore at your own pace.",
                "Meet your guides", "Who can help you understand your baby's individual plan?",
                "My baby's care team", "The number of stars in this game", 0,
                "Your care team explains your baby's plan. Learning stars celebrate exploring the app.", "Harbor Explorer"),
            new JourneyWorld("Breathing Peaks", "The lantern lights a winding trail. There is time here to ask questions and learn from your guides.",
                "Monitor Detective", "Which question would help you learn about the bedside monitors?",
                "Can game progress tell me what an alarm means?", "Can my nurse explain these monitors?", 1,
                "Ask your nurse to explain the monitors and what your team wants you to do when an alarm sounds.", "Curious Guide"),
            new JourneyWorld("Feeding Forest", "Small lanterns hang among the trees. Each traveler follows a different path through the forest.",
                "Find your feeding guide", "Who can explain feeding readiness for your baby today?",
                "My baby's nurse or feeding specialist", "A world unlocked in this game", 0,
                "Your baby's care team guides feeding. Unlocking a game world does not establish feeding readiness.", "Forest Learner"),
            new JourneyWorld("Kangaroo Cove", "The traveler rests beside a sheltered cove. Being present is a meaningful part of this journey.",
                "Kangaroo Comfort", "Before trying an activity from your developmental stage, what can you do?",
                "Complete it even if today feels difficult", "Ask my nurse whether it suits my baby today", 1,
                "Use your stage information as a conversation starter with your nurse. Activities are optional and individualized.", "Gentle Companion"),
            new JourneyWorld("Sleep & Grow Galaxy", "A sky of tiny stars makes room for rest. Your lantern keeps its light, even on quiet days.",
                "Sleep Guardian", "You need a break from the app today. What happens to your journey?",
                "My learning stars stay with me", "I lose progress for missing a day", 0,
                "Rest is welcome. There are no missed-day penalties, timers, or lost learning stars.", "Keeper of Rest"),
            new JourneyWorld("Home Bridge", "Warm windows shine beyond the bridge. Gather your questions for the people who will help you prepare for home.",
                "Pack a question", "What determines when your baby is ready to go home?",
                "Collecting every learning star", "My baby's care team's assessment and plan", 1,
                "Your care team determines discharge readiness and provides training. This bridge marks completion of a learning journey.", "Bridge Explorer")
        };
    }
}
