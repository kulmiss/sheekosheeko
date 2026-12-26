using System.Collections.Generic;
using Sheeko.Core;
using UnityEngine;

namespace Sheeko.App
{
    /// <summary>
    /// Pair four pictures with their words. Either side can be tapped first. While the words have no recording they also stand
    /// under the pictures, so a child who cannot read matches their shapes.
    /// </summary>
    public sealed class MatchScreen : GameScreen
    {
        const float Left = 90, Width = 254, Gap = 28, PictureTop = 150, NameTop = 524;

        MatchGame _game;
        readonly Dictionary<string, Card> _pictures = new Dictionary<string, Card>(), _names = new Dictionary<string, Card>();
        readonly Dictionary<string, Ui.Pair> _found = new Dictionary<string, Ui.Pair>();
        Ui.Pair _message;
        Sparkles _sparkles;

        protected override void Build()
        {
            Ui.Backdrop(Root, Palette.Gold);
            _game = new MatchGame(App.Child, App.Picker, App.Review, App.Random, !App.CanListen);
            App.SaveSoon();
            _message = Ui.TwoLines(Root, App.Assets.titleFont, 46, 23, Palette.Ink, 150, 34, 980, 94).Set(App.Phrase("match"));
            for (var i = 0; i < _game.Pictures.Count; i++)
            {
                var x = Left + i * (Width + Gap);
                Word p = _game.Pictures[i], n = _game.Names[i];
                var card = Card.Create(Root, "picture " + p.Id, x, PictureTop, Width, 330, Color.white, () => Pick(true, p));
                Ui.Drawing(card.Button.Body, p.Art, 22, 20, 210, 210);
                _found[p.Id] = Ui.TwoLines(card.Button.Body, App.Assets.boldFont, 38, 20, Palette.DeepTeal, 14, 234, Width - 28, 84);
                if (!App.CanListen) _found[p.Id].Set(p.Somali, p.English);
                _pictures[p.Id] = card;
                Ui.PopIn(Motion, card.Rect, i * 0.05f);

                card = Card.Create(Root, "name " + n.Id, x, NameTop, Width, 126, Palette.Ink, () => Pick(false, n));
                var left = App.Sound.Has(n.Audio) ? 66 : 18;
                if (left > 18) Ui.Picture(card.Button.Body, "icon_sound", 22, 45, 36, 36, Color.white);
                Ui.Label(card.Button.Body, n.Somali, App.Assets.boldFont, 42, Color.white, left, 8, Width - left - 18, 108);
                _names[n.Id] = card;
                Ui.PopIn(Motion, card.Rect, 0.2f + i * 0.05f);
            }
            _sparkles = Sparkles.Create(Root);
            AddBar("icon_back");
        }

        void Pick(bool picture, Word word)
        {
            if (_game.Finished) return;
            var result = _game.Pick(picture, word.Id);
            if (result == MatchResult.Ignored) { App.Sound.Say(word.Audio); return; }
            // a picture alone stays silent, because its name would give the answer away
            if (!picture || result == MatchResult.Pair) App.Sound.Say(word.Audio);
            if (result == MatchResult.Pair)
            {
                App.Sound.Play("good");
                _message.Set(App.Phrase("right"));
                _found[word.Id].Set(word.Somali, word.English);
                _pictures[word.Id].AddTick(Width);
                var centre = _pictures[word.Id].Rect.anchoredPosition;
                _sparkles.Burst(centre.x, -centre.y);
                App.SaveSoon();
                if (_game.Finished) Motion.After(1.8f, () => Reward("derin", () => App.Open<MatchScreen>()));
            }
            else if (result == MatchResult.NoPair)
            {
                App.Sound.Play("soft");
                _message.Set(App.Phrase("try_again"));
                Ui.Shake(Motion, _pictures[_game.WrongPicture].Button.Body);
                Ui.Shake(Motion, _names[_game.WrongName].Button.Body);
                App.SaveSoon();
            }
            Paint();
        }

        void Paint()
        {
            foreach (var w in _game.Pictures)
            {
                var done = _game.Done(w.Id);
                _pictures[w.Id].Ring.color = done ? Palette.Teal : _game.Picture == w.Id ? Palette.Red : Color.white;
                _names[w.Id].Ring.color = done ? Palette.Teal : _game.Name == w.Id ? Palette.Red : Palette.Ink;
                _names[w.Id].Group.alpha = done ? 0.35f : 1;
                // the picked card also grows, for children who do not see the ring's colour
                Lift(_pictures[w.Id], _game.Picture == w.Id);
                Lift(_names[w.Id], _game.Name == w.Id);
            }
        }

        static void Lift(Card c, bool up) { c.Rect.localScale = up ? new Vector3(1.05f, 1.05f, 1) : Vector3.one; }

        public override void Back() { App.Open<GamesScreen>(); }
    }
}
