using UnityEngine;

namespace Sheeko.App
{
    public sealed class TitleScreen : GameScreen
    {
        protected override void Build()
        {
            Land.Create(Root, Motion, "dusk");
            Idle.Add(Ui.Drawing(Root, "bigmoon", 716, -60, 540, 540), Idle.Kind.Bob, 6);
            Ui.Picture(Root, "glow", 476, 360, 520, 440, Palette.Ember);

            RectTransform ayeeyo = null;
            Motion.Job hop = null;
            var a = Ui.Button(Root, "Ayeeyo", 800, 205, 392, 480, () =>
            {
                hop?.Stop();
                App.Sound.Say(App.Phrase("welcome").Audio);
                hop = Motion.Play(0.5f, t => ayeeyo.anchoredPosition = new Vector2(ayeeyo.anchoredPosition.x, ayeeyo.sizeDelta.y / -2 + 22 * Ease.Arc(t)), Ease.Linear);
            }, "good");
            ayeeyo = a.Body;
            Idle.Add(Ui.Drawing(a.Body, "ayeeyo", 0, 0, 392, 480), Idle.Kind.Breathe, 3.4f);

            Idle.Add(Ui.Drawing(Root, "word_ri", 470, 428, 150, 150), Idle.Kind.Breathe, 3);
            Ui.Drawing(Root, "word_diin", 500, 560, 140, 140);
            Idle.Add(Ui.Drawing(Root, "fire", 636, 494, 190, 190), Idle.Kind.Flicker, 0.9f);
            for (var i = 0; i < 6; i++) Idle.Add(Ui.Picture(Root, "glow", 180 + i * 173 % 940, 400 + i * 71 % 170, 34, 34, Palette.Hex(0xffe08a)), Idle.Kind.Wander, 7 + i, i * 0.9f);

            foreach (var edge in new[] { true, false })
            {
                var title = Ui.Label(Root, "Sheeko\nSheeko", App.Assets.titleFont, 150, edge ? Palette.TitleEdge : Palette.Cream, 72, edge ? 95 : 86, 680, 300, TextAnchor.MiddleLeft);
                title.lineSpacing = 0.85f;
            }

            var start = Ui.WideButton(Root, "icon_play", Palette.Ink, App.Phrase("start"), 52, 76, 418, 372, 124, Palette.Gold, Palette.GoldEdge, Palette.Ink, () =>
            {
                App.Sound.Play("yay");
                App.Open<ProfilesScreen>();
            });
            Idle.Add(start, Idle.Kind.Pulse, 1.8f);
            AddBar(null);
        }

        public override void Back() { Application.Quit(); }
    }
}
