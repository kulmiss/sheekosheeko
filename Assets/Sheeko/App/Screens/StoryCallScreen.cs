using Sheeko.Core;
using UnityEngine;

namespace Sheeko.App
{
    /// <summary>Ayeeyo calls "Sheeko sheeko!" and the child taps to answer "Sheeko xariir!".</summary>
    public sealed class StoryCallScreen : GameScreen
    {
        [System.NonSerialized] public Story Story;
        bool _answered;

        protected override void Build()
        {
            Land.Create(Root, Motion, "dusk");
            Ui.Picture(Root, "glow", 400, 340, 520, 440, Palette.Ember);
            Idle.Add(Ui.Drawing(Root, "fire", 560, 470, 200, 200), Idle.Kind.Flicker, 0.9f);
            Idle.Add(Ui.Drawing(Root, "ayeeyo", 110, 170, 416, 510), Idle.Kind.Breathe, 3.4f);

            var bubble = Ui.Button(Root, "Call", 480, 110, 600, 170, () => App.Sound.Say(App.Phrase("call").Audio));
            Ui.Raised(bubble.Body, Palette.Cream, Palette.Shade, 0, 0, 600, 170, 48, 10);
            Ui.TwoLines(bubble.Body, App.Assets.titleFont, 72, 28, Palette.Ink, 24, 18, 552, 134).Set(App.Phrase("call"));

            var reply = Ui.WideButton(Root, "icon_play", Palette.Ink, App.Phrase("reply"), 50, 660, 362, 520, 150, Palette.Gold, Palette.GoldEdge, Palette.Ink, Answer);
            Idle.Add(reply, Idle.Kind.Pulse, 1.5f);
            AddBar("icon_back");
            App.Sound.Say(App.Phrase("call").Audio);
        }

        void Answer()
        {
            if (_answered) return;
            _answered = true;
            App.Sound.Play("yay");
            var length = App.Sound.Say(App.Phrase("reply").Audio);
            Motion.After(Mathf.Max(0.35f, length), () => App.Open<StoryScreen>(s => s.Story = Story));
        }

        public override void Back() { App.Open<StoriesScreen>(s => s.From = Story); }
    }
}
