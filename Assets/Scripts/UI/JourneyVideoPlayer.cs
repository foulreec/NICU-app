using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;

namespace JourneyHome.UI
{
    // Shared playback outside the screen panels for welcome and star celebrations.
    public abstract class JourneyVideoPlayer : MonoBehaviour
    {
        private string resourcePath;
        private string title;
        private string skipCaption;
        private VideoPlayer player;
        private RawImage picture;
        private AspectRatioFitter aspect;
        private TMP_Text loading;
        private Action completed;
        private GameObject previousSelection;
        private float stalledSeconds;
        private long lastFrame = -1;
        private bool paused;
        private bool resumePlayback;
        public bool IsPresenting { get; private set; }

        protected static void Present<T>(Canvas canvas, string resource, string heading, string skipText, Action onCompleted)
            where T : JourneyVideoPlayer
        {
            // A second click must not create overlapping players or completion callbacks.
            if (canvas.GetComponentInChildren<JourneyVideoPlayer>() != null) return;
            var root = new GameObject(heading, typeof(RectTransform), typeof(Image));
            root.transform.SetParent(canvas.transform, false);
            Fill((RectTransform)root.transform);
            root.GetComponent<Image>().color = ForestTheme.Background;
            JourneyVideoPlayer view = root.AddComponent<T>();
            view.resourcePath = resource;
            view.title = heading;
            view.skipCaption = skipText;
            view.completed = onCompleted;
            view.IsPresenting = true;
            view.Begin();
        }

        private void Begin()
        {
            var safe = Child("Safe Area", transform);
            safe.gameObject.AddComponent<SafeAreaLayout>();
            var viewport = Child("Video Area", safe);
            viewport.offsetMin = new Vector2(12, 84);
            viewport.offsetMax = new Vector2(-12, -12);
            var image = Child("Video", viewport);
            picture = image.gameObject.AddComponent<RawImage>();
            picture.color = Color.white;
            picture.raycastTarget = false;
            picture.enabled = false;
            aspect = image.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            loading = Label("Loading", viewport, title + "...");

            var skipRect = Child("Skip Video", safe);
            skipRect.anchorMin = new Vector2(0.5f, 0);
            skipRect.anchorMax = new Vector2(0.5f, 0);
            skipRect.pivot = new Vector2(0.5f, 0);
            skipRect.sizeDelta = new Vector2(220, 52);
            skipRect.anchoredPosition = new Vector2(0, 16);
            var background = skipRect.gameObject.AddComponent<Image>();
            background.color = ForestTheme.Button;
            var skip = skipRect.gameObject.AddComponent<Button>();
            skip.targetGraphic = background;
            skip.colors = ForestTheme.ButtonColors;
            skip.navigation = new Navigation { mode = Navigation.Mode.None };
            var caption = Label("Label", skipRect, skipCaption);
            caption.color = ForestTheme.Text;
            skip.onClick.AddListener(Skip);
            if (EventSystem.current != null)
            {
                previousSelection = EventSystem.current.currentSelectedGameObject;
                EventSystem.current.SetSelectedGameObject(skip.gameObject);
            }

            var clip = Resources.Load<VideoClip>(resourcePath);
            if (clip == null)
            {
                Debug.LogWarning(title + " video is unavailable. Continuing into the app.");
                Finish();
                return;
            }
            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.isLooping = false;
            player.waitForFirstFrame = true;
            player.renderMode = VideoRenderMode.APIOnly;
            player.audioOutputMode = VideoAudioOutputMode.Direct;
            player.clip = clip;
            player.prepareCompleted += OnPrepared;
            player.loopPointReached += OnEnded;
            player.errorReceived += OnError;
            player.Prepare();
        }

        private void OnPrepared(VideoPlayer source)
        {
            if (!IsPresenting) return;
            aspect.aspectRatio = source.height > 0 ? (float)source.width / source.height : 16f / 9f;
            picture.texture = source.texture;
            picture.enabled = true;
            loading.gameObject.SetActive(false);
            if (!paused) source.Play();
            else resumePlayback = true;
        }

        private void OnEnded(VideoPlayer source) => Finish();
        private void OnError(VideoPlayer source, string message)
        {
            Debug.LogWarning(title + " video could not play: " + message);
            Finish();
        }

        protected virtual void Update()
        {
            if (!IsPresenting || paused || player == null) return;
            if (player.frame != lastFrame)
            {
                lastFrame = player.frame;
                stalledSeconds = 0;
            }
            else stalledSeconds += Time.unscaledDeltaTime;
            if (stalledSeconds < 15) return;
            Debug.LogWarning(title + " video timed out. Continuing into the app.");
            Finish();
        }

        protected virtual void OnApplicationPause(bool isPaused)
        {
            paused = isPaused;
            if (player == null || !IsPresenting) return;
            if (isPaused)
            {
                resumePlayback = player.isPlaying;
                player.Pause();
            }
            else if (resumePlayback) player.Play();
        }

        public void Skip() => Finish();

        private void Finish()
        {
            if (!IsPresenting) return;
            IsPresenting = false;
            StopPlayer();
            picture.texture = null;
            gameObject.SetActive(false);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy
                    ? previousSelection : null);
            var callback = completed;
            completed = null;
            Destroy(gameObject);
            callback?.Invoke();
        }

        private void StopPlayer()
        {
            if (player == null) return;
            player.prepareCompleted -= OnPrepared;
            player.loopPointReached -= OnEnded;
            player.errorReceived -= OnError;
            player.Stop();
        }

        protected virtual void OnDestroy() => StopPlayer();

        private static RectTransform Child(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Fill(rect);
            return rect;
        }

        private static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static TMP_Text Label(string name, Transform parent, string value)
        {
            var label = Child(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            label.text = value;
            label.fontSize = 18;
            label.alignment = TextAlignmentOptions.Center;
            label.color = ForestTheme.Text;
            label.raycastTarget = false;
            return label;
        }
    }
}
