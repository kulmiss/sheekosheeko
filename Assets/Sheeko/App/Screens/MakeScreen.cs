using System.Collections.Generic;
using Sheeko.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Sheeko.App
{
    /// <summary>
    /// Choose an animal and, if wanted, a nickname. The app has its own letters, because a phone keyboard can bring
    /// links, a microphone button and suggestions with it.
    /// </summary>
    public sealed class MakeScreen : GameScreen
    {
        static readonly string[] Avatars = { "word_geel", "word_libaax", "word_bisad", "word_diin", "word_shimbir", "word_geri" };
        static readonly string[] Rows = { "ABCDEFGHIJ", "KLMNOPQRST", "UVWXYZ'" };

        readonly List<Image> _rings = new List<Image>();
        Text _shown;
        string _name = "", _avatar;
        bool _made;

        protected override void Build()
        {
            Land.Create(Root, Motion, "dusk");
            Ui.Raised(Root, Palette.Cream, Palette.Shade, 132, 22, 1016, 676, 44, 12);
            Ui.TwoLines(Root, App.Assets.titleFont, 42, 21, Palette.Ink, 250, 34, 780, 82).Set(App.Phrase("choose_friend"));

            for (var i = 0; i < Avatars.Length; i++)
            {
                var avatar = Avatars[i];
                var index = i;
                var b = Ui.Button(Root, avatar, 194 + i * 150, 122, 142, 136, () => Pick(index));
                _rings.Add(Ui.Box(b.Body, Palette.Ink, 0, 0, 142, 136, 34));
                Ui.Box(b.Body, Color.white, 7, 7, 128, 122, 28);
                Ui.Drawing(b.Body, avatar, 14, 11, 114, 114);
            }
            Pick(0);

            Ui.Box(Root, Palette.Ink, 194, 272, 744, 86, 26);
            Ui.Box(Root, Color.white, 199, 277, 734, 76, 22);
            _shown = Ui.Label(Root, "", App.Assets.boldFont, 40, Palette.Ink, 226, 280, 680, 70, TextAnchor.MiddleLeft);
            Ui.RoundButton(Root, "icon_check", 958, 268, 128, 94, Palette.Teal, Color.white, Finish, "good");

            const float w = 92, gap = 7;
            for (var r = 0; r < Rows.Length; r++)
            {
                var x = (Stage.Width - (Rows[0].Length * (w + gap) - gap)) / 2;
                foreach (var c in Rows[r])
                {
                    var letter = c;
                    var b = Key("key " + letter, x, r, w, () => Type(letter));
                    Ui.Label(b.Body, letter.ToString(), App.Assets.boldFont, 40, Palette.Ink, 0, 0, w, 90);
                    x += w + gap;
                }
                if (r < Rows.Length - 1) continue;
                var rub = Key("key rub", x + w + gap, r, w * 2 + gap, Rub);
                Ui.Picture(rub.Body, "icon_back", w - 24, 21, 48, 48, Palette.Ink);
            }
            ShowName();
            Ui.RoundButton(Root, "icon_back", 24, 24, 96, 84, Palette.Cream, Palette.Ink, Back);
        }

        TapTarget Key(string name, float x, int row, float w, System.Action tap)
        {
            var b = Ui.Button(Root, name, x, 382 + row * 100, w, 90, tap, "tick");
            b.GetComponent<HitArea>().raycastPadding = new Vector4(-3, -5, -3, -5);
            Ui.Raised(b.Body, Color.white, Palette.Shade, 0, 0, w, 90, 24, 6);
            return b;
        }

        void Pick(int index)
        {
            _avatar = Avatars[index];
            for (var i = 0; i < _rings.Count; i++) _rings[i].enabled = i == index;
        }

        void Type(char letter)
        {
            if (_name.Length >= SaveData.MaxNickname) { App.Sound.Play("soft"); return; }
            _name += _name.Length == 0 ? letter : char.ToLowerInvariant(letter);
            ShowName();
        }

        void Rub()
        {
            if (_name.Length > 0) _name = _name.Substring(0, _name.Length - 1);
            ShowName();
        }

        void ShowName()
        {
            var empty = _name.Length == 0;
            _shown.color = Palette.Fade(Palette.Ink, empty ? 0.5f : 1);
            Ui.SetText(_shown, empty ? (App.Save.Settings.EnglishHelp ? "Naanays (nickname, not needed)" : "Naanays") : _name, 40);
        }

        void Finish()
        {
            if (_made || App.Save.Profiles.Count >= SaveData.MaxProfiles) return;
            _made = true;
            App.AddChild(_name, _avatar);
            App.Open<HomeScreen>();
        }

        public override void Back() { App.Open<ProfilesScreen>(); }
    }
}
