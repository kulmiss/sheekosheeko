using System;
using System.Threading;
using Sheeko.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace Sheeko.App
{
#pragma warning disable UAL0010, UAL0013 // OnDestroy clears Current
    /// <summary>Starts the app, owns the shared parts and switches screens. It is the only script in the scene.</summary>
    public sealed class App : MonoBehaviour
    {
        const float SaveDelay = 1.5f, SaveAgain = 20;

        [SerializeField] AssetLibrary assets;

        SaveStore _store;
        float _saveIn = -1;
        static class Background { public const int Idle = 0, Writing = 1, Failed = 2; }
        volatile int _background; // changed by the thread that writes
        bool _phoneWantsLess, _forgetOldCopies;
        GameScreen _screen;
        Action _open;
        float _curtain;
#if ENABLE_INPUT_SYSTEM
        InputAction _back;
#endif

        public static App Current { get; private set; }

        public AssetLibrary Assets => assets;
        public ContentPack Content { get; private set; }
        public SaveData Save { get; private set; }
        public SpacedReview Review { get; private set; }
        public WordPicker Picker { get; private set; }
        public SoundPlayer Sound { get; private set; }
        public Stage Stage { get; private set; }
        public Profile Child => Save.Active;
        /// <summary>Decided when a screen opens, so it never changes in the middle of one.</summary>
        public bool LessMovement { get; private set; }
        public System.Random Random { get; private set; }
        public bool ChangingScreen => _open != null;
        /// <summary>The listening game appears once every word it can ask is recorded.</summary>
        public bool CanListen => Content.GameWords.TrueForAll(w => Sound.Has(w.Audio));

        void Awake()
        {
            Current = this;
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.AutoRotation;

            assets.ForgetLookups();
            Content = assets.LoadContent();

            _store = new SaveStore(System.IO.Path.Combine(Application.persistentDataPath, "save"));
            Save = _store.Load(out var result);
            if (result != LoadResult.Fresh && _store.LastProblem != null) Debug.LogWarning("Save " + result + ": " + _store.LastProblem);

            Review = new SpacedReview(new DeviceClock());
            Random = new System.Random();
            Picker = new WordPicker(Content, Review, Random);
            _phoneWantsLess = PhoneWantsLessMovement();
            Sound = gameObject.AddComponent<SoundPlayer>();
            Sound.Prepare(assets, Save.Settings);

            BuildCanvas();
            Open<TitleScreen>();
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
#if ENABLE_INPUT_SYSTEM
            _back?.Dispose();
#endif
        }

        void BuildCanvas()
        {
            var events = new GameObject("Events", typeof(EventSystem));
            events.transform.SetParent(transform, false);
#if ENABLE_INPUT_SYSTEM
            var input = events.AddComponent<InputSystemUIInputModule>();
            if (input.actionsAsset == null) input.AssignDefaultActions();
            // Android's back button is the escape key of a second keyboard. Asking Keyboard.current misses the first press
            _back = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");
            _back.Enable();
#else
            events.AddComponent<StandaloneInputModule>();
#endif
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Stage.Width, Stage.Height);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var stage = new GameObject("Stage", typeof(RectTransform));
            stage.transform.SetParent(go.transform, false);
            Stage = stage.AddComponent<Stage>();
            Stage.Prepare();
        }

        public Phrase Phrase(string id) => Content.Phrase(id);

        /// <summary>Closes this screen and opens another at the end of the frame. Only the first request in a frame counts.</summary>
        public void Open<T>(Action<T> prepare = null) where T : GameScreen
        {
            if (_open != null) return;
            _open = () =>
            {
                Sound.Hush();
                Sound.Tune("camp_tune");
                if (_screen != null)
                {
                    _screen.gameObject.SetActive(false);
                    Destroy(_screen.gameObject);
                }
                LessMovement = Save.Settings.LessMovement || _phoneWantsLess;
                var root = Ui.Node(Stage.Content, typeof(T).Name, 0, 0, Stage.Width, Stage.Height);
                var screen = root.gameObject.AddComponent<T>();
                _screen = screen;
                prepare?.Invoke(screen);
                screen.Begin(this);
                _curtain = 1;
            };
        }

        void Update()
        {
            if (_curtain > 0)
            {
                _curtain = Mathf.Max(0, _curtain - Mathf.Min(Time.deltaTime, 0.05f) / 0.28f);
                Stage.Curtain.enabled = _curtain > 0;
                Stage.Curtain.color = Palette.Fade(Palette.Ink, _curtain);
            }
            if (_saveIn >= 0)
            {
                _saveIn -= Time.unscaledDeltaTime;
                if (_saveIn < 0) SaveInBackground();
            }
            if (_background == Background.Failed) TryAgain();
            if (BackPressed() && _screen != null && !ChangingScreen) _screen.Leave();
        }

        void LateUpdate()
        {
            if (_open == null) return;
            var open = _open;
            try { open(); }
            finally { _open = null; }
        }

        bool BackPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return _back.WasPressedThisFrame();
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        /// <summary>Saves shortly after the last change, so quick taps do not write the file again and again.</summary>
        public void SaveSoon() { if (_saveIn < 0) _saveIn = SaveDelay; } // non-stop tapping must not put the save off

        void SaveNow()
        {
            _saveIn = -1;
            _background = Background.Idle; // whatever is still being written is older than this
            var saved = _forgetOldCopies ? _store.SaveAndForgetOldCopies(Save) : _store.Save(Save);
            if (saved) _forgetOldCopies = false; else TryAgain();
        }

        void TryAgain()
        {
            _background = Background.Idle;
            if (_saveIn < 0) _saveIn = SaveAgain; // the phone may be full for a moment only, and the child may change nothing more
            Debug.LogWarning("Could not save: " + _store.LastProblem);
        }

        // waiting for the disk of a slow phone would stop the picture for a moment, right under the child's finger
        void SaveInBackground()
        {
            if (_forgetOldCopies || _background == Background.Writing) { SaveNow(); return; }
            var write = _store.Prepare(Save);
            _background = Background.Writing;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                var saved = write();
                Interlocked.CompareExchange(ref _background, saved ? Background.Idle : Background.Failed, Background.Writing);
            });
        }

        public void AddChild(string nickname, string avatar)
        {
            Save.AddProfile(nickname, avatar, Content.StarterStickers);
            SaveSoon();
        }

        public void ChooseChild(Profile child)
        {
            Save.ActiveId = child.Id;
            SaveSoon();
        }

        /// <summary>Removes the child from memory and from every file at once.</summary>
        public void DeleteChild()
        {
            if (Child == null) return;
            Save.Delete(Child);
            _forgetOldCopies = true;
            SaveNow();
        }

        void OnApplicationPause(bool paused) { if (paused) SaveIfNeeded(); }
        void OnApplicationQuit() { SaveIfNeeded(); }
        // the system may stop the app at any moment now, so this waits until everything is on the disk
        void SaveIfNeeded() { if (_saveIn >= 0 || _background != Background.Idle) SaveNow(); }

        public void ToggleSound()
        {
            Save.Settings.Sound = !Save.Settings.Sound;
            Sound.Apply(Save.Settings);
            SaveSoon();
        }

        static bool PhoneWantsLessMovement()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
                using (var settings = new AndroidJavaClass("android.provider.Settings$Global"))
                    return settings.CallStatic<float>("getFloat", resolver, "animator_duration_scale", 1f) == 0;
            }
            catch (AndroidJavaException e)
            {
                Debug.LogWarning("Could not read the animation setting: " + e.Message);
                return false;
            }
#else
            return false;
#endif
        }
    }

    /// <summary>One full screen. It is built in code when it opens and destroyed when it closes.</summary>
    public abstract class GameScreen : MonoBehaviour
    {
        protected App App { get; private set; }
        protected Motion Motion { get; private set; }
        protected RectTransform Root { get; private set; }

        internal void Begin(App app)
        {
            App = app;
            Root = (RectTransform)transform;
            Motion = gameObject.AddComponent<Motion>();
            Motion.Less = app.LessMovement;
            Build();
        }

        protected abstract void Build();

        /// <summary>Goes to the screen before this one.</summary>
        public abstract void Back();

        Action _owed;

        /// <summary>The back button on the screen and on the phone. A child who leaves a finished game at once still gets the sticker.</summary>
        internal void Leave() { if (_owed != null) _owed(); else Back(); }

        /// <summary>The game is finished, so the sticker is certain from now on.</summary>
        protected void Owe(string preferredSticker, Action again) { _owed = () => Reward(preferredSticker, again); }

        /// <summary>Gives the sticker after a moment to look at the finished game.</summary>
        protected void RewardSoon(float seconds, string preferredSticker, Action again)
        {
            Owe(preferredSticker, again);
            Motion.After(seconds, Leave);
        }

        /// <summary>The sound button, and a back button unless this is the first screen. Call it last, so they are on top.</summary>
        protected void AddBar(string backIcon)
        {
            if (backIcon != null) Ui.RoundButton(Root, backIcon, 24, 24, 96, 84, Palette.Cream, Palette.Ink, Leave);
            TapTarget sound = null;
            sound = Ui.RoundButton(Root, SoundIcon(), 1160, 24, 96, 84, Palette.Cream, Palette.Ink, () =>
            {
                App.ToggleSound();
                sound.Icon.sprite = App.Assets.Sprite(SoundIcon());
                App.Sound.Play("good");
            });
        }

        /// <summary>The way to the grown-ups' area. A sum guards it.</summary>
        protected void AddAdultButton(Color back, Color ink) => Ui.RoundButton(Root, "icon_adult", 1048, 24, 96, 84, back, ink, () => App.Open<GateScreen>(s => s.FromHome = this is HomeScreen));

        /// <summary>Gives a sticker and shows it. again starts the same thing once more.</summary>
        protected void Reward(string preferredSticker, Action again)
        {
            if (App.ChangingScreen) return; // or a sticker would be given and never shown
            var sticker = Rewards.Give(App.Child, App.Content, preferredSticker);
            App.SaveSoon();
            App.Open<RewardScreen>(s => { s.Sticker = sticker; s.Again = again; });
        }

        string SoundIcon() => App.Save.Settings.Sound ? "icon_sound" : "icon_mute";
    }
}
