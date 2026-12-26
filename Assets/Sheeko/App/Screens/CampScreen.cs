using System.Collections.Generic;
using Sheeko.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Sheeko.App
{
    /// <summary>The child's own camp. Stickers are dragged around, the moon changes the time of day and the drum starts a dance.</summary>
    public sealed class CampScreen : GameScreen
    {
        const float TrayTop = 574, Beat = 0.5f;

        sealed class Piece
        {
            public CampItem Item;
            public Sticker Sticker;
            public RectTransform Rect, Body;
            public float Hop, Turn;
        }

        readonly List<Piece> _pieces = new List<Piece>();
        Land _land;
        RectTransform _yard;
        Image _orb;
        Ui.Pair _danceText;
        GameObject _tipBox;
        Tray _tray;
        Sparkles _sparkles;
        bool _dancing;
        float _danceTime;

        protected override void Build()
        {
            CampRules.Sort(App.Child, App.Content);
            _land = Land.Create(Root, Motion, Sky);
            var orb = Ui.Button(Root, "Day and night", 560, 10, 170, 170, ChangeTime, "good");
            _orb = Ui.Drawing(orb.Body, Orb, 0, 0, 170, 170);
            Idle.Add(orb.Body, Idle.Kind.Bob, 5);

            _tipBox = Ui.Node(Root, "Tip", 400, 250, 480, 120).gameObject;
            Ui.Raised(_tipBox.transform, Palette.Cream, Palette.Shade, 0, 0, 480, 120, 40, 9);
            Ui.TwoLines(_tipBox.transform, App.Assets.titleFont, 42, 24, Palette.Ink, 20, 10, 440, 100).Set(App.Phrase("decorate"));

            _yard = Ui.Node(Root, "Yard", 0, 0, Stage.Width, Stage.Height);
            foreach (var c in App.Child.Camp) AddPiece(c);

            var dance = Ui.Button(Root, "Dance", 140, 24, 270, 84, () => Dance(!_dancing), "leap");
            Ui.Raised(dance.Body, Palette.Coral, Palette.Shade, 0, 0, 270, 84, 34, 8);
            Ui.Drawing(dance.Body, "drum", 14, 9, 66, 66);
            _danceText = Ui.TwoLines(dance.Body, App.Assets.titleFont, 32, 19, Palette.Ink, 88, 8, 168, 70).Set(App.Phrase("dance"));

            _sparkles = Sparkles.Create(Root);
            _tray = new Tray(Root, Palette.Red, TrayTop, App.Child.Stickers.Count, 0, FillSlot, TapSlot);
            AddBar("icon_home");
            ShowTip();
        }

        string Sky => App.Child.CampDay ? "day" : "night";
        string Orb => App.Child.CampDay ? "sun" : "bigmoon";

        void ShowTip() { _tipBox.SetActive(App.Child.Camp.Count == 0); }

        void ChangeTime()
        {
            App.Child.CampDay = !App.Child.CampDay;
            App.SaveSoon();
            _land.ChangeSky(Sky, 0.8f);
            _orb.sprite = App.Assets.Sprite(Orb);
        }

        // ---------- the tray

        void FillSlot(int i, TapTarget slot)
        {
            var s = App.Content.Sticker(App.Child.Stickers[i]);
            var placed = CampRules.Find(App.Child, s.Id) != null;
            Ui.Raised(slot.Body, placed ? Palette.Gold : Palette.Cream, Palette.Shade, 0, 0, 92, 88, 24, 6);
            Ui.Drawing(slot.Body, s.Art, 10, 8, 72, 72).color = Palette.Fade(Color.white, placed ? 0.4f : 1);
            if (!placed) return;
            Ui.Picture(slot.Body, "circle", 60, -6, 36, 36, Palette.Teal);
            Ui.Picture(slot.Body, "icon_check", 66, 0, 24, 24);
        }

        void TapSlot(int i)
        {
            var s = App.Content.Sticker(App.Child.Stickers[i]);
            var piece = _pieces.Find(p => p.Sticker == s);
            if (piece != null)
            {
                CampRules.Remove(App.Child, s.Id);
                piece.Rect.gameObject.SetActive(false);
                Destroy(piece.Rect.gameObject);
                _pieces.Remove(piece);
            }
            else
            {
                // new stickers land in different places, so they do not hide each other
                var item = CampRules.Add(App.Child, s, 120 + App.Random.Next(1000 - (int)s.Size));
                if (item == null) return;
                piece = AddPiece(item);
                Ui.PopIn(Motion, piece.Rect);
                _sparkles.Burst(item.X + s.Size / 2, item.Y + s.Size / 2, 8);
            }
            Changed();
        }

        void Changed()
        {
            CampRules.Sort(App.Child, App.Content);
            foreach (var c in App.Child.Camp) _pieces.Find(p => p.Item == c).Rect.SetAsLastSibling();
            _tray.Refresh();
            ShowTip();
            App.SaveSoon();
        }

        // ---------- stickers in the camp

        Piece AddPiece(CampItem item)
        {
            var s = App.Content.Sticker(item.Sticker);
            var p = new Piece { Item = item, Sticker = s, Rect = Ui.Node(_yard, s.Id, item.X, item.Y, s.Size, s.Size) };
            p.Rect.gameObject.AddComponent<HitArea>();
            p.Body = Ui.Node(p.Rect, "Body", 0, 0, s.Size, s.Size);
            p.Body.pivot = new Vector2(0.5f, 0);
            p.Body.anchoredPosition = new Vector2(s.Size / 2, -s.Size);
            if (s.Art == "fire")
            {
                var glow = Ui.Picture(p.Body, "glow", -s.Size * 0.8f, -s.Size * 0.7f, s.Size * 2.6f, s.Size * 2.6f, Palette.Ember);
                Idle.Add(glow, Idle.Kind.Breathe, 2);
            }
            var art = Ui.Drawing(p.Body, s.Art, 0, 0, s.Size, s.Size);
            if (s.Art == "fire") Idle.Add(art, Idle.Kind.Flicker, 0.7f);
            else if (s.Flies) Idle.Add(art, Idle.Kind.Bob, 3, item.X);
            else if (!s.Still) Idle.Add(art, Idle.Kind.Breathe, 3, item.X);

            var drag = p.Rect.gameObject.AddComponent<DragArea>();
            var grip = Vector2.zero;
            var start = Vector2.zero;
            var moved = false;
            drag.Down = at =>
            {
                grip = at - new Vector2(item.X, item.Y);
                start = at;
                moved = false;
                App.Sound.Play("pop");
                p.Rect.SetAsLastSibling();
                p.Rect.localScale = new Vector3(1.06f, 1.06f, 1);
            };
            drag.Moved = at =>
            {
                if (!moved && (at - start).magnitude < 8) return; // a tap is never perfectly still
                moved = true;
                CampRules.Move(App.Child, item, s, at.x - grip.x, at.y - grip.y);
                p.Rect.anchoredPosition = Ui.Centre(item.X, item.Y, s.Size, s.Size);
            };
            drag.Up = () =>
            {
                p.Rect.localScale = Vector3.one;
                if (!moved) Poke(p);
                Changed();
            };
            _pieces.Add(p);
            return p;
        }

        void Poke(Piece p)
        {
            var word = App.Content.Words.Find(w => w.Art == p.Sticker.Art);
            if (word != null) App.Sound.Say(word.Audio);
            if (p.Sticker.Art == "drum") { Dance(!_dancing); return; }
            App.Sound.Play("leap");
            Motion.Play(0.6f, t => { p.Hop = 40 * Ease.Arc(t); p.Turn = Mathf.Sin(t * 4 * Mathf.PI) * 9 * (1 - t); }, Ease.Linear);
        }

        // ---------- the dance

        void Dance(bool on)
        {
            _dancing = on;
            _danceTime = 0;
            _danceText.Set(App.Phrase(on ? "stop" : "dance"));
            App.Sound.Tune(on ? "camp_dance" : "camp_tune");
        }

        void Update()
        {
            if (_dancing)
            {
                var before = (int)(_danceTime / (Beat * 4));
                _danceTime += Mathf.Min(Time.deltaTime, 0.05f);
                if ((int)(_danceTime / (Beat * 4)) != before) _sparkles.Burst(120 + Random.value * 1040, 160 + Random.value * 260, 8);
            }
            for (var i = 0; i < _pieces.Count; i++)
            {
                var p = _pieces[i];
                float hop = p.Hop, turn = p.Turn;
                if (_dancing && !App.LessMovement && !p.Sticker.Still)
                {
                    // neighbours step on opposite beats
                    var a = (_danceTime / Beat + i % 2) * Mathf.PI;
                    hop += Mathf.Abs(Mathf.Sin(a)) * 26;
                    turn += Mathf.Sin(a) * 8;
                }
                p.Body.anchoredPosition = new Vector2(p.Sticker.Size / 2, -p.Sticker.Size + hop);
                p.Body.localRotation = Quaternion.Euler(0, 0, turn);
            }
        }

        public override void Back() { App.Open<HomeScreen>(); }
    }
}
