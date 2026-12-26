using Sheeko.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Sheeko.App
{
    /// <summary>A sum that keeps young children out of the grown-ups' area.</summary>
    public sealed class GateScreen : GameScreen
    {
        /// <summary>Where "back" goes.</summary>
        public bool FromHome;

        ParentGate _gate;
        Text _sum, _typed, _wrong, _wrongSomali;

        protected override void Build()
        {
            Ui.Fill(Root, Color.white, -Stage.Width, -Stage.Height, Stage.Width * 3, Stage.Height * 3);
            Ui.Fill(Root, Palette.DeepGreen, -Stage.Width, -Stage.Height, Stage.Width + 560, Stage.Height * 3);
            var lines = App.Content.Parents;
            Ui.Label(Root, lines.Get("gateTitle", false), App.Assets.titleFont, 54, Color.white, 56, 170, 470, 70, TextAnchor.MiddleLeft);
            Ui.Label(Root, lines.Get("gateTitle", true), App.Assets.titleFont, 36, Palette.Gold, 56, 240, 470, 50, TextAnchor.MiddleLeft);
            Ui.Paragraph(Root, lines.Get("gateAsk", false), App.Assets.textFont, 25, Color.white, 56, 320, 460, 120);
            Ui.Paragraph(Root, lines.Get("gateAsk", true), App.Assets.textFont, 25, Color.white, 56, 450, 460, 120);

            _gate = new ParentGate(App.Random);
            _sum = Ui.Label(Root, "", App.Assets.titleFont, 64, Palette.Ink, 640, 60, 330, 90, TextAnchor.MiddleRight);
            Ui.Box(Root, Palette.Hex(0xefe9f3), 990, 60, 140, 90, 24);
            _typed = Ui.Label(Root, "", App.Assets.titleFont, 64, Palette.Ink, 990, 60, 140, 90);
            _wrong = Ui.Label(Root, "", App.Assets.textFont, 22, Palette.Danger, 640, 156, 560, 30);
            _wrongSomali = Ui.Label(Root, "", App.Assets.textFont, 22, Palette.Danger, 640, 184, 560, 30);
            for (var i = 0; i < 12; i++)
            {
                if (i == 9) continue;
                var digit = i == 10 ? 0 : i + 1;
                var rub = i == 11;
                float x = 700 + i % 3 * 150, y = 230 + i / 3 * 114;
                var b = Ui.Button(Root, rub ? "rub" : "digit " + digit, x, y, 136, 100, () => { if (rub) _gate.Rub(); else Type(digit); Show(); }, "tick");
                b.GetComponent<HitArea>().raycastPadding = new Vector4(-6, -6, -6, -6);
                Ui.Raised(b.Body, Palette.Hex(0xefe9f3), Palette.Shade, 0, 0, 136, 100, 30, 6);
                if (rub) Ui.Picture(b.Body, "icon_back", 44, 26, 48, 48, Palette.Ink);
                else Ui.Label(b.Body, digit.ToString(), App.Assets.titleFont, 44, Palette.Ink, 0, 0, 136, 100);
            }
            Show();
            Ui.RoundButton(Root, "icon_back", 24, 24, 96, 84, Color.white, Palette.Ink, Back);
        }

        void Type(int digit)
        {
            if (_gate.Type(digit)) App.Open<ParentScreen>(s => s.FromHome = FromHome);
        }

        void Show()
        {
            _sum.text = _gate.A + " x " + _gate.B + " =";
            _typed.text = _gate.Typed;
            _wrong.text = _gate.WasWrong ? App.Content.Parents.Get("gateWrong", false) : "";
            _wrongSomali.text = _gate.WasWrong ? App.Content.Parents.Get("gateWrong", true) : "";
        }

        public override void Back()
        {
            if (FromHome) App.Open<HomeScreen>();
            else App.Open<ProfilesScreen>();
        }
    }
}
