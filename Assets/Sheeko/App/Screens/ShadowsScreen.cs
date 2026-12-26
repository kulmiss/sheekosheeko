using System.Collections.Generic;
using Sheeko.Core;
using UnityEngine;

namespace Sheeko.App
{
    /// <summary>Drag every picture onto its shadow.</summary>
    public sealed class ShadowsScreen : DragScreen
    {
        const float Size = 200, Gap = 38, ShadowTop = 142, PictureTop = 492, Reach = 150;

        ShadowGame _game;
        RectTransform _board;
        Vector2[] _places;
        readonly List<GameObject> _shadows = new List<GameObject>();
        readonly Dictionary<Word, DragPiece> _pieces = new Dictionary<Word, DragPiece>();
        Ui.Pair _message;
        Sparkles _sparkles;

        protected override void Build()
        {
            Ui.Backdrop(Root, Palette.Sand);
            _game = new ShadowGame(App.Content, App.Child, App.Picker, App.Review);
            App.SaveSoon();
            _message = Ui.TwoLines(Root, App.Assets.titleFont, 46, 23, Palette.Ink, 150, 34, 980, 94);
            _board = Ui.Node(Root, "Board", 0, 0, Stage.Width, Stage.Height);
            _sparkles = Sparkles.Create(Root);
            AddBar("icon_back");
            Deal();
        }

        void Deal()
        {
            Clear(_board);
            _pieces.Clear();
            _shadows.Clear();
            _message.Set(App.Phrase("shadows"));
            var n = _game.Shadows.Count;
            _places = new Vector2[n];
            var left = (Stage.Width - n * Size - (n - 1) * Gap) / 2;
            Ui.Box(_board, Palette.Fade(Color.white, 0.35f), left - 30, ShadowTop - 12, Stage.Width - 2 * left + 60, 326, 44);
            for (var i = 0; i < n; i++)
            {
                var x = left + i * (Size + Gap);
                _places[i] = new Vector2(x + Size / 2, ShadowTop + Size / 2);
                var shadow = Ui.Drawing(_board, _game.Shadows[i].Art, x, ShadowTop, Size, Size);
                shadow.color = Palette.Fade(Color.black, 0.55f); // black times any colour is black, so only the shape is left
                _shadows.Add(shadow.gameObject);
            }
            for (var i = 0; i < n; i++)
            {
                var word = _game.Pictures[i];
                var p = new DragPiece(_board, Motion, word.Id, left + i * (Size + Gap), PictureTop, Size, Size);
                Ui.Drawing(p.Body, word.Art, 0, 0, Size, Size);
                p.Touched = Busy;
                p.Dropped = at => Drop(word, p, at);
                _pieces.Add(word, p);
                Ui.PopIn(Motion, p.Body, i * 0.07f);
            }
            Waiting = true;
        }

        bool Drop(Word word, DragPiece piece, Vector2 at)
        {
            var i = Nearest(at, _places, Reach);
            if (i < 0 || _game.Placed(_game.Shadows[i])) return false;
            if (!_game.Place(word, i))
            {
                App.Sound.Play("soft");
                _message.Set(App.Phrase("try_again"));
                return false;
            }
            piece.Settle(_places[i]);
            _shadows[i].SetActive(false);
            App.Sound.Play("good");
            App.Sound.Say(word.Audio);
            _message.Set(App.Phrase("right"));
            _sparkles.Burst(_places[i].x, _places[i].y, 10);
            Ui.TwoLines(_board, App.Assets.boldFont, 40, 21, Palette.Ink, _places[i].x - Size / 2 - 10, ShadowTop + Size + 6, Size + 20, 90).Set(word.Somali, word.English);
            if (!_game.RoundDone) return true;
            Waiting = false;
            Motion.After(1.8f, () =>
            {
                if (_game.Next()) Deal();
                else Reward("dayax", () => App.Open<ShadowsScreen>());
            });
            return true;
        }

        protected override void Hint()
        {
            var word = _game.Pictures.Find(w => !_game.Placed(w));
            _pieces[word].ShowMove(_places[_game.Shadows.IndexOf(word)]);
        }

        public override void Back() { App.Open<GamesScreen>(); }
    }
}
