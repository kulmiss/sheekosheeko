using System;
using System.Collections.Generic;
using Sheeko.Core;
using UnityEngine;

namespace Sheeko.App
{
    /// <summary>After a story: put three of its pictures in the order they happened. Leaving early still gives the sticker of the story.</summary>
    public sealed class OrderScreen : DragScreen
    {
        const float Width = 352, Height = 214, Gap = 38, Left = 74, PlaceTop = 150, CardTop = 478, Reach = 190, Edge = 12;

        [NonSerialized] public Story Story;

        OrderGame _game;
        readonly Vector2[] _places = new Vector2[3];
        readonly Dictionary<int, DragPiece> _pieces = new Dictionary<int, DragPiece>();
        Ui.Pair _message;
        Sparkles _sparkles;

        protected override void Build()
        {
            Ui.Backdrop(Root, Palette.DeepGreen);
            _game = new OrderGame(Story, App.Random);
            _message = Ui.TwoLines(Root, App.Assets.titleFont, 46, 23, Palette.Cream, 150, 34, 980, 94).Set(App.Phrase("order"));
            for (var i = 0; i < 3; i++)
            {
                var x = Left + i * (Width + Gap);
                _places[i] = new Vector2(x + Width / 2, PlaceTop + Height / 2);
                Ui.Box(Root, Palette.Fade(Palette.Ink, 0.45f), x, PlaceTop, Width, Height, 30);
                Ui.Label(Root, (i + 1).ToString(), App.Assets.titleFont, 120, Palette.Fade(Palette.Cream, 0.75f), x, PlaceTop + 10, Width, Height);
                // one, two, three stars, for children who do not know the numbers yet
                for (var s = 0; s <= i; s++) Ui.Picture(Root, "star", x + Width / 2 - (i + 1) * 21 + s * 42, PlaceTop + Height + 14, 40, 40);
            }
            var board = Ui.Node(Root, "Board", 0, 0, Stage.Width, Stage.Height);
            for (var i = 0; i < 3; i++)
            {
                var page = _game.Mixed[i];
                var p = new DragPiece(board, Motion, "page " + (page + 1), Left + i * (Width + Gap), CardTop, Width, Height);
                Draw(p.Body, Story.Pages[page]);
                p.Touched = Busy;
                p.Dropped = at => Drop(page, p, at);
                _pieces.Add(page, p);
                Ui.PopIn(Motion, p.Body, i * 0.1f);
            }
            _sparkles = Sparkles.Create(Root);
            AddBar("icon_home");
            Waiting = true;
        }

        /// <summary>The page as a small picture: its sky, its ground and everything that stands on it.</summary>
        void Draw(RectTransform card, StoryPage page)
        {
            const float w = Width - 2 * Edge, h = Height - 2 * Edge, ground = 420, tall = 720;
            Ui.Raised(card, Color.white, Palette.Shade, 0, 0, Width, Height, 26, 8);
            var sky = SkyColours.Named(page.Sky);
            Ui.Picture(card, "sky_" + page.Sky, Edge, Edge, w, h);
            Ui.Fill(card, sky.Near, Edge, Edge + h * ground / tall, w, h * (1 - ground / tall));
            // the whole stage would be small, so the pictures are drawn a little closer
            const float k = h / 620;
            var middle = Middle(page);
            foreach (var o in page.Objects)
            {
                var art = Ui.Drawing(card, o.Art, Edge + w / 2 + (o.X - middle) * k, Edge + o.Y * k, o.Width * k, o.Height * k);
                if (o.Flip) art.rectTransform.localScale = new Vector3(-1, 1, 1);
            }
        }

        static float Middle(StoryPage page)
        {
            float from = Stage.Width, to = 0;
            foreach (var o in page.Objects) { from = Mathf.Min(from, o.X); to = Mathf.Max(to, o.X + o.Width); }
            return (from + to) / 2;
        }

        bool Drop(int page, DragPiece piece, Vector2 at)
        {
            var i = Nearest(at, _places, Reach);
            if (i < 0 || _game.Placed(_game.Pages[i])) return false;
            if (!_game.Place(page, i))
            {
                App.Sound.Play("soft");
                _message.Set(App.Phrase("try_again"));
                return false;
            }
            piece.Settle(_places[i]);
            App.Sound.Play("good");
            _message.Set(App.Phrase("right"));
            _sparkles.Burst(_places[i].x, _places[i].y, 10);
            if (!_game.Finished) return true;
            Waiting = false;
            Motion.After(2, Back);
            return true;
        }

        protected override void Hint()
        {
            var page = _game.Mixed.Find(p => !_game.Placed(p));
            _pieces[page].ShowMove(_places[_game.Pages.IndexOf(page)]);
        }

        public override void Back() { Reward(Story.Sticker, () => App.Open<StoryCallScreen>(s => s.Story = Story)); }
    }
}
