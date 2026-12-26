using Sheeko.Core;
using UnityEngine;

namespace Sheeko.App
{
    /// <summary>Trace all 32 letters of the Somali alphabet with a finger.</summary>
    public sealed class TraceScreen : GameScreen
    {
        /// <summary>How much larger a letter is on the screen than in letters.json.</summary>
        internal const float Scale = 3.05f;
        const float PanelX = 136, PanelY = 34, PanelWidth = 660, PanelHeight = 540;

        LetterTracing _tracing;
        int _index;
        Vector2 _corner;
        Point _last;
        LineDrawing _paper, _dots, _ink;
        RectTransform _tip, _side;
        TapTarget _next;
        Tray _tray;
        Sparkles _sparkles;
        bool _leaving;

        protected override void Build()
        {
            Ui.Backdrop(Root, Palette.Mint);
            Ui.Raised(Root, Color.white, Palette.Shade, PanelX, PanelY, PanelWidth, PanelHeight, 44, 12);
            // the lines letters stand on, as in a school book
            Ui.Fill(Root, Palette.Hex(0xf0d9b4), PanelX + 30, PanelY + 26 + 120 * Scale, PanelWidth - 60, 4);
            Ui.Fill(Root, Palette.Hex(0xf0d9b4), PanelX + 30, PanelY + 26 + 62 * Scale, PanelWidth - 60, 4);
            _paper = Ui.Lines(Root, 0, 0, Stage.Width, Stage.Height, Palette.Hex(0xf3d8ae));
            _dots = Ui.Lines(Root, 0, 0, Stage.Width, Stage.Height, Color.white);
            _ink = Ui.Lines(Root, 0, 0, Stage.Width, Stage.Height, Palette.Red);
            var tip = Ui.Picture(Root, "circle", 0, 0, 78, 78, Palette.Ink);
            Ui.Picture(tip.transform, "circle", 8, 8, 62, 62, Palette.Gold);
            Idle.Add(tip, Idle.Kind.Pulse, 1.2f);
            _tip = tip.rectTransform;

            var area = Ui.Node(Root, "Paper", PanelX, PanelY, PanelWidth, PanelHeight).gameObject;
            area.AddComponent<HitArea>();
            var drag = area.AddComponent<DragArea>();
            drag.Down = p => { _last = OnPaper(p); Draw(_last, _last); };
            drag.Moved = p => { var to = OnPaper(p); Draw(_last, to); _last = to; };

            _side = Ui.Node(Root, "Side", 0, 0, Stage.Width, Stage.Height);
            var letters = App.Content.Letters;
            _index = LetterProgress.NextFor(App.Child, letters);
            _tray = new Tray(Root, Palette.DeepTeal, 594, letters.Count, _index, FillSlot, Show);
            _sparkles = Sparkles.Create(Root);
            AddBar("icon_back");
            Show(_index);
        }

        Point OnPaper(Vector2 p) => new Point((p.x - _corner.x) / Scale, (p.y - _corner.y) / Scale);
        Vector2 OnStage(Point p) => new Vector2(_corner.x + p.X * Scale, _corner.y + p.Y * Scale);

        void FillSlot(int i, TapTarget slot)
        {
            var l = App.Content.Letters[i];
            Ui.Raised(slot.Body, i == _index ? Palette.Gold : Palette.Cream, Palette.Shade, 0, 0, 92, 88, 24, 6);
            Ui.Label(slot.Body, l.Text, App.Assets.boldFont, 44, Palette.Ink, 4, 0, 84, 84);
            if (App.Child.Letters.Contains(l.Id)) Ui.Picture(slot.Body, "star", 64, -6, 32, 32);
        }

        void Show(int index)
        {
            if (_leaving) return;
            _index = index;
            var letter = App.Content.Letters[index];
            _tracing = new LetterTracing(letter);
            _corner = new Vector2(PanelX + (PanelWidth - letter.Width * Scale) / 2, PanelY + 26);
            _paper.All.Clear();
            _dots.All.Clear();
            foreach (var stroke in letter.Strokes)
            {
                var line = _paper.Add(20 * Scale);
                for (var i = 0; i < stroke.Length; i++)
                {
                    if (i % 2 == 0 || i == stroke.Length - 1) line.Points.Add(OnStage(stroke[i]));
                    if (i % 3 == 0) _dots.Add(8).Points.Add(OnStage(stroke[i]));
                }
            }
            _paper.Redraw();
            _dots.Redraw();
            DrawInk();
            _tray.Open(index);

            foreach (Transform t in _side) { t.gameObject.SetActive(false); Destroy(t.gameObject); }
            var word = letter.Word;
            TapTarget picture = null;
            picture = Ui.Button(_side, "Hear it", 924, 122, 204, 204, () => { App.Sound.Say(word.Audio); Ui.PopIn(Motion, (RectTransform)picture.transform); });
            Ui.Drawing(picture.Body, word.Art, 0, 0, 204, 204);
            Ui.Label(_side, word.Somali, App.Assets.boldFont, 54, Palette.Ink, 820, 322, 424, 70);
            if (App.Save.Settings.EnglishHelp) Ui.Paragraph(_side, letter.Text + ": " + letter.Sound, App.Assets.textFont, 20, Palette.Ink, 830, 392, 404, 58, TextAnchor.UpperCenter);
            Ui.RoundButton(_side, "icon_again", 910, 462, 108, 96, Palette.Cream, Palette.Ink, () => Show(_index));
            _next = Ui.RoundButton(_side, "icon_next", 1036, 462, 108, 96, Palette.Coral, Color.white, () => Show((_index + 1) % App.Content.Letters.Count), "page");
            App.Sound.Say(letter.Audio);
        }

        void Draw(Point from, Point to)
        {
            var step = _tracing.Move(from, to);
            if (step == LetterTracing.Step.None) return;
            DrawInk();
            if (step == LetterTracing.Step.LineDone) App.Sound.Play("tick");
            if (step == LetterTracing.Step.LetterDone) Finish();
        }

        void DrawInk()
        {
            _ink.All.Clear();
            var strokes = _tracing.Letter.Strokes;
            for (var s = 0; s < strokes.Count && s <= _tracing.Stroke; s++)
            {
                var end = s < _tracing.Stroke ? strokes[s].Length - 1 : _tracing.At;
                if (end == 0) continue;
                var line = _ink.Add(15 * Scale);
                for (var i = 0; i < end; i += 2) line.Points.Add(OnStage(strokes[s][i]));
                line.Points.Add(OnStage(strokes[s][end]));
            }
            _ink.Redraw();
            _tip.gameObject.SetActive(!_tracing.Finished);
            var tip = OnStage(_tracing.Tip);
            _tip.anchoredPosition = new Vector2(tip.x, -tip.y);
        }

        void Finish()
        {
            var letter = _tracing.Letter;
            var sticker = LetterProgress.Finish(App.Child, letter);
            App.Review.Meet(App.Child, letter.Word.Id);
            App.SaveSoon();
            App.Sound.Play("good");
            App.Sound.Say(letter.Word.Audio);
            _sparkles.Burst(PanelX + PanelWidth / 2, PanelY + PanelHeight / 2, 18);
            _tray.Refresh();
            if (sticker)
            {
                _leaving = true;
                Motion.After(1.7f, Leave);
            }
            else Idle.Add(_next.Body, Idle.Kind.Pulse, 1.2f);
        }

        void Leave() { Reward("ashuun", () => App.Open<TraceScreen>()); }

        // an earned sticker is given even when the child leaves at once
        public override void Back() { if (_leaving) Leave(); else App.Open<GamesScreen>(); }
    }
}
