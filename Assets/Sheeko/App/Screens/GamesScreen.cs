using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Sheeko.App
{
    /// <summary>All the games, in two rows. The listening game joins them once the words are recorded.</summary>
    public sealed class GamesScreen : GameScreen
    {
        // the pictures are drawn on a card of this size
        const float ArtWidth = 280, ArtHeight = 194;

        sealed class Game
        {
            public string Phrase;
            public Color Back, Ink;
            public Action Go;
            public Action<RectTransform> Draw;
        }

        protected override void Build()
        {
            Land.Create(Root, Motion, "day");
            Ui.TwoLines(Root, App.Assets.titleFont, 56, 23, Palette.Ink, 240, 18, 800, 100).Set(App.Phrase("games"));
            var games = new List<Game>
            {
                new Game { Phrase = "shadows", Back = Palette.Sand, Ink = Palette.Ink, Go = () => App.Open<ShadowsScreen>(), Draw = Shadows },
                new Game { Phrase = "sort", Back = Palette.Hex(0x3f9b6c), Ink = Color.white, Go = () => App.Open<SortScreen>(), Draw = Sort },
                new Game { Phrase = "memory", Back = Palette.Red, Ink = Color.white, Go = () => App.Open<MemoryScreen>(), Draw = Memory },
                new Game { Phrase = "caravan", Back = Palette.Hex(0xe2683f), Ink = Color.white, Go = () => App.Open<CaravanScreen>(), Draw = Caravan },
                new Game { Phrase = "stars", Back = Palette.Night, Ink = Color.white, Go = () => App.Open<StarsScreen>(), Draw = Stars },
                new Game { Phrase = "trace", Back = Palette.Mint, Ink = Palette.Ink, Go = () => App.Open<TraceScreen>(), Draw = Trace },
                new Game { Phrase = "spell", Back = Palette.Teal, Ink = Color.white, Go = () => App.Open<SpellScreen>(), Draw = Spell },
                new Game { Phrase = "match", Back = Palette.Gold, Ink = Palette.Ink, Go = () => App.Open<MatchScreen>(), Draw = Match }
            };
            if (App.CanListen) games.Add(new Game { Phrase = "listen", Back = Palette.Hex(0xff8f7a), Ink = Palette.Ink, Go = () => App.Open<ListenScreen>(), Draw = Listen });

            const float left = 40, gap = 20, top = 128, height = 278;
            var perRow = (games.Count + 1) / 2;
            var w = (Stage.Width - 2 * left - (perRow - 1) * gap) / perRow;
            for (var i = 0; i < games.Count; i++)
                Place(games[i], left + i % perRow * (w + gap), top + i / perRow * (height + gap), w, height, i * 0.05f);
            AddBar("icon_home");
        }

        // ---------- what is on the cards

        void Shadows(RectTransform art)
        {
            Ui.Drawing(art, "word_geri", 14, 26, 150, 150).color = Palette.Fade(Color.black, 0.5f);
            Ui.Drawing(art, "word_geri", 118, 22, 150, 150);
        }

        void Sort(RectTransform art)
        {
            Ui.Drawing(art, "word_moos", 66, 8, 78, 78);
            Ui.Drawing(art, "word_bisad", 136, 2, 84, 84);
            Ui.Drawing(art, "basket", 68, 40, 148, 148);
        }

        void Memory(RectTransform art)
        {
            for (var i = 0; i < 3; i++)
            {
                var x = 20 + i * 82;
                Ui.Raised(art, i == 1 ? Palette.Gold : Color.white, Palette.Shade, x, 40, 76, 108, 18, 6);
                Ui.Drawing(art, i == 1 ? "star" : "word_diin", x + 6, 62, 64, 64);
            }
        }

        void Caravan(RectTransform art)
        {
            Ui.Picture(art, "circle", 176, 14, 96, 96, Palette.Hex(0xffe08a));
            Ui.Drawing(art, "word_moos", 194, 32, 60, 60);
            Ui.Drawing(art, "word_ri", 8, 96, 84, 84);
            Ui.Drawing(art, "word_geel", 70, 20, 160, 160);
        }

        void Stars(RectTransform art)
        {
            var dots = new[] { new Vector2(40, 142), new Vector2(84, 76), new Vector2(146, 40), new Vector2(204, 74), new Vector2(242, 128) };
            var lines = Ui.Lines(art, 0, 0, ArtWidth, ArtHeight, Palette.Fade(Palette.Gold, 0.7f)).Add(6);
            lines.Points.AddRange(dots);
            for (var i = 0; i < dots.Length; i++)
            {
                Ui.Picture(art, "star", dots[i].x - 28, dots[i].y - 28, 56, 56);
                Ui.Label(art, (i + 1).ToString(), App.Assets.titleFont, 23, Palette.Ink, dots[i].x - 28, dots[i].y - 25, 56, 53);
            }
            Ui.Drawing(art, "word_diin", 98, 90, 92, 92);
        }

        void Trace(RectTransform art)
        {
            var letter = App.Content.Letters.Find(l => l.Text == "sh") ?? App.Content.Letters[0];
            const float k = 1.08f;
            var left = (ArtWidth - letter.Width * k) / 2;
            var white = Ui.Lines(art, left, 8, letter.Width * k, 160 * k, Color.white);
            var red = Ui.Lines(art, left, 8, letter.Width * k, 160 * k, Palette.Red);
            foreach (var stroke in letter.Strokes)
            {
                Line a = new Line(white, 24), b = new Line(red, 13);
                for (var i = 0; i < stroke.Length; i += 2) { a.To(stroke[i].X * k, stroke[i].Y * k); b.To(stroke[i].X * k, stroke[i].Y * k); }
            }
        }

        void Spell(RectTransform art)
        {
            Ui.Drawing(art, "word_moos", 92, 2, 96, 96);
            var letters = new[] { "m", "oo", "s" };
            for (var i = 0; i < letters.Length; i++)
            {
                Ui.Raised(art, Palette.Cream, Palette.Shade, 28 + i * 78, 104, 68, 68, 18, 6);
                Ui.Label(art, letters[i], App.Assets.boldFont, 38, Palette.Ink, 28 + i * 78, 100, 68, 68);
            }
        }

        void Match(RectTransform art)
        {
            Ui.Drawing(art, "word_libaax", 6, 26, 142, 142);
            Ui.Raised(art, Color.white, Palette.Shade, 146, 66, 124, 60, 18, 5);
            Ui.Label(art, "libaax", App.Assets.boldFont, 32, Palette.Ink, 146, 66, 124, 58);
        }

        void Listen(RectTransform art)
        {
            Ui.Drawing(art, "ayeeyo", 6, 20, 126, 158);
            Ui.Box(art, Color.white, 124, 22, 70, 62, 22);
            Ui.Picture(art, "icon_sound", 140, 34, 38, 38, Palette.Ink);
            Ui.Drawing(art, "word_shimbir", 176, 76, 94, 94);
        }

        readonly struct Line
        {
            readonly LineDrawing.Line _line;
            public Line(LineDrawing d, float width) { _line = d.Add(width); }
            public void To(float x, float y) { _line.Points.Add(new Vector2(x, y)); }
        }

        void Place(Game game, float x, float y, float w, float h, float delay)
        {
            const float strip = 74, edge = 10;
            var b = Ui.Button(Root, game.Phrase, x, y, w, h, game.Go, "good");
            Ui.Raised(b.Body, game.Back, Palette.Shade, 0, 0, w, h, 40, 11);
            var k = Mathf.Min(1, w / ArtWidth);
            var art = Ui.Node(b.Body, "Art", (w - ArtWidth) / 2, 0, ArtWidth, ArtHeight);
            art.localScale = new Vector3(k, k, 1);
            game.Draw(art);
            var name = Ui.Box(b.Body, Palette.Fade(game.Ink == Palette.Ink ? Color.white : Palette.Ink, 0.35f), edge, h - strip - edge, w - 2 * edge, strip, 30);
            Ui.TwoLines(name.transform, App.Assets.titleFont, 32, 20, game.Ink, 8, 2, w - 2 * edge - 16, strip - 2).Set(App.Phrase(game.Phrase));
            Ui.PopIn(Motion, (RectTransform)b.transform, delay);
        }

        public override void Back() { App.Open<HomeScreen>(); }
    }
}
