using System.Collections.Generic;
using Sheeko.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Sheeko.App
{
#pragma warning disable UAL0010, UAL0013 // the lists never change
    /// <summary>
    /// The camel run. The camel gallops from day into night and stops at five places. At each one the child hears a word,
    /// or sees its picture while it has no recording, and taps the balloon with that picture. The camel leaps, the balloon bursts and a friend joins the caravan.
    /// </summary>
    public sealed class CaravanScreen : GameScreen
    {
        enum Step { Running, Showing, Asking, Leaping, Arriving }

        sealed class Balloon
        {
            public string WordId;
            public TapTarget Button;
            public CanvasGroup Group;
            public Vector2 Spot;
            public bool Out;
        }

        const float CamelX = 390, CamelY = 290, CamelSize = 270, BalloonSize = 184;
        const float AskAgainAfter = 9;

        static readonly Vector2[] Spots = { new Vector2(668, 286), new Vector2(874, 150), new Vector2(1066, 300) };
        static readonly string[] SkyAtStop = { "day", "day", "dusk", "dusk", "night" };
        static readonly KeyValuePair<string, float>[] Friends =
        {
            new KeyValuePair<string, float>("word_ri", 128), new KeyValuePair<string, float>("word_bisad", 112), new KeyValuePair<string, float>("word_diin", 116),
            new KeyValuePair<string, float>("word_libaax", 134), new KeyValuePair<string, float>("word_shimbir", 96)
        };

        WordGame _game;
        Land _land;
        Step _step;
        Sparkles _sparkles;

        RectTransform _camel, _body;
        readonly RectTransform[] _legs = new RectTransform[4];
        Vector2 _leap;
        float _hop, _stride, _gallop;
        readonly List<RectTransform> _friends = new List<RectTransform>();
        readonly List<float> _friendJoin = new List<float>();

        readonly List<Balloon> _balloons = new List<Balloon>();
        TapTarget _ask;
        RectTransform _askRect;
        Image _askPicture, _askIcon;
        Ui.Pair _askText, _message;
        Motion.Job _hopJob;
        float _quiet;

        protected override void Build()
        {
            _game = new WordGame(App.Child, App.Picker, App.Review, null, w => !App.Sound.Has(w.Audio));
            _land = Land.Create(Root, Motion, SkyAtStop[0]);
            BuildCamel();
            BuildAsk();
            Ui.Raised(Root, Palette.Cream, Palette.Shade, 400, 612, 480, 92, 34, 8);
            _message = Ui.TwoLines(Root, App.Assets.titleFont, 38, 21, Palette.Ink, 420, 620, 440, 78);
            _sparkles = Sparkles.Create(Root);
            AddBar("icon_back");
            Run(1.9f);
        }

        void BuildCamel()
        {
            var b = Ui.Button(Root, "Camel", CamelX, CamelY, CamelSize, CamelSize, Hop, "leap");
            _camel = (RectTransform)b.transform;
            Ui.Picture(b.Body, "circle", 30, 240, 205, 22, Palette.Fade(Palette.Ink, 0.2f));
            _body = Ui.Node(b.Body, "Gallop", 0, 0, CamelSize, CamelSize);
            // the drawing is 200 wide; legs turn at the hip
            const float k = CamelSize / 200;
            var dark = Palette.Hex(0xb86a33);
            var light = Palette.Hex(0xe39a50);
            _legs[0] = Leg(56 * k, 116 * k, dark);
            _legs[1] = Leg(122 * k, 116 * k, dark);
            _legs[2] = Leg(74 * k, 116 * k, light);
            _legs[3] = Leg(138 * k, 114 * k, light);
            Ui.Drawing(_body, "camel_body", 0, 0, CamelSize, CamelSize);
        }

        RectTransform Leg(float x, float y, Color colour)
        {
            const float w = 15 * CamelSize / 200, h = 72 * CamelSize / 200;
            var rt = Ui.Box(_body, colour, x, y, w, h, w / 2).rectTransform;
            rt.pivot = new Vector2(0.5f, 0.94f);
            rt.anchoredPosition = new Vector2(x + w / 2, -(y + h * 0.06f));
            return rt;
        }

        void BuildAsk()
        {
            _ask = Ui.Button(Root, "Ask", 380, 24, 520, 112, () => { _quiet = 0; SayTarget(); }, "tick");
            _askRect = (RectTransform)_ask.transform;
            Ui.Raised(_ask.Body, Palette.Cream, Palette.Shade, 0, 0, 520, 112, 40, 9);
            _askIcon = Ui.Picture(_ask.Body, "icon_sound", 34, 26, 60, 60, Palette.DeepTeal);
            _askPicture = Ui.Drawing(_ask.Body, "word_geel", 20, 8, 96, 96);
            _askText = Ui.TwoLines(_ask.Body, App.Assets.boldFont, 56, 22, Palette.Ink, 124, 6, 376, 98);
            _ask.gameObject.SetActive(false);
        }

        // ---------- the journey

        void Run(float seconds)
        {
            _step = Step.Running;
            _message.Set(App.Phrase("run"));
            App.Sound.Say(App.Phrase("run").Audio);
            _land.Scroll(1);
            Motion.After(seconds, Halt);
        }

        void Halt()
        {
            _land.Scroll(0);
            var round = _game.NextRound();
            App.SaveSoon();
            if (!round.IsNewWord) { Ask(); return; }
            // a word the child has never met: show it before asking for it
            _step = Step.Showing;
            _message.Set(App.Phrase("new_word"));
            ShowAsk(true);
            var length = SayTarget();
            Motion.After(Mathf.Max(2.2f, length + 0.6f), Ask);
        }

        void Ask()
        {
            _step = Step.Asking;
            _quiet = 0;
            _message.Set(App.Phrase("tap"));
            var wasOpen = _ask.gameObject.activeSelf;
            ShowAsk(_game.Round.Helped);
            var options = _game.Round.Options;
            for (var i = 0; i < options.Count; i++) AddBalloon(options[i], Spots[i], i * 0.1f);
            if (!wasOpen) SayTarget();
        }

        void ShowAsk(bool withPicture)
        {
            var w = _game.Round.Target;
            var opened = !_ask.gameObject.activeSelf;
            _ask.gameObject.SetActive(true);
            _askPicture.enabled = withPicture;
            _askIcon.enabled = !withPicture;
            if (withPicture) _askPicture.sprite = App.Assets.Sprite(w.Art);
            _askText.Set(w.Somali, w.English);
            if (!opened || App.LessMovement) return;
            _askRect.localScale = new Vector3(0.6f, 0.6f, 1); // the movement starts in the next frame
            Motion.Play(0.3f, t => { var k = 0.6f + 0.4f * t; _askRect.localScale = new Vector3(k, k, 1); }, Ease.Back);
        }

        float SayTarget() => App.Sound.Say(_game.Round.Target.Audio);

        void AddBalloon(Word word, Vector2 spot, float delay)
        {
            var b = new Balloon { WordId = word.Id, Spot = spot };
            b.Button = Ui.Button(Root, word.Id, spot.x, spot.y, BalloonSize, BalloonSize, () => Choose(b));
            b.Group = b.Button.gameObject.AddComponent<CanvasGroup>();
            // under the bar and the sparkles
            b.Button.transform.SetSiblingIndex(_askRect.GetSiblingIndex());
            var body = b.Button.Body;
            Ui.Picture(body, "circle", 0, 8, BalloonSize, BalloonSize, Palette.Shade);
            Ui.Picture(body, "circle", 0, 0, BalloonSize, BalloonSize, Color.white);
            Ui.Picture(body, "circle", 7, 7, BalloonSize - 14, BalloonSize - 14, Palette.Cream);
            Ui.Drawing(body, word.Art, 27, 25, 130, 130);
            Idle.Add(body, Idle.Kind.Bob, 2.6f, spot.x);
            _balloons.Add(b);
            if (App.LessMovement) return;
            var rt = (RectTransform)b.Button.transform;
            rt.localScale = Vector3.zero;
            Motion.Play(0.35f, t => { if (rt != null) rt.localScale = new Vector3(t, t, 1); }, Ease.Back, delay);
        }

        void Choose(Balloon b)
        {
            if (_step != Step.Asking) return;
            _quiet = 0;
            var result = _game.Choose(b.WordId);
            if (result == Choice.Ignored) return;
            App.SaveSoon();
            if (result == Choice.Right) { Leap(b); return; }

            App.Sound.Play("soft");
            b.Out = true;
            _message.Set(App.Phrase("again_try"));
            var body = b.Button.Body;
            var group = b.Group;
            Motion.Play(0.45f, t =>
            {
                if (body == null) return;
                body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 5 * Mathf.PI) * 10 * (1 - t));
                group.alpha = 1 - 0.6f * t;
            }, Ease.Linear);
            foreach (var other in _balloons)
                if (other.WordId == _game.Round.Target.Id && other.Button.GetComponent<Idle>() == null) Idle.Add(other.Button, Idle.Kind.Pulse, 0.9f);
            Motion.After(0.7f, () => { if (_step == Step.Asking) SayTarget(); });
        }

        void Leap(Balloon b)
        {
            _step = Step.Leaping;
            if (_game.Finished) Owe("shimbir", () => App.Open<CaravanScreen>());
            _hopJob?.Stop();
            _hop = 0;
            App.Sound.Play("leap");
            foreach (var other in _balloons)
            {
                if (other == b) continue;
                var group = other.Group;
                var from = group.alpha;
                Motion.Play(0.25f, t => { if (group != null) group.alpha = from * (1 - t); });
            }
            var target = new Vector2(b.Spot.x - 432, -(b.Spot.y - 262));
            Motion.Play(0.45f, t => _leap = target * t, Ease.Out);
            Motion.After(0.32f, () =>
            {
                App.Sound.Play("good");
                _sparkles.Burst(b.Spot.x + BalloonSize / 2, b.Spot.y + BalloonSize / 2, 14);
                if (b.Button != null) b.Button.gameObject.SetActive(false);
            });
            Motion.Play(0.4f, t => _leap = target * (1 - t), Ease.In, 0.75f, JoinAndGo);
        }

        void JoinAndGo()
        {
            foreach (var b in _balloons) if (b.Button != null) Destroy(b.Button.gameObject);
            _balloons.Clear();
            _ask.gameObject.SetActive(false);
            AddFriend(_game.Reached - 1);
            if (_game.Finished) { Arrive(); return; }
            _land.ChangeSky(SkyAtStop[Mathf.Min(_game.Reached, SkyAtStop.Length - 1)], 1.2f);
            Run(1.5f);
        }

        void AddFriend(int i)
        {
            var f = Friends[i % Friends.Length];
            var img = Ui.Drawing(Root, f.Key, FriendX(i), 556 - f.Value, f.Value, f.Value);
            img.transform.SetSiblingIndex(_camel.GetSiblingIndex());
            _friends.Add(img.rectTransform);
            _friendJoin.Add(App.LessMovement ? 0 : 1);
            _sparkles.Burst(FriendX(i) + f.Value / 2, 500, 6);
        }

        static float FriendX(int i) => 322 - i * 84;

        void Arrive()
        {
            _step = Step.Arriving;
            _message.Set(App.Phrase("arrived"));
            _land.ChangeSky("night", 1.2f);
            _land.Scroll(1);

            // the camp rolls in from the right as the caravan slows down
            var camp = Ui.Node(Root, "Camp", 0, 0, Stage.Width, Stage.Height);
            camp.SetSiblingIndex(_land.transform.GetSiblingIndex() + 1);
            Ui.Picture(camp, "glow", 700, 330, 420, 360, Palette.Ember);
            Ui.Drawing(camp, "aqal", 930, 270, 320, 291);
            Ui.Drawing(camp, "ayeeyo", 800, 330, 180, 225);
            Idle.Add(Ui.Drawing(camp, "fire", 690, 430, 130, 130), Idle.Kind.Flicker, 0.9f);
            var home = camp.anchoredPosition;
            camp.anchoredPosition = home + new Vector2(1100, 0);
            Motion.Play(2, t => camp.anchoredPosition = home + new Vector2(1100 * (1 - t), 0), Ease.Out);
            Motion.After(1.4f, () => _land.Scroll(0));
            Motion.After(1.9f, () =>
            {
                App.Sound.Play("yay");
                App.Sound.Say(App.Phrase("arrived").Audio);
                _sparkles.Burst(525, 330, 20);
            });
            Motion.After(4, Leave);
        }

        // ---------- movement

        /// <summary>Tapping the camel makes it hop, at any time. It never changes the game.</summary>
        void Hop()
        {
            if (_step == Step.Leaping) return;
            _hopJob?.Stop();
            _hopJob = Motion.Play(0.45f, t => _hop = 70 * Ease.Arc(t), Ease.Linear, 0, () => _hop = 0);
        }

        void Update()
        {
            var dt = Mathf.Min(Time.deltaTime, 0.05f);
            var running = _land.GroundSpeed > 60;
            _gallop = Mathf.MoveTowards(_gallop, running ? 1 : 0, dt * 6);
            var less = App.LessMovement;
            if (_gallop > 0)
            {
                var before = Mathf.FloorToInt(_stride * 2);
                _stride += dt * 2.3f;
                if (running && Mathf.FloorToInt(_stride * 2) != before) App.Sound.Play("hoof", 0.5f);
            }
            var swing = Mathf.Sin(_stride * 2 * Mathf.PI) * _gallop * (less ? 0.35f : 1);
            _legs[0].localRotation = _legs[3].localRotation = Quaternion.Euler(0, 0, 26 * swing);
            _legs[1].localRotation = _legs[2].localRotation = Quaternion.Euler(0, 0, -26 * swing);
            var bounce = less ? 0 : Mathf.Abs(Mathf.Cos(_stride * 2 * Mathf.PI)) * 18 * _gallop;
            _body.anchoredPosition = new Vector2(CamelSize / 2, -CamelSize / 2 + bounce);
            _camel.anchoredPosition = Ui.Centre(CamelX, CamelY, CamelSize, CamelSize) + _leap + new Vector2(0, _hop);
            _camel.localRotation = Quaternion.Euler(0, 0, Mathf.Clamp(_leap.magnitude / 30, 0, 14));

            for (var i = 0; i < _friends.Count; i++)
            {
                _friendJoin[i] = Mathf.MoveTowards(_friendJoin[i], 0, dt * 2);
                var size = _friends[i].sizeDelta.x;
                var up = less ? 0 : Mathf.Abs(Mathf.Sin(_stride * 2 * Mathf.PI + i * 0.9f)) * 24 * _gallop;
                // new friends drop in from above
                _friends[i].anchoredPosition = Ui.Centre(FriendX(i), 556 - size, size, size) + new Vector2(0, up + 420 * _friendJoin[i] * _friendJoin[i]);
            }

            if (_step != Step.Asking) return;
            _quiet += dt;
            if (_quiet < AskAgainAfter) return;
            _quiet = 0;
            SayTarget();
            Motion.Play(0.6f, t => _askRect.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 4 * Mathf.PI) * 4 * (1 - t)), Ease.Linear);
        }

        public override void Back() { App.Open<GamesScreen>(); }
    }
}
