using System;
using UnityEngine;

namespace JourneyHome.UI
{
    public sealed class WelcomeVideoPlayer : JourneyVideoPlayer
    {
        public const string ResourcePath = "JourneyHome/WelcomeHarbor_9s";

        public static void Show(Canvas canvas, Action onCompleted) =>
            Present<WelcomeVideoPlayer>(canvas, ResourcePath, "Welcome Harbor", "Skip video", onCompleted);
    }
}
