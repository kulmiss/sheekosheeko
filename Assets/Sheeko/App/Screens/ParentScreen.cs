using System;
using Sheeko.Core;
using UnityEngine;

namespace Sheeko.App
{
    /// <summary>For grown-ups, in English or Somali: progress, the story texts, settings and who made what.</summary>
    public sealed class ParentScreen : GameScreen
    {
        const float Left = 352, Width = 876;
        static readonly string[] Tabs = { "progress", "storyHelp", "settings", "about" };
        static readonly Color Track = Palette.Hex(0xe9e4ee);

        /// <summary>Where "back" goes. After choosing or deleting a child it goes to "Who is playing?", so nobody plays on as another child.</summary>
        public bool FromHome;

        RectTransform _page;
        int _tab, _story;
        bool _sure;
        float _sureFrom;

        protected override void Build()
        {
            Ui.Fill(Root, Color.white, -Stage.Width, -Stage.Height, Stage.Width * 3, Stage.Height * 3);
            Ui.Fill(Root, Palette.Gold, -Stage.Width, -Stage.Height, Stage.Width + 300, Stage.Height * 3);
            Show(0);
        }

        string T(string id) => App.Content.Parents.Get(id, App.Save.Settings.ParentsInSomali);

        void Show(int tab)
        {
            _tab = tab;
            if (_page != null) { _page.gameObject.SetActive(false); Destroy(_page.gameObject); }
            _page = Ui.Node(Root, "Page", 0, 0, Stage.Width, Stage.Height);
            Ui.Label(_page, T("title"), App.Assets.titleFont, 42, Palette.Ink, 34, 34, 244, 60, TextAnchor.MiddleLeft);
            for (var i = 0; i < Tabs.Length; i++)
            {
                var index = i;
                TextButton(T(Tabs[i]), 22, 116 + i * 78, 256, 64, i == tab ? Palette.Ink : Palette.Gold, i == tab ? Color.white : Palette.Ink, () => { _sure = false; Show(index); });
            }
            TextButton(T("back"), 22, 626, 256, 64, Color.white, Palette.Ink, Back);
            switch (tab)
            {
                case 0: ShowProgress(); break;
                case 1: ShowStory(); break;
                case 2: ShowSettings(); break;
                default: ShowAbout(); break;
            }
        }

        void TextButton(string text, float x, float y, float w, float h, Color back, Color ink, Action tap)
        {
            var b = Ui.Button(_page, text, x, y, w, h, tap, "tick");
            b.GetComponent<HitArea>().raycastPadding = new Vector4(-4, -6, -4, -6);
            Ui.Box(b.Body, back, 0, 0, w, h, 22);
            Ui.Label(b.Body, text, App.Assets.boldFont, 23, ink, 16, 0, w - 32, h);
        }

        void Heading(string text, float y) => Ui.Label(_page, text, App.Assets.titleFont, 30, Palette.Ink, Left, y, Width, 40, TextAnchor.MiddleLeft);
        void Body(string text, float y, float h, int size = 21) => Ui.Paragraph(_page, text, App.Assets.textFont, size, Palette.Ink, Left, y, Width, h);

        // ---------- progress

        void ShowProgress()
        {
            var child = App.Child;
            if (child == null) { Body(T("noChild"), 60, 80, 26); return; }
            var all = App.Save.Profiles;
            for (var i = 0; i < all.Count; i++)
            {
                var p = all[i];
                var x = Left + i * 292;
                var b = Ui.Button(_page, "child " + i, x, 26, 280, 84, () => { if (p != child) FromHome = false; App.ChooseChild(p); Show(0); }, "tick");
                b.GetComponent<HitArea>().raycastPadding = Vector4.zero;
                Ui.Box(b.Body, p == child ? Palette.Gold : Track, 0, 0, 280, 84, 26);
                Ui.Drawing(b.Body, p.Avatar, 10, 8, 68, 68);
                Ui.Label(b.Body, p.Nickname, App.Assets.titleFont, 30, Palette.Ink, 88, 0, 180, 84, TextAnchor.MiddleLeft);
            }
            Figure(0, Progress.Met(child, App.Content), string.Format(T("met"), App.Content.GameWords.Count));
            Figure(1, Progress.StoriesFinished(child, App.Content), string.Format(T("finished"), App.Content.Stories.Count));
            Figure(2, Progress.LettersTraced(child, App.Content), T("traced"));

            // two columns, first down and then across
            var groups = App.Content.Groups;
            var rows = (groups.Count + 1) / 2;
            for (var i = 0; i < groups.Count; i++)
            {
                var g = groups[i];
                float x = Left + i / rows * 452, y = 258 + i % rows * 39;
                int met = Progress.Met(child, App.Content, g.Id), of = App.Content.GameWords.FindAll(w => w.Category == g.Id).Count;
                Ui.Label(_page, App.Save.Settings.ParentsInSomali ? g.Somali : g.English, App.Assets.textFont, 21, Palette.Ink, x, y, 116, 30, TextAnchor.MiddleLeft);
                Ui.Box(_page, Track, x + 122, y + 3, 224, 24, 12);
                if (met > 0) Ui.Box(_page, Palette.DeepGreen, x + 122, y + 3, Mathf.Max(24, 224f * met / of), 24, 12);
                Ui.Label(_page, met + " / " + of, App.Assets.textFont, 20, Palette.Ink, x + 350, y, 74, 30, TextAnchor.MiddleRight);
            }

            Heading(T("practise"), 466);
            var weak = Progress.ToPractise(child, App.Content, 6);
            Body(T(weak.Count > 0 ? "practiseNote" : "practiseNone"), 508, 34, 20);
            for (var i = 0; i < weak.Count; i++)
            {
                var x = Left + i * 146;
                Ui.Box(_page, Palette.Cream, x, 552, 136, 140, 24);
                Ui.Drawing(_page, weak[i].Art, x + 32, 560, 72, 72);
                Ui.Label(_page, weak[i].Somali, App.Assets.boldFont, 21, Palette.Ink, x + 6, 632, 124, 28);
                Ui.Label(_page, weak[i].English, App.Assets.textFont, 17, Palette.Ink, x + 6, 660, 124, 24);
            }
        }

        void Figure(int column, int number, string text)
        {
            var x = Left + column * 292;
            Ui.Label(_page, number.ToString(), App.Assets.titleFont, 60, Palette.DeepGreen, x, 118, 280, 70, TextAnchor.MiddleLeft);
            Ui.Paragraph(_page, text, App.Assets.textFont, 19, Palette.Ink, x, 182, 270, 62);
        }

        // ---------- the story texts

        void ShowStory()
        {
            var stories = App.Content.Stories;
            var s = stories[_story];
            if (stories.Count > 1)
            {
                Ui.RoundButton(_page, "icon_back", Left, 26, 76, 72, Track, Palette.Ink, () => TurnStory(-1), "page");
                Ui.RoundButton(_page, "icon_next", Left + Width - 76, 26, 76, 72, Track, Palette.Ink, () => TurnStory(1), "page");
            }
            Ui.Label(_page, s.TitleSomali, App.Assets.titleFont, 34, Palette.Ink, Left + 90, 22, Width - 180, 44);
            Ui.Label(_page, s.TitleEnglish, App.Assets.textFont, 21, Palette.Ink, Left + 90, 66, Width - 180, 30);
            Ui.Label(_page, T(s.Origin) + ". " + s.Source, App.Assets.textFont, 18, Palette.Ink, Left, 106, Width, 26);
            Body(T("sayAloud"), 136, 32, 20);
            var step = 516f / s.Pages.Count;
            for (var i = 0; i < s.Pages.Count; i++)
            {
                var y = 180 + i * step;
                if (i % 2 == 0) Ui.Box(_page, Palette.Hex(0xf6f2f8), Left - 14, y, Width + 28, step, 12);
                Ui.Label(_page, (i + 1).ToString(), App.Assets.titleFont, 24, Palette.DeepGreen, Left, y, 34, step, TextAnchor.MiddleLeft);
                Ui.Label(_page, s.Pages[i].Somali, App.Assets.boldFont, 20, Palette.Ink, Left + 44, y + 2, Width - 50, step / 2, TextAnchor.MiddleLeft);
                Ui.Label(_page, s.Pages[i].English, App.Assets.textFont, 17, Palette.Ink, Left + 44, y + step / 2 - 2, Width - 50, step / 2, TextAnchor.MiddleLeft);
            }
        }

        void TurnStory(int by)
        {
            var n = App.Content.Stories.Count;
            _story = (_story + by + n) % n;
            Show(1);
        }

        // ---------- settings

        void ShowSettings()
        {
            var s = App.Save.Settings;
            Heading(T("settings"), 30);
            Switch(0, "sound", s.Sound, () => s.Sound = !s.Sound);
            Switch(1, "music", s.Music, () => s.Music = !s.Music);
            Switch(2, "english", s.EnglishHelp, () => s.EnglishHelp = !s.EnglishHelp);
            Switch(3, "movement", s.LessMovement, () => s.LessMovement = !s.LessMovement);
            Row(4, "language");
            TextButton("English", Left + 556, 90 + 4 * 78, 150, 60, s.ParentsInSomali ? Track : Palette.Teal, s.ParentsInSomali ? Palette.Ink : Color.white, () => Set(() => s.ParentsInSomali = false));
            TextButton("Soomaali", Left + 718, 90 + 4 * 78, 150, 60, s.ParentsInSomali ? Palette.Teal : Track, s.ParentsInSomali ? Color.white : Palette.Ink, () => Set(() => s.ParentsInSomali = true));

            if (App.Child != null)
            {
                Ui.Drawing(_page, App.Child.Avatar, Left, 502, 60, 60);
                Ui.Label(_page, App.Child.Nickname, App.Assets.titleFont, 28, Palette.Ink, Left + 74, 502, 330, 60, TextAnchor.MiddleLeft);
                TextButton(T(_sure ? "deleteSure" : "delete"), Left + 426, 502, 442, 60, _sure ? Palette.Danger : Track, _sure ? Color.white : Palette.Danger, Delete);
            }
            Body(T("privacy"), 592, 96, 20);
        }

        void Row(int i, string text) => Ui.Label(_page, T(text), App.Assets.textFont, 24, Palette.Ink, Left, 90 + i * 78, 540, 60, TextAnchor.MiddleLeft);

        void Switch(int i, string text, bool on, Action flip)
        {
            Row(i, text);
            TextButton(T(on ? "on" : "off"), Left + 718, 90 + i * 78, 150, 60, on ? Palette.Teal : Track, on ? Color.white : Palette.Ink, () => Set(flip));
        }

        void Set(Action change)
        {
            change();
            _sure = false;
            App.Sound.Apply(App.Save.Settings);
            App.SaveSoon();
            Show(2);
        }

        void Delete()
        {
            // two taps, because there is no way back
            if (_sure && Time.unscaledTime < _sureFrom) return; // a quick double tap is not an answer
            _sureFrom = Time.unscaledTime + 0.8f;
            if (_sure) { App.DeleteChild(); FromHome = false; }
            _sure = !_sure;
            Show(2);
        }

        // ---------- about

        void ShowAbout()
        {
            Heading(T("aboutText"), 30); Body(T("aboutTextBody"), 72, 60);
            Heading(T("aboutVoices"), 150); Body(T("aboutVoicesBody"), 192, 64);
            Heading(T("aboutArt"), 276); Body(T("aboutArtBody"), 318, 100);
            Body(T("privacy"), 440, 100);
            Ui.Label(_page, "Sheeko Sheeko " + Application.version, App.Assets.textFont, 18, Palette.Ink, Left, 660, Width, 30, TextAnchor.MiddleLeft);
        }

        public override void Back()
        {
            if (FromHome && App.Child != null) App.Open<HomeScreen>();
            else App.Open<ProfilesScreen>();
        }
    }
}
