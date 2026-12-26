using System.Collections.Generic;
using Sheeko.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Sheeko.App
{
    /// <summary>Ayeeyo says a word and the child finds its picture. Without a recording the written word asks the question.</summary>
    public sealed class ListenScreen : GameScreen
    {
        const float CardWidth = 262, CardHeight = 230, Gap = 20, AreaX = 520, AreaY = 204, AreaWidth = 700, AreaHeight = 490, AskAgainAfter = 9;
        static readonly int[] Choices = { 2, 3, 4 };

        WordGame _game;
        readonly Dictionary<string, Card> _cards = new Dictionary<string, Card>();
        readonly List<Image> _beads = new List<Image>();
        Ui.Pair _message;
        Text _word;
        Image _new, _icon;
        RectTransform _area;
        Sparkles _sparkles;
        bool _asking;
        float _quiet;

        protected override void Build()
        {
            Ui.Backdrop(Root, Palette.Sand);
            _game = new WordGame(App.Child, App.Picker, App.Review, Choices);
            for (var i = 0; i < _game.QuestionCount; i++)
            {
                var x = 640 - _game.QuestionCount * 24 + i * 48;
                Ui.Picture(Root, "circle", x + 6, 40, 36, 36, Palette.Ink);
                _beads.Add(Ui.Picture(Root, "circle", x + 10, 44, 28, 28, Palette.Cream));
            }
            Idle.Add(Ui.Drawing(Root, "ayeeyo", 26, 262, 352, 440), Idle.Kind.Breathe, 3.4f);
            var ask = Ui.Button(Root, "Ask", 60, 124, 430, 124, SayTarget, "tick");
            Ui.Raised(ask.Body, Palette.Cream, Palette.Shade, 0, 0, 430, 124, 44, 9);
            _icon = Ui.Picture(ask.Body, "icon_sound", 28, 30, 64, 64, Palette.DeepTeal);
            _new = Ui.Drawing(ask.Body, "word_geel", 14, 14, 96, 96);
            _word = Ui.Label(ask.Body, "", App.Assets.boldFont, 56, Palette.Ink, 114, 6, 300, 110);
            _message = Ui.TwoLines(Root, App.Assets.titleFont, 42, 23, Palette.Ink, AreaX, 92, AreaWidth, 94);
            _area = Ui.Node(Root, "Cards", 0, 0, Stage.Width, Stage.Height);
            _sparkles = Sparkles.Create(Root);
            AddBar("icon_back");
            NextRound();
        }

        void NextRound()
        {
            foreach (var c in _cards.Values) { c.Button.gameObject.SetActive(false); Destroy(c.Button.gameObject); }
            _cards.Clear();
            var r = _game.NextRound();
            App.SaveSoon();
            Ui.SetText(_word, r.Target.Somali, 56);
            _new.sprite = App.Assets.Sprite(r.Target.Art);
            _new.enabled = r.IsNewWord;
            _icon.enabled = !r.IsNewWord;
            SayTarget();
            if (!r.IsNewWord) { Ask(); return; }
            // a word the child has never met: show it before asking for it
            _message.Set(App.Phrase("new_word"));
            Motion.After(2.4f, Ask);
        }

        void Ask()
        {
            _asking = true;
            _quiet = 0;
            _new.enabled = false;
            _icon.enabled = true;
            _message.Set(App.Phrase("listen_ask"));
            var options = _game.Round.Options;
            var perRow = options.Count == 4 || options.Count == 2 ? 2 : 3;
            var w = perRow == 3 ? (AreaWidth - 2 * Gap) / 3 : CardWidth;
            var rows = (options.Count + perRow - 1) / perRow;
            var left = AreaX + (AreaWidth - perRow * w - (perRow - 1) * Gap) / 2;
            var top = AreaY + (AreaHeight - rows * CardHeight - (rows - 1) * Gap) / 2;
            for (var i = 0; i < options.Count; i++)
            {
                var word = options[i];
                var c = Card.Create(_area, word.Id, left + i % perRow * (w + Gap), top + i / perRow * (CardHeight + Gap), w, CardHeight, Color.white, () => Choose(word));
                Ui.Drawing(c.Button.Body, word.Art, (w - 184) / 2, 22, 184, 184);
                _cards[word.Id] = c;
                Ui.PopIn(Motion, c.Rect, i * 0.07f);
            }
        }

        void SayTarget()
        {
            _quiet = 0;
            App.Sound.Say(_game.Round.Target.Audio);
        }

        void Choose(Word word)
        {
            if (!_asking) return;
            var result = _game.Choose(word.Id);
            if (result == Choice.Ignored) return;
            App.SaveSoon();
            _quiet = 0;
            var card = _cards[word.Id];
            if (result == Choice.TryAgain)
            {
                App.Sound.Play("soft");
                _message.Set(App.Phrase("listen_again"));
                card.Group.alpha = 0.4f;
                Ui.Shake(Motion, card.Button.Body);
                Idle.Add(_cards[_game.Round.Target.Id].Button.Body.GetChild(3), Idle.Kind.Pulse, 0.9f);
                Motion.After(0.7f, () => { if (_asking) SayTarget(); });
                return;
            }
            _asking = false;
            App.Sound.Play("good");
            App.Sound.Say(word.Audio);
            _message.Set(App.Phrase("right"));
            card.Ring.color = Palette.Teal;
            card.AddTick(card.Rect.sizeDelta.x);
            _beads[_game.Reached - 1].color = Palette.Teal;
            _sparkles.Burst(card.Rect.anchoredPosition.x, -card.Rect.anchoredPosition.y);
            if (_game.Finished) Motion.After(1.9f, () => Reward("durbaan", () => App.Open<ListenScreen>()));
            else Motion.After(1.5f, NextRound);
        }

        void Update()
        {
            if (!_asking) return;
            _quiet += Time.deltaTime;
            if (_quiet > AskAgainAfter) SayTarget();
        }

        public override void Back() { App.Open<GamesScreen>(); }
    }
}
