using System.Collections.Generic;
using Sheeko.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Sheeko.App
{
    /// <summary>Turn the cards over and find the two that are the same.</summary>
    public sealed class MemoryScreen : GameScreen
    {
        const float Width = 210, Height = 252, Gap = 22, Top = 150;

        sealed class Face
        {
            public Card Card;
            public RectTransform Turner;
            public GameObject Back, Front;
            public bool Shown;
            public Motion.Job Turn;
        }

        MemoryGame _game;
        readonly List<Face> _faces = new List<Face>();
        Ui.Pair _message;
        Sparkles _sparkles;
        Motion.Job _putBack;

        protected override void Build()
        {
            Ui.Backdrop(Root, Palette.DeepGreen);
            _game = new MemoryGame(App.Child, App.Picker, App.Review);
            App.SaveSoon();
            _message = Ui.TwoLines(Root, App.Assets.titleFont, 46, 23, Palette.Cream, 150, 34, 980, 94).Set(App.Phrase("memory"));
            var perRow = _game.Cards.Count / 2;
            var left = (Stage.Width - perRow * Width - (perRow - 1) * Gap) / 2;
            for (var i = 0; i < _game.Cards.Count; i++) AddCard(i, left + i % perRow * (Width + Gap), Top + i / perRow * (Height + Gap));
            _sparkles = Sparkles.Create(Root);
            AddBar("icon_back");
        }

        void AddCard(int i, float x, float y)
        {
            var word = _game.Cards[i].Word;
            var f = new Face { Card = Card.Create(Root, "card " + i, x, y, Width, Height, Color.white, () => Flip(i)) };
            f.Turner = Ui.Node(f.Card.Button.Body, "Turner", 0, 0, Width, Height);

            f.Back = Ui.Node(f.Turner, "Back", 0, 0, Width, Height).gameObject;
            Ui.Box(f.Back.transform, Palette.Red, 0, 0, Width, Height, 36);
            Ui.Cloth(f.Back.transform, 0, 34, Width, 18);
            Ui.Cloth(f.Back.transform, 0, Height - 52, Width, 18);
            Ui.Picture(f.Back.transform, "star", Width / 2 - 46, Height / 2 - 46, 92, 92);

            f.Front = Ui.Node(f.Turner, "Front", 0, 0, Width, Height).gameObject;
            Ui.Drawing(f.Front.transform, word.Art, 28, 16, Width - 56, 154);
            Ui.TwoLines(f.Front.transform, App.Assets.boldFont, 36, 20, Palette.Ink, 12, 166, Width - 24, 80).Set(word.Somali, word.English);
            f.Front.SetActive(false);
            _faces.Add(f);
            Ui.PopIn(Motion, f.Card.Rect, i * 0.04f);
        }

        void Flip(int i)
        {
            var result = _game.Flip(i);
            if (result == FlipResult.Ignored) return;
            _putBack?.Stop();
            Paint();
            App.Sound.Say(_game.Cards[i].Word.Audio);
            switch (result)
            {
                case FlipResult.NoPair:
                    _putBack = Motion.After(1.3f, () => { _game.PutBack(); App.Sound.Play("soft"); Paint(); });
                    break;
                case FlipResult.Pair:
                    Motion.After(0.35f, () => ShowPair(_game.Cards[i].Word));
                    if (!_game.Finished) break;
                    App.SaveSoon();
                    Motion.After(2.4f, () => Reward("yaxaas", () => App.Open<MemoryScreen>()));
                    break;
            }
        }

        void ShowPair(Word word)
        {
            App.Sound.Play("good");
            _message.Set(App.Phrase("right"));
            for (var i = 0; i < _faces.Count; i++)
            {
                if (_game.Cards[i].Word != word) continue;
                var c = _faces[i].Card;
                c.Ring.color = Palette.Gold;
                c.AddTick(Width);
                _sparkles.Burst(c.Rect.anchoredPosition.x, -c.Rect.anchoredPosition.y, 8);
            }
        }

        /// <summary>Turns every card that shows the wrong side.</summary>
        void Paint()
        {
            for (var i = 0; i < _faces.Count; i++)
            {
                var f = _faces[i];
                var up = _game.Cards[i].Up;
                if (f.Shown == up) continue;
                f.Shown = up;
                f.Turn?.Stop();
                f.Turn = Motion.Play(0.28f, t =>
                {
                    var front = t < 0.5f ? !up : up;
                    f.Back.SetActive(!front);
                    f.Front.SetActive(front);
                    f.Turner.localScale = new Vector3(Mathf.Max(0.02f, Mathf.Abs(1 - 2 * t)), 1, 1);
                }, Ease.Linear);
            }
        }

        public override void Back() { App.Open<GamesScreen>(); }
    }
}
