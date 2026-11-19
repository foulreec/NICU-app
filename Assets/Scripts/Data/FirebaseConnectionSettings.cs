using UnityEngine;

namespace JourneyHome.Data
{
    [CreateAssetMenu(fileName = "FirebaseConnectionSettings", menuName = "Journey Home/Firebase Connection Settings")]
    public sealed class FirebaseConnectionSettings : ScriptableObject
    {
        [Tooltip("Project ID from Firebase console. This is not a secret.")]
        public string projectId = "";
        [Tooltip("Firebase Web API key from project settings. Never use an Admin SDK key here.")]
        public string webApiKey = "";
        public bool IsConfigured => !string.IsNullOrWhiteSpace(projectId) && !string.IsNullOrWhiteSpace(webApiKey);
    }
}
