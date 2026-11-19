using JourneyHome.Managers;
using JourneyHome.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace JourneyHome.Editor
{
    public static class JourneyForestThemeBuilder
    {
        [MenuItem("Journey Home/Apply Forest Theme")]
        public static void ApplyFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) ApplySavedScene();
        }

        // Retains all existing scene objects, layout, data, and prefab connections.
        public static void ApplySavedScene()
        {
            foreach (string name in new[] { "InfoCard", "ActionButton", "NavigationButton", "DevelopmentStageButton" })
            {
                string path = "Assets/Prefabs/UI/" + name + ".prefab";
                var prefab = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    ForestTheme.ApplyTo(prefab);
                    RecordOverrides(prefab);
                    PrefabUtility.SaveAsPrefabAsset(prefab, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(prefab); }
            }
            var scene = EditorSceneManager.OpenScene(JourneyHomeFoundationBuilder.ScenePath);
            var navigation = Object.FindAnyObjectByType<AppNavigation>();
            ForestTheme.ApplyTo(navigation.gameObject);
            navigation.Show(AppScreen.Dashboard);
            RecordOverrides(navigation.gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, JourneyHomeFoundationBuilder.ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("JOURNEY_FOREST_THEME_APPLIED: dark pine background, forest panels, moss controls, sage accents, and warm text.");
        }

        public static void ApplyAndValidate()
        {
            ApplySavedScene();
            JourneyHomeFoundationValidation.ValidateExistingScene();
        }

        private static void RecordOverrides(GameObject root)
        {
            foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                if ((component is Graphic || component is Selectable) &&
                    PrefabUtility.IsPartOfPrefabInstance(component))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        }
    }
}
