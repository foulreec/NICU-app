using System.IO;
using JourneyHome.Data;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

namespace JourneyHome.Editor
{
    public static class InfantCareSetup
    {
        [MenuItem("Journey Home/Database/Configure Firebase")]
        public static void ConfigureFirebase()
        {
            const string path = "Assets/Resources/FirebaseConnectionSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<FirebaseConnectionSettings>(path);
            if (settings == null)
            {
                Directory.CreateDirectory("Assets/Resources");
                AssetDatabase.Refresh();
                settings = ScriptableObject.CreateInstance<FirebaseConnectionSettings>();
                AssetDatabase.CreateAsset(settings, path);
                AssetDatabase.SaveAssets();
            }
            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
        }

        [MenuItem("Journey Home/Database/Export NICU Content Drafts")]
        public static void ExportDrafts()
        {
            var drafts = NicuContentCatalog.CreateDrafts(JourneyHomeFoundationBuilder.LoadDevelopmentStages());
            Directory.CreateDirectory("Firebase");
            File.WriteAllText("Firebase/content-drafts.json", JsonConvert.SerializeObject(drafts, Formatting.Indented));
            Debug.Log("NICU content drafts exported to Firebase/content-drafts.json. All remain unpublished.");
        }
    }
}
