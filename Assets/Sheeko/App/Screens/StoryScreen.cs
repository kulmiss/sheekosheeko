using System;
using System.Collections.Generic;
using Sheeko.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Sheeko.App
{
    /// <summary>
    /// Reads a story. Words light up as a recording reads them, or when they are tapped. Without a recording
    /// the pictures also act by themselves, so a child who cannot read can follow. Every picture says its name and does something,
    /// and one picture on each page hides a golden star.
    /// </summary>
    public sealed class StoryScreen : GameScreen
    {
        const float PageTurnLock = 0.5f;
        const float SlowReader = 1.6f;
        const float PanelTop = 548, PanelHeight = 150;

        [NonSerialized] public Story Story;

        StorySession _session;
        Land _land;
        RectTransform _page, _panel;
        Sparkles _sparkles;
        readonly List<Action> _acts = new List<Action>();
        Motion.Job _actJob;
        readonly List<Image> _marks = new List<Image>();
        Image[] _beads;
        ReadingTimes _times;
        float _clock;
        bool _reading, _spoken;
        int _lit = -1;
        float _lockedUntil;
        GameObject _tag, _starBadge, _prev;
        Motion.Job _tagJob, _wordJob;
        TapTarget _next;
        Idle _nextPulse;

        protected override void Build()
        {
            _session = new StorySession(Story, App.Child, App.Review);
            _land = Land.Create(Root, Motion, _session.Page.Sky);
            _page = Ui.Node(Root, "Page", 0, 0, Stage.Width, Stage.Height);
            BuildBeads();
            _panel = Ui.Node(Root, "Panel", 0, 0, Stage.Width, Stage.Height);
            _prev = Ui.RoundButton(Root, "icon_back", 24, PanelTop + 13, 116, 124, Palette.Cream, Palette.Ink, PreviousPage, "page").gameObject;
            _next = Ui.RoundButton(Root, "icon_next", 1140, PanelTop + 13, 116, 124, Palette.Coral, Palette.Ink, NextPage, "page");
            _sparkles = Sparkles.Create(Root);
            AddBar("icon_home");
            ShowPage();
        }

        void BuildBeads()
        {
            var n = Story.Pages.Count;
            _beads = new Image[n];
            var w = n * 38 + 40;
            var left = (Stage.Width - w) / 2;
            Ui.Box(Root, Palette.Fade(Palette.Ink, 0.4f), left, 24, w, 50, 25);
            for (var i = 0; i < n; i++) _beads[i] = Ui.Picture(Root, "star", left + 25 + i * 38, 35, 28, 28);
        }

        void PaintBeads()
        {
            for (var i = 0; i < _beads.Length; i++)
            {
                _beads[i].color = _session.Found(i) ? Color.white : new Color(1, 1, 1, 0.28f);
                var k = i == _session.Index ? 1.5f : 1;
                _beads[i].rectTransform.localScale = new Vector3(k, k, 1);
            }
        }

        // ---------- pages

        void ShowPage()
        {
            _lockedUntil = Time.unscaledTime + PageTurnLock;
            HideTag();
            _wordJob?.Stop();
            Clear(_page);
            Clear(_panel);
            _starBadge = null;
            _marks.Clear();
            _acts.Clear();
            _lit = -1;

            var page = _session.Page;
            _land.ChangeSky(page.Sky, 0.6f);
            if (page.Thinks != null) AddThought(page); // behind the pictures, so it never hides the face of a bird that flies up
            for (var i = 0; i < page.Objects.Count; i++) AddObject(page.Objects[i], i);
            BuildPanel(page);
            _prev.SetActive(!_session.IsFirst);
            StopPulse();
            PaintBeads();
            Read();
        }

        static void Clear(RectTransform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false); // Destroy waits until the end of the frame
                Destroy(child);
            }
        }

        void AddObject(PageObject o, int order)
        {
            var b = Ui.Button(_page, o.Word.Id, o.X, o.Y, o.Width, o.Height, null, "pop");
            var rt = (RectTransform)b.transform;
            // reactions move this inner node, so they never fight with the squash or the entrance
            var actor = Ui.Node(b.Body, "Actor", 0, 0, o.Width, o.Height);
            var art = Ui.Drawing(actor, o.Art, 0, 0, o.Width, o.Height);
            if (o.Flip) art.rectTransform.localScale = new Vector3(-1, 1, 1);
            if (_session.StarWaiting && _session.Page.Star == o.Word.Id && _starBadge == null)
            {
                var star = Ui.Picture(b.Body, "star", o.Width * _session.Page.StarX - 29, o.Height * _session.Page.StarY - 29, 58, 58);
                Idle.Add(star, Idle.Kind.Pulse, 1.1f);
                _starBadge = star.gameObject;
            }
            Motion.Job reaction = null;
            Action act = () =>
            {
                reaction?.Stop();
                Rest(actor);
                reaction = React(actor, o.Word.React, o.Height);
            };
            _acts.Add(act);
            b.Tapped = () => { act(); TapObject(o); };
            if (App.LessMovement) return;
            var home = rt.anchoredPosition;
            rt.localScale = new Vector3(0.7f, 0.7f, 1);
            Motion.Play(0.45f, t =>
            {
                if (rt == null) return; // the page was turned while this was still moving
                var k = 0.7f + 0.3f * t;
                rt.localScale = new Vector3(k, k, 1);
                rt.anchoredPosition = home + new Vector2(0, -36 * (1 - t));
            }, Ease.Back, order * 0.07f);
        }

        /// <summary>A bubble with pictures of what someone on the page wants or wonders.</summary>
        void AddThought(StoryPage page)
        {
            var who = page.Objects.Find(o => o.Word.Id == page.Thinks);
            var n = page.Thoughts.Count;
            var size = n > 2 ? 84f : 112f;
            float w = n * size + 44, h = size + 32;
            var bubble = Ui.Node(_page, "Thought", 0, 0, Stage.Width, Stage.Height);
            var head = new Vector2(who.X + who.Width * 0.62f, who.Y + who.Height * 0.12f);
            var edge = new Vector2(Mathf.Clamp(head.x, page.BubbleX + 40, page.BubbleX + w - 40), page.BubbleY + h);
            for (var i = 0; i < 2; i++)
            {
                var r = 9f + i * 6;
                var at = head + (edge - head) * (0.25f + i * 0.4f);
                Ui.Picture(bubble, "circle", at.x - r, at.y - r, r * 2, r * 2, Palette.Cream);
            }
            var cloud = Ui.Node(bubble, "Cloud", page.BubbleX, page.BubbleY, w, h);
            Ui.Raised(cloud, Palette.Cream, Palette.Shade, 0, 0, w, h, h / 2, 6);
            for (var i = 0; i < n; i++) Ui.Drawing(cloud, page.Thoughts[i].Art, 22 + i * size + 4, 20, size - 8, size - 8);
            Ui.PopIn(Motion, cloud, 0.5f);
            Idle.Add(bubble, Idle.Kind.Bob, 3.6f);
        }

        /// <summary>The pictures move by themselves, one after another, until someone taps.</summary>
        void ActFrom(int index)
        {
            if (index >= _acts.Count) return;
            _acts[index]();
            _actJob = Motion.After(1.2f, () => ActFrom(index + 1));
        }

        void BuildPanel(StoryPage page)
        {
            const float left = 158, width = 964;
            Ui.Raised(_panel, Palette.Cream, Palette.Shade, left, PanelTop, width, PanelHeight, 38, 10);
            Ui.Cloth(_panel, left + 34, PanelTop, width - 68, 14);
            var recorded = App.Sound.Has(page.Audio);
            var inset = recorded ? 118 : 34;
            if (recorded) Ui.RoundButton(_panel, "icon_again", left + 20, PanelTop + 40, 84, 80, Palette.Teal, Color.white, Read);

            // lay the words out, and make them smaller until they fit on two lines
            var help = App.Save.Settings.EnglishHelp;
            var room = width - inset - 20;
            var words = new Text[page.Tokens.Length];
            var spots = new Vector2[words.Length];
            var size = 38;
            float line;
            int rows;
            for (var i = 0; i < words.Length; i++)
            {
                var index = i;
                var b = Ui.Button(_panel, page.Tokens[i], 0, 0, 10, 10, () => LightOne(index), "tick");
                var mark = Ui.Box(b.Body, Palette.Gold, 0, 0, 10, 10, 14);
                mark.enabled = false;
                _marks.Add(mark);
                words[i] = Ui.Label(b.Body, "", App.Assets.boldFont, size, Palette.Ink, 0, 0, 10, 10);
                words[i].text = page.Tokens[i];
            }
            while (true)
            {
                line = size * 1.24f;
                rows = 1;
                float x = 0;
                for (var i = 0; i < words.Length; i++)
                {
                    words[i].fontSize = size;
                    var w = words[i].preferredWidth + 18;
                    if (x > 0 && x + w > room) { x = 0; rows++; }
                    spots[i] = new Vector2(x, rows - 1);
                    x += w;
                }
                if (rows <= 2 || size <= 22) break;
                size -= 2;
            }
            var englishHeight = help ? 30 : 0;
            var top = PanelTop + 16 + (PanelHeight - 16 - rows * line - englishHeight) / 2;
            for (var i = 0; i < words.Length; i++)
            {
                var w = words[i].preferredWidth + 18;
                var button = (RectTransform)words[i].transform.parent.parent;
                Resize(button, left + inset + spots[i].x, top + spots[i].y * line, w, line);
                Resize((RectTransform)words[i].transform.parent, 0, 0, w, line);
                Resize(_marks[i].rectTransform, 0, 0, w, line);
                Resize(words[i].rectTransform, 0, 0, w, line);
                button.GetComponent<HitArea>().raycastPadding = new Vector4(0, -4, 0, -4);
            }
            if (help) Ui.Label(_panel, page.English, App.Assets.textFont, 23, Palette.Ink, left + inset + 9, top + rows * line, room, englishHeight, TextAnchor.MiddleLeft);
        }

        static void Resize(RectTransform rt, float x, float y, float w, float h)
        {
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = Ui.Centre(x, y, w, h);
        }

        // ---------- reading

        void Read()
        {
            HideTag();
            _wordJob?.Stop();
            // without a recording nothing sets the pace: the reader taps the words, and the arrow waits for them
            var clip = App.Sound.Say(_session.Page.Audio);
            _spoken = clip > 0;
            _times = ReadingTimes.For(_session.Page, clip);
            _clock = 0;
            _reading = true;
            _actJob?.Stop();
            if (!_spoken && !App.LessMovement) _actJob = Motion.After(1, () => ActFrom(0));
            Light(-1);
        }

        void Update()
        {
            if (!_reading) return;
            // follow the recording itself, so the words stay in step even if a frame is late
            _clock = _spoken && App.Sound.Talking ? App.Sound.VoiceTime : _clock + Mathf.Min(Time.deltaTime, 0.05f);
            var i = _times.WordAt(_clock);
            if (!_spoken) { if (_clock > _times.Total * SlowReader) FinishReading(); return; }
            if (i < _marks.Count) { Light(i); return; }
            FinishReading();
        }

        void FinishReading()
        {
            _reading = false;
            if (_spoken) Light(-1);
            if (_nextPulse == null && !App.LessMovement)
            {
                Idle.Add(_next, Idle.Kind.Pulse, 1.4f);
                _nextPulse = _next.GetComponent<Idle>();
            }
        }

        void StopPulse()
        {
            if (_nextPulse == null) return;
            _nextPulse.enabled = false; // Destroy waits, and one more beat would leave the button too large
            Destroy(_nextPulse);
            _nextPulse = null;
            _next.transform.localScale = Vector3.one;
        }

        void Light(int index)
        {
            if (index == _lit) return;
            if (_lit >= 0) _marks[_lit].enabled = false;
            if (index >= 0) _marks[index].enabled = true;
            _lit = index;
        }

        void LightOne(int index)
        {
            StopReading();
            Light(index);
            // without a recording the mark stays on the word, like a finger under the line
            if (_spoken) _wordJob = Motion.After(0.7f, () => Light(-1));
        }

        void StopReading()
        {
            _wordJob?.Stop();
            _actJob?.Stop();
            App.Sound.Hush();
            if (_reading) FinishReading();
        }

        // ---------- pictures

        void TapObject(PageObject o)
        {
            StopReading();
            var length = App.Sound.Say(o.Word.Audio);
            ShowTag(o, Mathf.Max(2.6f, length + 1));
            if (_session.Tap(o))
            {
                if (_starBadge != null) { _starBadge.SetActive(false); _starBadge = null; }
                App.Sound.Play("star");
                _sparkles.Burst(o.X + o.Width / 2, o.Y + o.Height / 2);
                var bead = _beads[_session.Index].rectTransform;
                PaintBeads();
                Motion.Play(0.5f, t => { var k = 1.5f + 1.1f * Ease.Arc(t); bead.localScale = new Vector3(k, k, 1); }, Ease.Linear, 0, PaintBeads);
            }
            App.SaveSoon();
        }

        void ShowTag(PageObject o, float seconds)
        {
            HideTag();
            var help = App.Save.Settings.EnglishHelp;
            const float w = 270;
            var h = help ? 104f : 80f;
            var x = Mathf.Clamp(o.X + o.Width / 2, 150, 1130);
            // above the picture, or on its lower edge when it is near the top, so the name never hides what was tapped
            var y = o.Y - h - 6;
            if (y < 84) y = o.Y + o.Height * 0.86f;
            y = Mathf.Clamp(y, 84, PanelTop - h - 8);
            var node = Ui.Node(Root, "Tag", x - w / 2, y, w, h);
            Ui.Raised(node, Palette.Gold, Palette.GoldEdge, 0, 0, w, h, 28, 6);
            Ui.TwoLines(node, App.Assets.boldFont, 50, 24, Palette.Ink, 14, 6, w - 28, h - 12).Set(o.Word.Somali, o.Word.English);
            _tag = node.gameObject;
            var shown = _tag;
            Motion.Play(0.25f, t => { if (node != null) node.localScale = new Vector3(0.6f + 0.4f * t, 0.6f + 0.4f * t, 1); }, Ease.Back);
            _tagJob = Motion.After(seconds, () => { if (_tag == shown) HideTag(); });
        }

        void HideTag()
        {
            _tagJob?.Stop();
            if (_tag != null) Destroy(_tag);
            _tag = null;
        }

        static void Rest(RectTransform rt)
        {
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
            rt.anchoredPosition = new Vector2(rt.sizeDelta.x / 2, -rt.sizeDelta.y / 2);
        }

        /// <summary>What a picture does when it is tapped. The name comes from words.json.</summary>
        Motion.Job React(RectTransform rt, string kind, float height)
        {
            var home = rt.anchoredPosition;
            Action<float> step;
            var seconds = 0.8f;
            switch (kind)
            {
                case "stretch": // grows tall with its feet on the ground
                    seconds = 1;
                    step = t =>
                    {
                        var k = Mathf.Sin(t * Mathf.PI) * 0.3f;
                        rt.localScale = new Vector3(1 - k * 0.2f, 1 + k, 1);
                        rt.anchoredPosition = home + new Vector2(0, height * k / 2);
                    };
                    break;
                case "spin":
                    step = t =>
                    {
                        rt.localRotation = Quaternion.Euler(0, 0, -360 * Ease.InOut(t));
                        rt.anchoredPosition = home + new Vector2(0, 70 * Ease.Arc(t));
                    };
                    break;
                case "loop":
                    seconds = 1.5f;
                    step = t =>
                    {
                        var a = t * 2 * Mathf.PI;
                        rt.anchoredPosition = home + new Vector2(Mathf.Sin(a) * 110, (1 - Mathf.Cos(a)) * 55);
                        rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(a) * 16);
                    };
                    break;
                case "glow":
                    seconds = 1.1f;
                    step = t =>
                    {
                        var k = 1 + 0.28f * Mathf.Sin(t * Mathf.PI);
                        rt.localScale = new Vector3(k, k, 1);
                        rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 2 * Mathf.PI) * 9);
                    };
                    break;
                case "wave":
                    step = t =>
                    {
                        var k = Mathf.Sin(t * 4 * Mathf.PI) * 0.12f * (1 - t);
                        rt.localScale = new Vector3(1 + k * 0.6f, 1 - k, 1);
                    };
                    break;
                default: // two hops
                    step = t => rt.anchoredPosition = home + new Vector2(0, 28 * Mathf.Abs(Mathf.Sin(t * 2 * Mathf.PI)));
                    break;
            }
            return Motion.Play(seconds, t => { if (rt != null) step(t); }, Ease.Linear, 0, () => { if (rt != null) Rest(rt); });
        }

        // ---------- moving on

        bool Locked => Time.unscaledTime < _lockedUntil;

        void NextPage()
        {
            if (Locked || _session.Finished) return;
            if (_session.Next()) { ShowPage(); return; }
            App.SaveSoon();
            if (OrderGame.Fits(Story)) App.Open<OrderScreen>(s => s.Story = Story);
            else Reward(Story.Sticker, () => App.Open<StoryCallScreen>(s => s.Story = Story));
        }

        void PreviousPage()
        {
            if (!Locked && _session.Back()) ShowPage();
        }

        public override void Back() { App.Open<StoriesScreen>(s => s.From = Story); }
    }
}
