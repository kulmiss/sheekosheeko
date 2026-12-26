using System.Collections.Generic;
using Sheeko.Core;
using UnityEngine;

namespace Sheeko.App
{
    /// <summary>Two baskets, each with a picture of what belongs in it.</summary>
    public sealed class SortScreen : DragScreen
    {
        const float Size = 158, Gap = 28, ThingTop = 136, BasketSize = 330, BasketTop = 326, Reach = 230;
        static readonly float[] BasketLeft = { 170, 780 };

        SortGame _game;
        RectTransform _board;
        readonly Vector2[] _places = new Vector2[2];
        readonly int[] _inside = new int[2];
        readonly Dictionary<Word, DragPiece> _pieces = new Dictionary<Word, DragPiece>();
        Ui.Pair _message;
        Sparkles _sparkles;

        protected override void Build()
        {
            Land.Create(Root, Motion, "day");
            _game = new SortGame(App.Content, App.Child, App.Picker, App.Review, App.Random);
            _message = Ui.TwoLines(Root, App.Assets.titleFont, 46, 23, Palette.Ink, 150, 28, 980, 94);
            _board = Ui.Node(Root, "Board", 0, 0, Stage.Width, Stage.Height);
            _sparkles = Sparkles.Create(Root);
            AddBar("icon_back");
            Deal();
        }

        void Deal()
        {
            App.SaveSoon();
            Clear(_board);
            _pieces.Clear();
            _message.Set(App.Phrase("sort"));
            for (var i = 0; i < 2; i++)
            {
                _inside[i] = 0;
                var g = _game.Baskets[i];
                var x = BasketLeft[i];
                _places[i] = new Vector2(x + BasketSize / 2, BasketTop + 130);
                Ui.Drawing(_board, "basket", x, BasketTop, BasketSize, BasketSize);
                Ui.Picture(_board, "circle", x + 95, BasketTop + 140, 140, 140, Color.white);
                Ui.Drawing(_board, g.Art, x + 113, BasketTop + 158, 104, 104);
                var plate = Ui.Box(_board, Palette.Cream, x + 45, BasketTop + 292, 240, 82, 30);
                Ui.TwoLines(plate.transform, App.Assets.boldFont, 32, 19, Palette.Ink, 12, 2, 216, 78).Set(g.Somali, g.English);
            }
            var n = _game.Pictures.Count;
            var left = (Stage.Width - n * Size - (n - 1) * Gap) / 2;
            for (var i = 0; i < n; i++)
            {
                var word = _game.Pictures[i];
                var p = new DragPiece(_board, Motion, word.Id, left + i * (Size + Gap), ThingTop, Size, Size);
                Ui.Raised(p.Body, Color.white, Palette.Shade, 0, 0, Size, Size, 34, 8);
                Ui.Drawing(p.Body, word.Art, 14, 14, Size - 28, Size - 28);
                p.Touched = Busy;
                p.Dropped = at => Drop(word, p, at);
                _pieces.Add(word, p);
                Ui.PopIn(Motion, p.Body, i * 0.05f);
            }
            Waiting = true;
        }

        bool Drop(Word word, DragPiece piece, Vector2 at)
        {
            var i = Nearest(at, _places, Reach);
            if (i < 0) return false;
            if (!_game.Place(word, i))
            {
                App.Sound.Play("soft");
                _message.Set(App.Phrase("try_again"));
                return false;
            }
            // behind the basket, looking over its edge
            piece.Rect.SetSiblingIndex(0);
            piece.Settle(new Vector2(BasketLeft[i] + 78 + _inside[i]++ * 58, BasketTop + 72 + _inside[i] % 2 * 16), 0.62f);
            App.Sound.Play("good");
            App.Sound.Say(word.Audio);
            _message.Set(word.Somali, word.English);
            _sparkles.Burst(_places[i].x, BasketTop + 60, 8);
            if (!_game.RoundDone) return true;
            Waiting = false;
            _message.Set(App.Phrase("right"));
            Motion.After(2, () =>
            {
                if (_game.Next()) Deal();
                else Reward("khudaar", () => App.Open<SortScreen>());
            });
            return true;
        }

        protected override void Hint()
        {
            var word = _game.Pictures.Find(w => !_game.Placed(w));
            _pieces[word].ShowMove(_places[_game.Baskets[0].Id == word.Category ? 0 : 1]);
        }

        public override void Back() { App.Open<GamesScreen>(); }
    }
}
