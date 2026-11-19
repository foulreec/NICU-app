using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using JourneyHome.Data;
using JourneyHome.Managers;
using UnityEditor;
using UnityEngine;

namespace JourneyHome.Editor
{
    // Read-only browser: never saves a profile, starts a connection, or exports records.
    public sealed class InfantCareDatabaseWindow : EditorWindow
    {
        private sealed class Row
        {
            public string key;
            public string[] cells;
            public string details;
        }

        private static readonly string[] Tabs = { "Babies", "Progress updates", "NICU content" };
        private CareDatabase database = new CareDatabase();
        private List<NicuContent> content = new List<NicuContent>();
        private bool liveSession;
        private int tab;
        private string search = "";
        private string selectedKey;
        private string sourceLabel;
        private string error;
        private Vector2 tableScroll;
        private Vector2 detailScroll;
        private double nextRefresh;

        [MenuItem("Journey Home/Database/View Tables")]
        public static void Open()
        {
            var window = GetWindow<InfantCareDatabaseWindow>("NICU Database");
            window.minSize = new Vector2(780, 480);
            window.Show();
        }

        private void OnEnable()
        {
            liveSession = EditorApplication.isPlaying;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            Reload();
        }

        private void OnDisable() => EditorApplication.playModeStateChanged -= OnPlayModeChanged;

        private void OnPlayModeChanged(PlayModeStateChange state)
        {
            // Clear any cloud-session rows as soon as Play mode ends.
            database = new CareDatabase(); content.Clear(); selectedKey = null;
            liveSession = state == PlayModeStateChange.EnteredPlayMode;
            if (state == PlayModeStateChange.EnteredPlayMode || state == PlayModeStateChange.EnteredEditMode) Reload();
            Repaint();
        }

        private void OnInspectorUpdate()
        {
            if (!liveSession || !EditorApplication.isPlaying || EditorApplication.timeSinceStartup < nextRefresh) return;
            nextRefresh = EditorApplication.timeSinceStartup + 1;
            Reload();
        }

        private void Reload()
        {
            error = null;
            database = new CareDatabase(); content = new List<NicuContent>();
            try
            {
                if (liveSession)
                {
                    var session = EditorApplication.isPlaying ?
                        UnityEngine.Object.FindAnyObjectByType<InfantCareSession>(FindObjectsInactive.Include) : null;
                    if (session == null)
                    {
                        sourceLabel = "No active app session. Press Play in the JourneyHome scene, or choose Local demo file.";
                    }
                    else
                    {
                        database = session.Database;
                        content = session.Content.ToList();
                        sourceLabel = session.IsCloud ? "Live signed-in Firebase session • records already loaded by the app" :
                            "Live local demo session • fictional baby records";
                    }
                }
                else
                {
                    string path = Path.Combine(Application.persistentDataPath, "JourneyHome.CareDemo.v1.json");
                    database = new LocalCareRepository(path).Load();
                    var stages = AssetDatabase.FindAssets("t:DevelopmentStage")
                        .Select(AssetDatabase.GUIDToAssetPath)
                        .Select(AssetDatabase.LoadAssetAtPath<DevelopmentStage>)
                        .OrderBy(stage => stage.MinimumWeeks);
                    content = NicuContentCatalog.CreateDrafts(stages);
                    sourceLabel = "Local demo: " + path;
                }
            }
            catch (Exception)
            {
                database = new CareDatabase(); content.Clear();
                error = "The selected data could not be read. No records have been changed. Check the app's save status.";
            }
            Repaint();
        }

        private void OnGUI()
        {
            GUILayout.Space(8);
            EditorGUILayout.LabelField("NICU database tables", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Read-only view. Select a row to inspect and copy its values.", EditorStyles.miniLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                int source = EditorGUILayout.Popup("Data source", liveSession ? 1 : 0,
                    new[] { "Local demo file", "Live app session (Play mode)" });
                if (EditorGUI.EndChangeCheck())
                { liveSession = source == 1; selectedKey = null; Reload(); }
                if (GUILayout.Button("Refresh", GUILayout.Width(85))) Reload();
            }
            EditorGUILayout.HelpBox(error ?? sourceLabel ?? "Choose a data source.", error == null ? MessageType.Info : MessageType.Warning);
            EditorGUILayout.LabelField(database.infants.Count + " babies   •   " + database.infants.Sum(baby => baby.updates.Count) +
                " updates   •   " + content.Count + " content items", EditorStyles.miniLabel);
            int chosenTab = GUILayout.Toolbar(tab, Tabs);
            if (chosenTab != tab)
            { tab = chosenTab; selectedKey = null; tableScroll = detailScroll = Vector2.zero; }
            search = EditorGUILayout.TextField("Search all columns", search);

            List<Row> rows = Rows();
            var visible = rows.Where(row => string.IsNullOrEmpty(search) ||
                row.cells.Any(cell => cell.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
            string[] headings;
            float[] widths;
            if (tab == 0)
            {
                headings = new[] { "Nickname", "Week", "Breathing", "Feeding", "Updates", "Baby ID", "Owner", "Caregivers" };
                widths = new[] { 160f, 60, 185, 190, 70, 265, 220, 300 };
            }
            else if (tab == 1)
            {
                headings = new[] { "Baby", "Track", "Status", "Effective (UTC)", "Recorded (UTC)", "Source", "Recorded by", "Update ID" };
                widths = new[] { 150f, 100, 190, 180, 180, 150, 220, 265 };
            }
            else
            {
                headings = new[] { "Title", "Age (weeks)", "Breathing filter", "Feeding filter", "Publication", "Version", "Content ID" };
                widths = new[] { 300f, 100, 230, 230, 105, 65, 240 };
            }

            tableScroll = EditorGUILayout.BeginScrollView(tableScroll, GUILayout.ExpandHeight(true));
            DrawLine(headings, widths, true, null);
            foreach (var row in visible) DrawLine(row.cells, widths, false, row.key);
            if (visible.Count == 0)
                GUILayout.Label(rows.Count == 0 ?
                    "No records yet. Press Play, open My baby's journey, and add a fictional baby. NICU content is available in its tab." :
                    "No rows match your search.", EditorStyles.wordWrappedLabel);
            EditorGUILayout.EndScrollView();

            EditorGUILayout.LabelField(visible.Count + " of " + rows.Count + " rows", EditorStyles.miniLabel);
            var selected = rows.Find(row => row.key == selectedKey);
            EditorGUILayout.LabelField("Selected row", EditorStyles.boldLabel);
            detailScroll = EditorGUILayout.BeginScrollView(detailScroll, GUILayout.Height(155));
            string details = selected?.details ?? "Select a row above to see its full values here.";
            var style = new GUIStyle(EditorStyles.wordWrappedLabel) { richText = false };
            EditorGUILayout.SelectableLabel(details, style,
                GUILayout.Height(Math.Max(130, style.CalcHeight(new GUIContent(details), Math.Max(100, position.width - 40)))));
            EditorGUILayout.EndScrollView();
        }

        private void DrawLine(string[] values, float[] widths, bool header, string key)
        {
            Rect rect = GUILayoutUtility.GetRect(widths.Sum(), 25, GUILayout.Width(widths.Sum()), GUILayout.Height(25));
            if (header || key == selectedKey)
                EditorGUI.DrawRect(rect, header ? new Color(0.25f, 0.30f, 0.28f, 0.35f) : new Color(0.25f, 0.55f, 0.40f, 0.30f));
            if (!header && GUI.Button(rect, GUIContent.none, GUIStyle.none))
            { selectedKey = key; detailScroll = Vector2.zero; }
            float x = rect.x;
            var style = new GUIStyle(header ? EditorStyles.boldLabel : EditorStyles.label)
            { clipping = TextClipping.Clip, richText = false };
            for (int index = 0; index < values.Length; index++)
            {
                GUI.Label(new Rect(x + 6, rect.y + 3, widths[index] - 12, 20), new GUIContent(values[index], values[index]), style);
                x += widths[index];
            }
        }

        private List<Row> Rows()
        {
            var rows = new List<Row>();
            foreach (var baby in database.infants)
            {
                if (tab == 0)
                {
                    string[] cells = { baby.profile.nickname, baby.profile.developmentalWeek == 0 ? "Unknown" : baby.profile.developmentalWeek.ToString(),
                        CareStates.Label(baby.CurrentState("breathing")), CareStates.Label(baby.CurrentState("feeding")),
                        baby.updates.Count.ToString(), baby.profile.id, baby.profile.ownerId, string.Join(", ", baby.profile.caregiverIds) };
                    rows.Add(new Row { key = baby.profile.id, cells = cells,
                        details = "Nickname: " + cells[0] + "\nWeek: " + cells[1] + "\nBreathing: " + cells[2] + "\nFeeding: " + cells[3] +
                            "\nBaby ID: " + cells[5] + "\nOwner: " + cells[6] + "\nCaregivers: " + cells[7] });
                }
                else if (tab == 1)
                {
                    foreach (var update in baby.updates)
                    {
                        string[] cells = { baby.profile.nickname, update.track, CareStates.Label(update.state), FormatTime(update.effectiveAtUtc),
                            FormatTime(update.recordedAtUtc), update.source, update.recordedBy, update.id };
                        rows.Add(new Row { key = baby.profile.id + "/" + update.id, cells = cells,
                            details = "Baby: " + cells[0] + "\nBaby ID: " + baby.profile.id + "\nTrack: " + update.track +
                                "\nState code: " + update.state + "\nEffective: " + update.effectiveAtUtc + "\nRecorded: " + update.recordedAtUtc +
                                "\nSource: " + update.source + "\nRecorded by: " + update.recordedBy + "\nUpdate ID: " + update.id });
                    }
                }
            }
            if (tab == 1) rows = rows.OrderByDescending(row => row.cells[3], StringComparer.Ordinal).ToList();
            if (tab == 2)
            {
                foreach (var item in content)
                {
                    string age = item.minimumWeeks == 0 && item.maximumWeeks == 0 ? "Any" :
                        (item.minimumWeeks == 0 ? "Any" : item.minimumWeeks.ToString()) + "–" +
                        (item.maximumWeeks == 0 ? "Any" : item.maximumWeeks.ToString());
                    rows.Add(new Row { key = item.id, cells = new[] { item.title, age,
                        Filter(item.breathingStates), Filter(item.feedingStates), item.published ? "Published" : "Draft", item.version.ToString(), item.id },
                        details = item.title + "\nID: " + item.id + " • Version: " + item.version + " • " + (item.published ? "Published" : "Draft") +
                            "\nAge: " + age + "\nBreathing: " + Filter(item.breathingStates) + "\nFeeding: " + Filter(item.feedingStates) +
                            "\n\n" + item.body + "\n\nSource: " + item.sourceNote });
                }
            }
            return rows;
        }

        private static string Filter(string[] states) => states.Length == 0 ? "Any" : string.Join(", ", states);
        private static string FormatTime(string value) => DateTimeOffset.TryParse(value, out var date) ?
            date.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss") : value;
    }
}
