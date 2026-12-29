using System.Collections.Generic;
using Sheeko.Core;
using UnityEngine;

namespace Sheeko.App
{
    /// <summary>The shelf of stories, three at a time.</summary>
    public sealed class StoriesScreen : GameScreen
    {
        const int PerPage = 3;
        const float Width = 336, Height = 420, Gap = 32;
        static readonly Color[] Covers = { Palette.Teal, Palette.Night, Palette.Red };

        readonly List<GameObject> _books = new List<GameObject>();
        int _page;

        /// <summary>The story the child comes from, so the shelf opens where it stands.</summary>
        [System.NonSerialized] public Story From;

        protected override void Build()
        {
            Land.Create(Root, Motion, "dusk");
            Ui.TwoLines(Root, App.Assets.titleFont, 60, 28, Palette.Cream, 240, 50, 800, 112).Set(App.Phrase("stories"));
            if (App.Content.Stories.Count > PerPage)
            {
                Ui.RoundButton(Root, "icon_back", 20, 340, 80, 100, Palette.Cream, Palette.Ink, () => Turn(-1), "page");
                Ui.RoundButton(Root, "icon_next", 1180, 340, 80, 100, Palette.Cream, Palette.Ink, () => Turn(1), "page");
            }
            if (From != null) _page = App.Content.Stories.IndexOf(From) / PerPage;
            ShowPage();
            AddBar("icon_home");
        }

        void Turn(int by)
        {
            var pages = (App.Content.Stories.Count + PerPage - 1) / PerPage;
            _page = (_page + by + pages) % pages;
            ShowPage();
        }

        void ShowPage()
        {
            foreach (var b in _books) { b.SetActive(false); Destroy(b); }
            _books.Clear();
            var all = App.Content.Stories;
            int first = _page * PerPage, n = Mathf.Min(PerPage, all.Count - first);
            var left = (Stage.Width - n * Width - (n - 1) * Gap) / 2;
            for (var i = 0; i < n; i++) AddBook(all[first + i], first + i, left + i * (Width + Gap), i * 0.08f);
        }

        void AddBook(Story story, int index, float x, float delay)
        {
            var b = Ui.Button(Root, story.Id, x, 206, Width, Height, () => App.Open<StoryCallScreen>(s => s.Story = story), "good");
            _books.Add(b.gameObject);
            var colour = Covers[index % Covers.Length];
            Ui.Raised(b.Body, colour, Palette.Shade, 0, 0, Width, Height, 32, 12);
            Ui.Box(b.Body, Palette.Fade(Palette.Ink, 0.25f), 0, 0, 22, Height, 11);
            Ui.Box(b.Body, Palette.Cream, 34, 20, Width - 54, 250, 24);
            Ui.Drawing(b.Body, story.Cover, 68, 32, Width - 122, 226);
            Ui.TwoLines(b.Body, App.Assets.titleFont, 34, 20, Color.white, 34, 278, Width - 54, 82).Set(story.TitleSomali, story.TitleEnglish);

            // the golden stars found so far
            App.Child.Stories.TryGetValue(story.Id, out var record);
            var pages = story.Pages.Count;
            var step = Mathf.Min(28, (Width - 60) / pages);
            for (var i = 0; i < pages; i++)
                Ui.Picture(b.Body, "star", 34 + (Width - 54 - pages * step) / 2 + i * step, 372, step - 2, step - 2, record != null && record.Stars.Contains(i) ? Color.white : new Color(1, 1, 1, 0.28f));
            if (record != null && record.Finished > 0)
            {
                Ui.Picture(b.Body, "circle", Width - 78, 12, 64, 64, Palette.Teal);
                Ui.Picture(b.Body, "icon_check", Width - 68, 22, 44, 44);
            }
            Ui.PopIn(Motion, (RectTransform)b.transform, delay);
        }

        public override void Back() { App.Open<HomeScreen>(); }
    }
}
