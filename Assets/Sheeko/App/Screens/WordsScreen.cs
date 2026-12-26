using System.Collections.Generic;
using Sheeko.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Sheeko.App
{
    /// <summary>The picture word book: a tab for each group of cards. A card opens large, and a star marks words the child has met.</summary>
    public sealed class WordsScreen : GameScreen
    {
        const float CardHeight = 252, Gap = 18, CardsTop = 176, Side = 128, TabGap = 8;

        readonly List<Image> _tabs = new List<Image>();
        RectTransform _cards, _large;
        WordGroup _group;
        Ui.Pair _title;

        protected override void Build()
        {
            Ui.Backdrop(Root, Palette.DeepGreen);
            var groups = App.Content.Groups;
            var w = Mathf.Min(120, (Stage.Width - 2 * Side - (groups.Count - 1) * TabGap) / groups.Count);
            var left = (Stage.Width - groups.Count * w - (groups.Count - 1) * TabGap) / 2;
            for (var i = 0; i < groups.Count; i++)
            {
                var g = groups[i];
                var b = Ui.Button(Root, g.Id, left + i * (w + TabGap), 24, w, 84, () => { App.Sound.Say(g.Audio); Show(g); });
                b.GetComponent<HitArea>().raycastPadding = new Vector4(-4, -10, -4, -10);
                _tabs.Add(Ui.Raised(b.Body, Palette.Cream, Palette.Shade, 0, 0, w, 84, 26, 7));
                Ui.Drawing(b.Body, g.Art, (w - 66) / 2, 9, 66, 66);
            }
            _title = Ui.TwoLines(Root, App.Assets.titleFont, 32, 18, Palette.Cream, 240, 116, 800, 58);
            _cards = Ui.Node(Root, "Cards", 0, 0, Stage.Width, Stage.Height);
            Show(groups[0]);
            AddBar("icon_home");
        }

        void Show(WordGroup group)
        {
            if (_group == group) return;
            _group = group;
            var groups = App.Content.Groups;
            for (var i = 0; i < groups.Count; i++) _tabs[i].color = groups[i] == group ? Palette.Gold : Palette.Cream;
            _title.Set(group.Somali, group.English);
            DrawCards(true);
        }

        void DrawCards(bool pop)
        {
            foreach (Transform old in _cards) { old.gameObject.SetActive(false); Destroy(old.gameObject); }
            var words = App.Content.GameWords.FindAll(x => x.Category == _group.Id);
            var perRow = Mathf.Max(3, (words.Count + 1) / 2);
            var w = Mathf.Min(300, (Stage.Width - 60 - (perRow - 1) * Gap) / perRow);
            if (perRow > 3) w = Mathf.Min(w, 236);
            var rows = (words.Count + perRow - 1) / perRow;
            var top = CardsTop + (Stage.Height - CardsTop - rows * CardHeight - (rows - 1) * Gap) / 2 - 6;
            for (var i = 0; i < words.Count; i++)
            {
                var word = words[i];
                var row = i / perRow;
                var inRow = Mathf.Min(perRow, words.Count - row * perRow);
                var x = (Stage.Width - inRow * w - (inRow - 1) * Gap) / 2 + i % perRow * (w + Gap);
                var c = Card.Create(_cards, word.Id, x, top + row * (CardHeight + Gap), w, CardHeight, Color.white, () => Open(word));
                Ui.Drawing(c.Button.Body, word.Art, (w - 150) / 2, 12, 150, 150);
                Ui.TwoLines(c.Button.Body, App.Assets.boldFont, 38, 20, Palette.Ink, 10, 162, w - 20, 82).Set(word.Somali, word.English);
                if (App.Child.Knows(word.Id)) Ui.Picture(c.Button.Body, "star", w - 48, 10, 36, 36);
                if (pop) Ui.PopIn(Motion, c.Rect, i * 0.03f);
            }
        }

        void Open(Word word)
        {
            if (_large != null) return;
            App.Review.Meet(App.Child, word.Id);
            App.SaveSoon();
            App.Sound.Say(word.Audio);

            _large = Ui.Node(Root, "Large", 0, 0, Stage.Width, Stage.Height);
            var veil = Ui.Button(_large, "Veil", -Stage.Width, -Stage.Height, Stage.Width * 3, Stage.Height * 3, Close, "soft");
            Ui.Fill(veil.Body, Palette.Fade(Palette.Ink, 0.6f), 0, 0, Stage.Width * 3, Stage.Height * 3);
            var panel = Ui.Node(_large, "Panel", 280, 84, 720, 552);
            // stops taps from falling through to the veil
            Ui.Node(panel, "Block", 0, 0, 720, 552).gameObject.AddComponent<HitArea>();
            Ui.Raised(panel, Palette.Cream, Palette.Shade, 0, 0, 720, 552, 48, 14);
            Ui.Cloth(panel, 48, 0, 624, 14);

            var picture = Ui.Button(panel, "Picture", 210, 36, 300, 300, null, null);
            picture.Tapped = () => { App.Sound.Say(word.Audio); Hop((RectTransform)picture.transform); };
            picture.Sound = "pop";
            Ui.Drawing(picture.Body, word.Art, 0, 0, 300, 300);
            Ui.TwoLines(panel, App.Assets.boldFont, 80, 30, Palette.Ink, 130, 340, 460, 148).Set(word.Somali, word.English);
            if (App.Save.Settings.EnglishHelp && !string.IsNullOrEmpty(word.Regional))
                Ui.Label(panel, word.Regional, App.Assets.textFont, 20, Palette.Ink, 40, 492, 640, 36);
            if (App.Sound.Has(word.Audio)) Ui.RoundButton(panel, "icon_sound", 600, 364, 96, 96, Palette.Teal, Color.white, () => App.Sound.Say(word.Audio), null);
            Ui.RoundButton(panel, "icon_x", 600, 36, 96, 84, Color.white, Palette.Ink, Close, "soft");
            Ui.PopIn(Motion, panel);
        }

        void Hop(RectTransform rt)
        {
            var home = Ui.Centre(210, 36, 300, 300);
            Motion.Play(0.45f, t => { if (rt != null) rt.anchoredPosition = home + new Vector2(0, 26 * Ease.Arc(t)); }, Ease.Linear);
        }

        void Close()
        {
            if (_large == null) return;
            _large.gameObject.SetActive(false);
            Destroy(_large.gameObject);
            _large = null;
            App.Sound.Hush();
            DrawCards(false); // the star may be new
        }

        public override void Back()
        {
            if (_large != null) Close();
            else App.Open<HomeScreen>();
        }
    }
}
