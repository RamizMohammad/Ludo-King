// Entry point. Builds the camera, event system and canvas from code, so the scene can stay empty:
// press Play in any scene and the game starts.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ludo
{
    public class App : MonoBehaviour
    {
        public static App I { get; private set; }

        public Canvas Canvas { get; private set; }
        public RectTransform SafeRoot { get; private set; }
        public RectTransform PageLayer { get; private set; }
        public RectTransform OverlayLayer { get; private set; }
        public RectTransform ToastLayer { get; private set; }
        public Navigator Nav { get; private set; }

        /// <summary>The match the game screen is playing (kept so Play Again can reuse its setup).</summary>
        public static MatchSetup LastSetup;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("Ludo App");
            DontDestroyOnLoad(go);
            go.AddComponent<App>();
        }

        void Awake()
        {
            if (I != null && I != this)
            {
                Destroy(gameObject);
                return;
            }
            I = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
#if !(ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER)
            Input.multiTouchEnabled = false;
#endif

            gameObject.AddComponent<TweenRunner>();
            AudioFx.Init(gameObject);
            BuildCamera();
            BuildEventSystem();
            BuildCanvas();

            Session.LoadCached();
            LastSetup = MatchSetup.FromJson(Prefs.LastSetup);
            Nav = new Navigator(PageLayer);
            Nav.SetRoot(new SplashPage(), Transition.None);
        }

        void BuildCamera()
        {
            if (Camera.main != null)
            {
                Camera.main.backgroundColor = Theme.Navy;
                return;
            }
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Theme.Navy;
            cam.orthographic = true;
            cam.cullingMask = 0;
            DontDestroyOnLoad(cam.gameObject);
        }

        void BuildEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
            DontDestroyOnLoad(es);
        }

        void BuildCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform));
            go.layer = 5;
            DontDestroyOnLoad(go);
            Canvas = go.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.pixelPerfect = false;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(390, 844);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referencePixelsPerUnit = 100;
            go.AddComponent<GraphicRaycaster>();

            // Full-bleed backdrop (behind the safe area) so notches show the page colour.
            var backdrop = UI.Img(go.transform, null, Theme.Navy, "backdrop");
            UI.Fill(backdrop.rectTransform);

            SafeRoot = UI.Node(go.transform, "safe-area");
            UI.Fill(SafeRoot);
            SafeRoot.gameObject.AddComponent<SafeArea>().Apply();

            PageLayer = UI.Fill(UI.Node(SafeRoot, "pages"));
            OverlayLayer = UI.Fill(UI.Node(SafeRoot, "overlays"));
            ToastLayer = UI.Fill(UI.Node(SafeRoot, "toasts"));
            PageLayer.gameObject.AddComponent<RectMask2D>();
        }

        /// <summary>Colour behind notches and the system bars; pages call this to match their top colour.</summary>
        public void SetBackdrop(Color c)
        {
            var img = Canvas.transform.Find("backdrop")?.GetComponent<Image>();
            if (img != null) img.color = c;
        }

        void Update()
        {
            if (BackPressed()) Nav?.Back();
            Nav?.Tick(Time.unscaledDeltaTime);
        }

        static bool BackPressed()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var kb = UnityEngine.InputSystem.Keyboard.current;
            return kb != null && kb.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused && Session.Online) RefreshQuietly();
        }

        async void RefreshQuietly()
        {
            try { await Session.Refresh(); }
            catch (System.Exception) { }
        }
    }
}
