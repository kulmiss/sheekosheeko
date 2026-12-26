using Sheeko.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Sheeko.App
{
    /// <summary>The gentle stopping point after a story or a game. Resting is offered as plainly as playing on.</summary>
    public sealed class RewardScreen : GameScreen
    {
        const int Pieces = 22;

        /// <summary>The new sticker, or null when the child already has every one.</summary>
        [System.NonSerialized] public Sticker Sticker;
        /// <summary>Starts the same thing again.</summary>
        public System.Action Again;

        readonly RectTransform[] _confetti = new RectTransform[Pieces];

        protected override void Build()
        {
            Land.Create(Root, Motion, "dusk");
            if (!App.LessMovement)
                for (var i = 0; i < Pieces; i++)
                    _confetti[i] = Ui.Box(Root, Palette.Confetti[i % 4], 30 + i * 57, -760 + i * 317 % 720, 18, 26, 5).rectTransform;

            Idle.Add(Ui.Drawing(Root, "ayeeyo", 56, 190, 392, 490), Idle.Kind.Breathe, 3.4f);
            Ui.TwoLines(Root, App.Assets.titleFont, 60, 28, Palette.Cream, 450, 76, 690, 120).Set(App.Phrase("praise"));

            var card = Ui.Button(Root, "Sticker", 705, 232, 280, 280, null, "good");
            Ui.Raised(card.Body, Color.white, Palette.Shade, 0, 0, 280, 280, 44, 10);
            Idle.Add(Ui.Drawing(card.Body, Sticker != null ? Sticker.Art : "star", 34, 34, 212, 212), Idle.Kind.Swing, 3);
            var rt = (RectTransform)card.transform;
            if (!App.LessMovement)
            {
                rt.localScale = new Vector3(0.2f, 0.2f, 1);
                Motion.Play(0.6f, t => { var k = 0.2f + 0.8f * t; rt.localScale = new Vector3(k, k, 1); }, Ease.Back, 0.15f);
            }

            Ui.WideButton(Root, "aqal", null, App.Phrase("camp"), 34, 440, 552, 290, 116, Palette.Teal, Palette.Shade, Color.white, () => App.Open<CampScreen>());
            Ui.WideButton(Root, "icon_again", Palette.Ink, App.Phrase("again"), 34, 750, 552, 264, 116, Palette.Cream, Palette.Shade, Palette.Ink, () => Again());
            Ui.WideButton(Root, "icon_home", Palette.Ink, App.Phrase("rest"), 34, 1034, 552, 222, 116, Palette.Cream, Palette.Shade, Palette.Ink, Back);
            AddBar(null);

            App.Sound.Play("yay");
            App.Sound.Say(App.Phrase("praise").Audio);
        }

        void Update()
        {
            if (App.LessMovement) return;
            var dt = Mathf.Min(Time.deltaTime, 0.05f);
            for (var i = 0; i < Pieces; i++)
            {
                var p = _confetti[i].anchoredPosition;
                p.y -= (150 + i * 37 % 110) * dt;
                if (p.y < -760) p.y = 60; // falls from the top again
                _confetti[i].anchoredPosition = p;
                _confetti[i].localRotation = Quaternion.Euler(0, 0, Time.time * (60 + i * 23 % 90) + i * 40);
            }
        }

        public override void Back() { App.Open<HomeScreen>(); }
    }
}
