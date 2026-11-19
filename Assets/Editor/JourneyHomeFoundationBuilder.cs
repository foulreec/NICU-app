using System;
using System.IO;
using System.Linq;
using JourneyHome.Data;
using JourneyHome.Managers;
using JourneyHome.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace JourneyHome.Editor
{
    public static class JourneyHomeFoundationBuilder
    {
        public const string ScenePath = "Assets/Scenes/JourneyHome.unity";
        private const string CardPath = "Assets/Prefabs/UI/InfoCard.prefab";
        internal const string ButtonPath = "Assets/Prefabs/UI/ActionButton.prefab";
        private const string NavPath = "Assets/Prefabs/UI/NavigationButton.prefab";
        private const string StageButtonPath = "Assets/Prefabs/UI/DevelopmentStageButton.prefab";
        private static readonly Color Paper = ForestTheme.Background;
        private static readonly Color Sage = ForestTheme.Button;
        private static TMP_FontAsset font;
        private static Sprite rounded;

        [MenuItem("Journey Home/Create or Rebuild Foundation")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static void Build() => Build(null);

        public static void Build(Action completed)
        {
            foreach (var path in new[] { "Assets/Scripts/Data", "Assets/Scripts/UI", "Assets/Scripts/Managers",
                "Assets/Prefabs/UI", "Assets/ScriptableObjects/DevelopmentStages", "Assets/Scenes", "Assets/Art", "Assets/Fonts" })
                Directory.CreateDirectory(path);
            AssetDatabase.Refresh();
            if (!ImportTextResources(() => Build(completed))) return;
            rounded = CreateRoundedSprite();
            CreatePrefabs();
            var stages = LoadDevelopmentStages();
            var stage = stages[0];
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject("Journey Home", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(390, 844);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0;
            Image background = root.AddComponent<Image>();
            background.color = Paper;
            background.raycastTarget = false;

            var safe = Rect("Safe Area", root.transform);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaLayout>();
            var shell = safe.gameObject.AddComponent<VerticalLayoutGroup>();
            shell.padding = new RectOffset(12, 12, 12, 8);
            shell.spacing = 10;
            shell.childControlWidth = shell.childControlHeight = true;
            shell.childForceExpandWidth = true;
            shell.childForceExpandHeight = false;

            var screens = Rect("Screens", safe);
            var screenLayout = screens.gameObject.AddComponent<LayoutElement>();
            screenLayout.flexibleHeight = 1;
            screenLayout.minHeight = 0;
            var nav = Rect("Bottom Navigation", safe);
            Size(nav, 56);
            nav.GetComponent<LayoutElement>().flexibleHeight = 0;
            var row = nav.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 3;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = false;

            var homeContent = ScrollScreen("Home", screens, out var homePanel);
            Text("Brand", homeContent, "JOURNEY HOME", 13, FontStyles.Bold);
            Text("Welcome", homeContent, "One moment at a time", 29, FontStyles.Bold);
            var stageCard = Card(homeContent, "Your baby's stage", stage.DisplayName);
            var stageText = stageCard.transform.Find("Body").GetComponent<TMP_Text>();
            stageText.fontSize = 25;
            stageText.fontStyle = FontStyles.Bold;
            var status = Text("Content Status", homeContent, "", 12);
            var encouragement = Text("Encouragement", homeContent, "", 19);
            var tip = Card(homeContent, "", "");
            var activity = Card(homeContent, "", "");
            var learnMore = ButtonInstance(ButtonPath, homeContent, "Learn about this stage");
            var guidance = Text("Care Team Guidance", homeContent, "", 14);
            var home = homePanel.AddComponent<HomeScreenView>();
            home.Configure(stage, stageText, encouragement, status, tip, activity, guidance);

            var bindings = new ScreenBinding[5];
            string[] names = { "Home", "Development", "Connect", "Learn", "Calm" };
            string[] titles = { "", "Your baby's development", "Small moments together", "A little understanding", "Room to pause" };
            string[] descriptions = { "", "Developmental stages and sensory information will be added here in a future step.",
                "Optional bonding activities will be added here in a future step.",
                "Simple explanations of NICU topics will be added here in a future step.",
                "A gentle breathing exercise will be added here in a future step." };
            for (int i = 0; i < names.Length; i++)
            {
                GameObject panel = homePanel;
                if (i > 0)
                {
                    var content = ScrollScreen(names[i], screens, out panel);
                    Text("Section", content, names[i].ToUpperInvariant(), 13, FontStyles.Bold);
                    Text("Title", content, titles[i], 29, FontStyles.Bold);
                    if (i == 1) PopulateDevelopmentScreen(content, panel, home, stages);
                    else Card(content, "Coming in a future step", descriptions[i]);
                }
                var button = ButtonInstance(NavPath, nav, names[i]);
                bindings[i] = new ScreenBinding { screen = (AppScreen)i, panel = panel,
                    button = button, label = button.GetComponentInChildren<TMP_Text>() };
            }
            root.AddComponent<AppNavigation>().Configure(bindings, learnMore);
            JourneyDashboardBuilder.Populate(root.GetComponent<AppNavigation>(), home, stages);
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
                .Concat(EditorBuildSettings.scenes.Where(s => s.path != ScenePath)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("Journey Home foundation created: " + ScenePath);
            completed?.Invoke();
        }

        private static bool ImportTextResources(Action continuation)
        {
            const string fontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            if (font != null) return true;
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TMP_Text).Assembly);
            if (package == null) throw new InvalidOperationException("Unity UI / TextMeshPro package is unavailable.");
            UnityEditor.AssetPackage.Package.Import(Path.Combine(package.resolvedPath, "Package Resources/TMP Essential Resources.unitypackage"), false);
            // Unity 6 imports the package on the editor loop. Continue once its font is ready.
            double deadline = EditorApplication.timeSinceStartup + 120;
            void AwaitResources()
            {
                if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath) == null &&
                    EditorApplication.timeSinceStartup < deadline) return;
                EditorApplication.update -= AwaitResources;
                try
                {
                    if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath) == null)
                        throw new InvalidOperationException("TextMeshPro essential font import timed out.");
                    continuation();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    if (Application.isBatchMode) EditorApplication.Exit(1);
                }
            }
            EditorApplication.update += AwaitResources;
            return false;
        }

        internal static bool PrepareDashboardResources(Action continuation)
        {
            if (!ImportTextResources(continuation)) return false;
            rounded = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/RoundedPanel.png");
            return true;
        }

        private static Sprite CreateRoundedSprite()
        {
            const string path = "Assets/Art/RoundedPanel.png";
            if (!File.Exists(path))
            {
                const int size = 64;
                const float radius = 16;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius));
                        float dy = Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius));
                        float distance = new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0)).magnitude;
                        texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(radius - distance + 0.5f)));
                    }
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = new Vector4(18, 18, 18, 18);
            importer.spritePixelsPerUnit = 100;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void CreatePrefabs()
        {
            var card = Rect("Info Card", null);
            PanelImage(card, ForestTheme.Surface);
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 18, 18);
            layout.spacing = 9;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var heading = Text("Heading", card, "Card heading", 17, FontStyles.Bold);
            var body = Text("Body", card, "Card content", 17);
            card.gameObject.AddComponent<InfoCardView>().Configure(heading, body);
            PrefabUtility.SaveAsPrefabAsset(card.gameObject, CardPath);
            UnityEngine.Object.DestroyImmediate(card.gameObject);
            SaveButtonPrefab(ButtonPath, "Action Button", 17, 54, Sage);
            SaveButtonPrefab(NavPath, "Navigation Button", 11.5f, 56, Paper);
            CreateStageButtonPrefab();
        }

        private static void CreateStageButtonPrefab()
        {
            // A prefab variant keeps the foundation button's rounded shape and sizing.
            if (AssetDatabase.LoadAssetAtPath<GameObject>(StageButtonPath) != null) return;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ButtonPath));
            instance.name = "Development Stage Button";
            instance.GetComponent<Image>().color = ForestTheme.Surface;
            instance.GetComponentInChildren<TMP_Text>().fontStyle = FontStyles.Normal;
            PrefabUtility.SaveAsPrefabAsset(instance, StageButtonPath);
            UnityEngine.Object.DestroyImmediate(instance);
        }

        [MenuItem("Journey Home/Update Development Screen")]
        public static void UpdateDevelopmentFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UpdateDevelopmentScreen();
        }

        public static void UpdateDevelopmentScreen()
        {
            if (!ImportTextResources(UpdateDevelopmentScreen)) return;
            rounded = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/RoundedPanel.png");
            CreateStageButtonPrefab();
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var home = UnityEngine.Object.FindAnyObjectByType<HomeScreenView>();
            var root = UnityEngine.Object.FindAnyObjectByType<AppNavigation>();
            var panel = root.transform.Find("Safe Area/Screens/Development").gameObject;
            var content = panel.GetComponent<ScrollRect>().content;
            for (int i = content.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(content.GetChild(i).gameObject);
            Text("Section", content, "DEVELOPMENT", 13, FontStyles.Bold);
            Text("Title", content, "Your baby's development", 29, FontStyles.Bold);
            PopulateDevelopmentScreen(content, panel, home, LoadDevelopmentStages());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Development screen updated in " + ScenePath);
        }

        private static void PopulateDevelopmentScreen(RectTransform content, GameObject panel,
            HomeScreenView home, DevelopmentStage[] stages)
        {
            Text("Selection Prompt", content, "Choose a developmental stage", 17, FontStyles.Bold);
            var choices = Rect("Stage Choices", content);
            var column = choices.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 8;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            var options = new StageOption[stages.Length];
            RectTransform row = null;
            for (int i = 0; i < stages.Length; i++)
            {
                if (i % 2 == 0)
                {
                    row = Rect("Stage Row " + (i / 2 + 1), choices);
                    var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                    layout.spacing = 8;
                    layout.childControlWidth = layout.childControlHeight = true;
                    layout.childForceExpandWidth = true;
                    layout.childForceExpandHeight = false;
                }
                var button = ButtonInstance(StageButtonPath, row, stages[i].DisplayName);
                options[i] = new StageOption { stage = stages[i], button = button, label = button.GetComponentInChildren<TMP_Text>() };
            }
            var stageLabel = Text("Selected Stage", content, "", 25, FontStyles.Bold);
            var status = Text("Content Status", content, "", 12);
            var guidance = Text("Care Team Guidance", content, "", 15);
            var cards = new SensoryCardBinding[5];
            for (int i = 0; i < cards.Length; i++)
                cards[i] = new SensoryCardBinding { category = (SensoryCategory)i, card = Card(content, "", "") };
            var source = Text("Source Note", content, "", 12);
            var view = panel.GetComponent<DevelopmentScreenView>();
            if (view == null) view = panel.AddComponent<DevelopmentScreenView>();
            view.Configure(options, cards, home, stageLabel, status, guidance, source, panel.GetComponent<ScrollRect>());
        }

        internal static DevelopmentStage[] LoadDevelopmentStages()
        {
            string[] names = { "Stage23To27", "Stage28To29", "Stage30To31", "Stage32To33", "Stage34To35", "Stage36To40Plus" };
            return names.Select(name => AssetDatabase.LoadAssetAtPath<DevelopmentStage>(
                "Assets/ScriptableObjects/DevelopmentStages/" + name + ".asset") ??
                throw new InvalidOperationException("Missing development stage asset: " + name)).ToArray();
        }

        private static void SaveButtonPrefab(string path, string name, float fontSize, float height, Color color)
        {
            var rect = Rect(name, null);
            var image = PanelImage(rect, color);
            Size(rect, height);
            rect.GetComponent<LayoutElement>().flexibleWidth = 1;
            rect.GetComponent<LayoutElement>().minWidth = 0;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.colors = ForestTheme.ButtonColors;
            var label = Text("Label", rect, name, fontSize, FontStyles.Bold);
            label.alignment = TextAlignmentOptions.Center;
            if (path == NavPath)
            {
                label.enableAutoSizing = true;
                label.fontSizeMin = 9.5f;
                label.fontSizeMax = 11.5f;
                label.textWrappingMode = TextWrappingModes.NoWrap;
            }
            Stretch((RectTransform)label.transform);
            ((RectTransform)label.transform).offsetMin = new Vector2(2, 8);
            ((RectTransform)label.transform).offsetMax = new Vector2(-2, -8);
            PrefabUtility.SaveAsPrefabAsset(rect.gameObject, path);
            UnityEngine.Object.DestroyImmediate(rect.gameObject);
        }

        internal static RectTransform ScrollScreen(string name, Transform parent, out GameObject panel)
        {
            var screen = Rect(name, parent);
            Stretch(screen);
            panel = screen.gameObject;
            var scroll = panel.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24;
            var viewport = Rect("Viewport", screen);
            Stretch(viewport);
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 20);
            layout.spacing = 17;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        internal static InfoCardView Card(Transform parent, string heading, string body)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CardPath), parent);
            var view = instance.GetComponent<InfoCardView>();
            view.Bind(heading, body);
            return view;
        }

        internal static Button ButtonInstance(string path, Transform parent, string label)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
            instance.name = label;
            instance.GetComponentInChildren<TMP_Text>().text = label;
            return instance.GetComponent<Button>();
        }

        internal static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            if (parent != null) rect.SetParent(parent, false);
            return rect;
        }

        internal static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        internal static void Size(RectTransform rect, float height)
        {
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = height;
        }

        private static Image PanelImage(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            image.color = color;
            return image;
        }

        internal static TMP_Text Text(string name, Transform parent, string value, float size, FontStyles style = FontStyles.Normal)
        {
            var rect = Rect(name, parent);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = ForestTheme.TextColor(name);
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }
    }
}
