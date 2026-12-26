using Sheeko.Core;
using UnityEngine;

namespace Sheeko.App
{
    /// <summary>"Who is playing?" Up to three children share one phone.</summary>
    public sealed class ProfilesScreen : GameScreen
    {
        const float Width = 236, Gap = 48;

        protected override void Build()
        {
            Land.Create(Root, Motion, "dusk");
            Ui.TwoLines(Root, App.Assets.titleFont, 62, 28, Palette.Cream, 160, 104, 960, 116).Set(App.Phrase("who"));
            var children = App.Save.Profiles;
            var n = children.Count + (children.Count < SaveData.MaxProfiles ? 1 : 0);
            var left = (Stage.Width - n * Width - (n - 1) * Gap) / 2;
            for (var i = 0; i < n; i++)
            {
                var child = i < children.Count ? children[i] : null;
                var b = Ui.Button(Root, child == null ? "Add" : "Child " + i, left + i * (Width + Gap), 262, Width, 330, () => Choose(child), child == null ? "pop" : "good");
                Ui.Picture(b.Body, "circle", 0, 8, Width, Width, Palette.Shade);
                Ui.Picture(b.Body, "circle", 0, 0, Width, Width, child == null ? Palette.Fade(Palette.Cream, 0.35f) : Palette.Cream);
                if (child == null)
                {
                    Ui.Picture(b.Body, "icon_plus", 58, 58, 120, 120, Palette.Cream);
                    Ui.TwoLines(b.Body, App.Assets.titleFont, 40, 22, Palette.Cream, 0, 250, Width, 80).Set(App.Phrase("add_child"));
                }
                else
                {
                    Ui.Drawing(b.Body, child.Avatar, 22, 20, 192, 192);
                    Ui.Label(b.Body, child.Nickname, App.Assets.titleFont, 40, Palette.Cream, -16, 252, Width + 32, 60);
                }
                Ui.PopIn(Motion, (RectTransform)b.transform, i * 0.08f);
            }
            AddAdultButton(Palette.Fade(Palette.Cream, 0.35f), Palette.Cream);
            AddBar("icon_back");
            App.Sound.Say(App.Phrase("who").Audio);
        }

        void Choose(Profile child)
        {
            if (child == null) { App.Open<MakeScreen>(); return; }
            App.ChooseChild(child);
            App.Open<HomeScreen>();
        }

        public override void Back() { App.Open<TitleScreen>(); }
    }
}
