using System.Collections.Generic;
using Sheeko.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Sheeko.App
{
    /// <summary>Drag the letters onto the same faint letters to build the word under the picture.</summary>
    public sealed class SpellScreen : DragScreen
    {
        const float Size = 112, Gap = 18, PlaceTop = 372, TileTop = 548, Reach = 96, TileSize = 104, TileGap = 16;

        sealed class Tile
        {
            public string Letter;
            public DragPiece Piece;
            public bool Used;
        }

        SpellGame _game;
        RectTransform _board;
        Vector2[] _places;
        readonly List<Text> _faint = new List<Text>();
        readonly List<Tile> _tiles = new List<Tile>();
        readonly List<Image> _beads = new List<Image>();
        Ui.Pair _message;
        Sparkles _sparkles;

        protected override void Build()
        {
            Ui.Backdrop(Root, Palette.Mint);
            _game = new SpellGame(App.Content, App.Child, App.Picker, App.Review, App.Random);
            _message = Ui.TwoLines(Root, App.Assets.titleFont, 40, 21, Palette.Ink, 140, 28, 380, 84, TextAnchor.MiddleLeft);
            for (var i = 0; i < _game.WordCount; i++)
            {
                Ui.Picture(Root, "circle", 896 + i * 48, 46, 36, 36, Palette.Ink);
                _beads.Add(Ui.Picture(Root, "circle", 900 + i * 48, 50, 28, 28, Palette.Cream));
            }
            _board = Ui.Node(Root, "Board", 0, 0, Stage.Width, Stage.Height);
            _sparkles = Sparkles.Create(Root);
            AddBar("icon_back");
            Deal();
        }

        void Deal()
        {
            App.SaveSoon();
            Clear(_board);
            _faint.Clear();
            _tiles.Clear();
            _message.Set(App.Phrase("spell"));
            var word = _game.Word;
            Ui.Box(_board, Color.white, 515, 28, 250, 250, 44);
            Ui.Drawing(_board, word.Art, 535, 48, 210, 210);
            if (App.Save.Settings.EnglishHelp) Ui.Label(_board, word.English, App.Assets.textFont, 28, Palette.Ink, 440, 288, 400, 50);

            var n = _game.Letters.Count;
            _places = new Vector2[n];
            var left = (Stage.Width - n * Size - (n - 1) * Gap) / 2;
            for (var i = 0; i < n; i++)
            {
                var x = left + i * (Size + Gap);
                _places[i] = new Vector2(x + Size / 2, PlaceTop + Size / 2);
                Ui.Box(_board, Palette.Fade(Palette.Ink, 0.55f), x, PlaceTop, Size, Size, 28);
                Ui.Box(_board, Palette.Cream, x + 4, PlaceTop + 4, Size - 8, Size - 8, 25);
                _faint.Add(Ui.Label(_board, _game.Letters[i], App.Assets.boldFont, 62, Palette.Fade(Palette.Ink, 0.3f), x, PlaceTop - 6, Size, Size));
            }

            n = _game.Tiles.Count;
            left = (Stage.Width - n * TileSize - (n - 1) * TileGap) / 2;
            for (var i = 0; i < n; i++)
            {
                var tile = new Tile { Letter = _game.Tiles[i] };
                tile.Piece = new DragPiece(_board, Motion, "tile " + i, left + i * (TileSize + TileGap), TileTop, TileSize, TileSize);
                Ui.Raised(tile.Piece.Body, Palette.Red, Palette.Shade, 0, 0, TileSize, TileSize, 28, 8);
                Ui.Label(tile.Piece.Body, tile.Letter, App.Assets.boldFont, 58, Color.white, 0, -6, TileSize, TileSize);
                tile.Piece.Touched = Busy;
                tile.Piece.Dropped = at => Drop(tile, at);
                _tiles.Add(tile);
                Ui.PopIn(Motion, tile.Piece.Body, i * 0.05f);
            }
            Waiting = true;
        }

        bool Drop(Tile tile, Vector2 at)
        {
            var i = Nearest(at, _places, Reach);
            if (i < 0 || _game.Filled[i]) return false;
            if (!_game.Place(tile.Letter, i))
            {
                App.Sound.Play("soft");
                _message.Set(App.Phrase("try_again"));
                return false;
            }
            tile.Used = true;
            tile.Piece.Settle(_places[i], Size / TileSize);
            _faint[i].enabled = false;
            _sparkles.Burst(_places[i].x, _places[i].y, 5);
            if (_game.WordDone) Finish();
            else App.Sound.Play("tick");
            return true;
        }

        void Finish()
        {
            Waiting = false;
            App.SaveSoon();
            App.Sound.Play("good");
            App.Sound.Say(_game.Word.Audio);
            _message.Set(App.Phrase("right"));
            _beads[_game.Reached].color = Palette.Red;
            _sparkles.Burst(640, 153, 14);
            // letters that are left over step aside, and the finished word gets a little wave
            foreach (var t in _tiles) if (!t.Used) t.Piece.Rect.gameObject.SetActive(false);
            var letters = _tiles.FindAll(t => t.Used);
            letters.Sort((a, b) => a.Piece.Rect.anchoredPosition.x.CompareTo(b.Piece.Rect.anchoredPosition.x));
            for (var i = 0; i < letters.Count; i++) Ui.PopIn(Motion, letters[i].Piece.Body, 0.35f + i * 0.08f);
            Motion.After(2.4f, () =>
            {
                if (_game.Next()) Deal();
                else Reward("malab", () => App.Open<SpellScreen>());
            });
        }

        protected override void Hint()
        {
            var place = _game.NextPlace;
            _tiles.Find(t => !t.Used && t.Letter == _game.Letters[place]).Piece.ShowMove(_places[place]);
        }

        public override void Back() { App.Open<GamesScreen>(); }
    }
}
