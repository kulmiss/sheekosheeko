using UnityEngine;

namespace Sheeko.App
{
    /// <summary>The map: stories, words, games and the child's own camp.</summary>
    public sealed class HomeScreen : GameScreen
    {
        protected override void Build()
        {
            Land.Create(Root, Motion, "day");
            Idle.Add(Ui.Drawing(Root, "sun", 566, -34, 170, 170), Idle.Kind.Bob, 6);

            var stories = Place("stories", 36, 150, 400, 480, () => App.Open<StoriesScreen>(), 0);
            Ui.Drawing(stories, "acacia", 0, -14, 400, 400);
            Ui.Drawing(stories, "ayeeyo", 180, 156, 182, 228);
            Ui.Drawing(stories, "word_diin", 66, 284, 104, 104);
            Plank(stories, "stories", 400, 382);

            var words = Place("words", 420, 366, 252, 326, () => App.Open<WordsScreen>(), 0.08f);
            Ui.Drawing(words, "word_bisad", 20, 0, 124, 124);
            Ui.Drawing(words, "word_moos", 126, 16, 116, 116);
            Ui.Drawing(words, "basket", 13, 14, 226, 226);
            Plank(words, "words", 252, 228);

            var games = Place("games", 676, 226, 262, 350, () => App.Open<GamesScreen>(), 0.16f);
            Ui.Drawing(games, "drum", 0, 18, 224, 224);
            Ui.Drawing(games, "star", 166, 0, 94, 94);
            Ui.Drawing(games, "word_afar", 176, 118, 94, 94);
            Plank(games, "games", 262, 248);

            var camp = Place("camp", 940, 300, 316, 390, () => App.Open<CampScreen>(), 0.24f);
            Ui.Drawing(camp, "aqal", 0, 0, 312, 284);
            Ui.Drawing(camp, "word_ri", 206, 172, 118, 118);
            Plank(camp, "camp", 316, 290);

            NameBadge();
            AddAdultButton(Palette.Cream, Palette.Ink);
            AddBar("icon_back");
        }

        void NameBadge()
        {
            var name = Ui.Label(Root, App.Child.Nickname, App.Assets.titleFont, 34, Palette.Ink, 232, 24, 280, 84, TextAnchor.MiddleLeft);
            var pill = Ui.Raised(Root, Palette.Cream, Palette.Shade, 140, 24, 120 + name.preferredWidth, 84, 42, 7);
            Ui.Drawing(Root, App.Child.Avatar, 152, 30, 72, 72);
            // the pill is as wide as the name, so it is made after it but drawn below it
            name.transform.SetSiblingIndex(pill.transform.GetSiblingIndex() + 1);
        }

        RectTransform Place(string name, float x, float y, float w, float h, System.Action go, float delay)
        {
            var b = Ui.Button(Root, name, x, y, w, h, go, "good");
            b.GetComponent<HitArea>().raycastPadding = Vector4.zero;
            Ui.PopIn(Motion, (RectTransform)b.transform, delay);
            return b.Body;
        }

        void Plank(RectTransform place, string phrase, float w, float y)
        {
            Ui.Raised(place, Palette.Cream, Palette.Shade, w / 2 - 122, y, 244, 88, 26, 7);
            Ui.TwoLines(place, App.Assets.titleFont, 36, 20, Palette.Ink, w / 2 - 110, y + 5, 220, 78).Set(App.Phrase(phrase));
        }

        public override void Back() { App.Open<ProfilesScreen>(); }
    }
}
