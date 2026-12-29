using System.Collections.Generic;
using Sheeko.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Sheeko.App
{
    /// <summary>Count the stars in order. Joined together they turn into a picture.</summary>
    public sealed class StarsScreen : GameScreen
    {
        const float SkyX = 390, SkyY = 78, Scale = 2.6f, StarSize = 92;

        StarGame _game;
        RectTransform _sky, _side;
        LineDrawing _drawing;
        LineDrawing.Line _line;
        readonly List<Image> _stars = new List<Image>();
        readonly List<TapTarget> _buttons = new List<TapTarget>();
        Text _digit;
        Ui.Pair _number;
        Sparkles _sparkles;

        protected override void Build()
        {
            Land.Create(Root, Motion, "night");
            _game = new StarGame(App.Content, App.Child, App.Review, App.Random);
            Ui.TwoLines(Root, App.Assets.titleFont, 44, 22, Palette.Cream, 140, 26, 380, 86, TextAnchor.MiddleLeft).Set(App.Phrase("stars"));
            _drawing = Ui.Lines(Root, 0, 0, Stage.Width, Stage.Height, Palette.Gold);
            _line = _drawing.Add(9);
            _sky = Ui.Node(Root, "Sky", 0, 0, Stage.Width, Stage.Height);
            _side = Ui.Node(Root, "Side", 0, 0, Stage.Width, Stage.Height);
            _sparkles = Sparkles.Create(Root);
            AddBar("icon_back");
            ShowPicture();
        }

        static Vector2 Place(Point p) => new Vector2(SkyX + p.X * Scale, SkyY + p.Y * Scale);

        void ShowPicture()
        {
            Clear(_sky);
            Clear(_side);
            _stars.Clear();
            _buttons.Clear();
            _line.Points.Clear();
            _drawing.Redraw();
            var points = _game.Picture.Points;
            for (var i = 0; i < points.Length; i++)
            {
                var index = i;
                var p = Place(points[i]);
                var b = Ui.Button(_sky, "star " + (i + 1), p.x - StarSize / 2, p.y - StarSize / 2, StarSize, StarSize, () => Tap(index), null);
                b.GetComponent<HitArea>().raycastPadding = Vector4.zero;
                _stars.Add(Ui.Picture(b.Body, "star", 0, 0, StarSize, StarSize, Palette.Fade(Color.white, 0.6f)));
                Ui.Label(b.Body, (i + 1).ToString(), App.Assets.titleFont, 40, Palette.Ink, 0, 4, StarSize, StarSize);
                _buttons.Add(b);
                Ui.PopIn(Motion, (RectTransform)b.transform, i * 0.06f);
            }
            _digit = Ui.Label(_side, "", App.Assets.titleFont, 190, Palette.Gold, 950, 210, 290, 200);
            _number = Ui.TwoLines(_side, App.Assets.boldFont, 54, 26, Palette.Cream, 950, 420, 290, 110);
            Hint();
        }

        /// <summary>The next star glows a little.</summary>
        void Hint()
        {
            if (_game.PictureDone) return;
            _stars[_game.Count].color = Color.white; // still shows with less movement
            Idle.Add(_stars[_game.Count], Idle.Kind.Pulse, 1.4f);
        }

        void Tap(int star)
        {
            var result = _game.Tap(star);
            switch (result)
            {
                case StarResult.Ignored:
                    return;
                case StarResult.NotYet:
                    App.Sound.Play("soft");
                    Ui.Shake(Motion, _buttons[star].Body);
                    return;
            }
            App.SaveSoon();
            App.Sound.Play("star");
            var n = _game.Number;
            App.Sound.Say(n.Audio);
            _stars[star].color = Color.white;
            foreach (var idle in _stars[star].GetComponents<Idle>()) { idle.enabled = false; Destroy(idle); }
            _stars[star].rectTransform.localScale = Vector3.one;
            var p = Place(_game.Picture.Points[star]);
            _line.Points.Add(p);
            _drawing.Redraw();
            _sparkles.Burst(p.x, p.y, 6);
            _digit.text = _game.Count.ToString();
            _number.Set(n.Somali, n.English);
            Ui.PopIn(Motion, _digit.rectTransform);
            if (result != StarResult.PictureDone) { Hint(); return; }
            Motion.After(1.1f, Reveal);
            if (_game.IsLast) Owe("nal", () => App.Open<StarsScreen>());
        }

        void Reveal()
        {
            var w = _game.Picture.Word;
            Clear(_side);
            foreach (var b in _buttons) b.gameObject.SetActive(false);
            _line.Points.Clear();
            _drawing.Redraw();
            App.Sound.Play("yay");
            App.Sound.Say(w.Audio);
            var picture = Ui.Drawing(_sky, w.Art, SkyX, SkyY, 200 * Scale, 200 * Scale);
            Ui.PopIn(Motion, picture.rectTransform);
            foreach (var at in _game.Picture.Points) Idle.Add(Ui.Picture(_sky, "star", Place(at).x - 17, Place(at).y - 17, 34, 34), Idle.Kind.Twinkle, 1.8f, at.X);
            _sparkles.Burst(650, 340, 20);
            Ui.TwoLines(_side, App.Assets.titleFont, 78, 30, Palette.Cream, 930, 210, 310, 150).Set(w.Somali + "!", w.English);
            var next = Ui.RoundButton(_side, "icon_next", 1015, 392, 140, 126, Palette.Coral, Color.white, Next, "page");
            Idle.Add(next.Body, Idle.Kind.Pulse, 1.4f);
        }

        void Next()
        {
            if (_game.Next()) ShowPicture();
            else Leave();
        }

        static void Clear(RectTransform parent) { foreach (Transform t in parent) { t.gameObject.SetActive(false); Destroy(t.gameObject); } }

        public override void Back() { App.Open<GamesScreen>(); }
    }
}
