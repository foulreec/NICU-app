using UnityEngine;

namespace JourneyHome.UI
{
    public sealed class StarCelebrationPlayer : JourneyVideoPlayer
    {
        public const string ResourcePath = "JourneyHome/JourneyLantern_Celebration";

        public static void Show(Canvas canvas) =>
            Present<StarCelebrationPlayer>(canvas, ResourcePath, "Your lantern shines brighter", "Continue", null);
    }
}
