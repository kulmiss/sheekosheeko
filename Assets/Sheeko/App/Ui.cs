using System;
using UnityEngine;
using UnityEngine.UI;

namespace Sheeko.App
{
    /// <summary>Builds interface pieces. Positions are measured on the 1280 x 720 stage from the top left, like the design.</summary>
    public static class Ui
    {
        static AssetLibrary Assets => App.Current.Assets;

        public static RectTransform Node(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = Centre(x, y, w, h);
            return rt;
        }

        /// <summary>The anchored position of a box whose top left corner is at x, y.</summary>
        public static Vector2 Centre(float x, float y, float w, float h) => new Vector2(x + w / 2, -(y + h / 2));

        public static Image Picture(Transform parent, string sprite, float x, float y, float w, float h, Color? tint = null)
        {
            var img = Node(parent, sprite, x, y, w, h).gameObject.AddComponent<Image>();
            img.sprite = Assets.Sprite(sprite);
            img.enabled = img.sprite != null; // a missing picture shows nothing, not a white box
            img.color = tint ?? Color.white;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>A picture that keeps its shape inside the box.</summary>
        public static Image Drawing(Transform parent, string sprite, float x, float y, float w, float h)
        {
            var img = Picture(parent, sprite, x, y, w, h);
            img.preserveAspect = true;
            return img;
        }

        public static Image Box(Transform parent, Color colour, float x, float y, float w, float h, float radius)
        {
            var img = Picture(parent, "round", x, y, w, h, colour);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 60f / Mathf.Max(1, Mathf.Min(radius, Mathf.Min(w, h) / 2));
            return img;
        }

        /// <summary>A box with a solid edge under it, so it looks like something to press.</summary>
        public static Image Raised(Transform parent, Color colour, Color edge, float x, float y, float w, float h, float radius, float depth)
        {
            Box(parent, edge, x, y + depth, w, h, radius);
            return Box(parent, colour, x, y, w, h, radius);
        }

        public static Text Label(Transform parent, string text, Font font, int size, Color colour, float x, float y, float w, float h, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = Node(parent, "Text", x, y, w, h).gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = colour;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = false;
            t.raycastTarget = false;
            SetText(t, text, size);
            return t;
        }

        /// <summary>Text that wraps inside its box, from the top left. It gets smaller until it fits.</summary>
        public static Text Paragraph(Transform parent, string text, Font font, int size, Color colour, float x, float y, float w, float h, TextAnchor align = TextAnchor.UpperLeft)
        {
            var t = Label(parent, "", font, size, colour, x, y, w, h, align);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.text = text;
            while (t.preferredHeight > h && t.fontSize > 12) t.fontSize--;
            return t;
        }

        /// <summary>One flat colour.</summary>
        public static Image Fill(Transform parent, Color colour, float x, float y, float w, float h)
        {
            var img = Picture(parent, "circle", x, y, w, h, colour);
            img.sprite = null;
            return img;
        }

        /// <summary>A plain background that covers any screen shape, with a woven edge along the top.</summary>
        public static void Backdrop(Transform parent, Color colour)
        {
            Fill(parent, colour, -Stage.Width, -Stage.Height, Stage.Width * 3, Stage.Height * 3);
            Cloth(parent, -Stage.Width, 0, Stage.Width * 3, 14);
        }

        public static void Cloth(Transform parent, float x, float y, float w, float h)
        {
            var cloth = Picture(parent, "cloth", x, y, w, h);
            cloth.type = Image.Type.Tiled;
            cloth.pixelsPerUnitMultiplier = 36f / h;
        }

        /// <summary>Lines to draw on. The box uses the same coordinates as everything else, from its top left.</summary>
        public static LineDrawing Lines(Transform parent, float x, float y, float w, float h, Color colour)
        {
            var d = Node(parent, "Lines", x, y, w, h).gameObject.AddComponent<LineDrawing>();
            d.color = colour;
            d.raycastTarget = false;
            return d;
        }

        /// <summary>Grows a new piece from small to its full size.</summary>
        public static void PopIn(Motion motion, RectTransform rt, float delay = 0)
        {
            if (motion.Less) return;
            rt.localScale = new Vector3(0.6f, 0.6f, 1);
            motion.Play(0.4f, t => { if (rt != null) { var k = 0.6f + 0.4f * t; rt.localScale = new Vector3(k, k, 1); } }, Ease.Back, delay);
        }

        /// <summary>A small shake that says "not this one", without anything harsh.</summary>
        public static void Shake(Motion motion, RectTransform rt)
        {
            motion.Play(0.45f, t => { if (rt != null) rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 5 * Mathf.PI) * 8 * (1 - t)); }, Ease.Linear);
        }

        /// <summary>Sets the text and makes it smaller if it is wider than its box.</summary>
        public static void SetText(Text t, string text, int size)
        {
            t.text = text;
            t.fontSize = size;
            var room = t.rectTransform.sizeDelta.x;
            var wide = t.preferredWidth;
            if (wide > room && wide > 0) t.fontSize = Mathf.Max(10, Mathf.FloorToInt(size * room / wide));
            // letters do not shrink evenly
            while (t.fontSize > 10 && t.preferredWidth > room) t.fontSize--;
        }

        /// <summary>A Somali line with its English meaning under it. The English is left out when a parent turns it off.</summary>
        public static Pair TwoLines(Transform parent, Font font, int size, int smallSize, Color colour, float x, float y, float w, float h, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var help = App.Current.Save.Settings.EnglishHelp;
            var gap = help ? smallSize * 1.3f : 0;
            return new Pair
            {
                Size = size, SmallSize = smallSize,
                Somali = Label(parent, "", font, size, colour, x, y, w, h - gap, align),
                English = help ? Label(parent, "", Assets.textFont, smallSize, colour, x, y + h - gap - size * 0.12f, w, gap, align) : null
            };
        }

        public sealed class Pair
        {
            public Text Somali, English;
            internal int Size, SmallSize;

            public Pair Set(string somali, string english)
            {
                SetText(Somali, somali, Size);
                if (English != null) SetText(English, english, SmallSize);
                return this;
            }

            public Pair Set(Core.Phrase p) => Set(p.Somali, p.English);
        }

        /// <summary>Something to tap. Put the visible parts in Body. The touch area is a little larger than the box.</summary>
        public static TapTarget Button(Transform parent, string name, float x, float y, float w, float h, Action onTap, string sound = "pop")
        {
            var root = Node(parent, name, x, y, w, h);
            var hit = root.gameObject.AddComponent<HitArea>();
            hit.raycastPadding = new Vector4(-10, -10, -10, -10);
            var target = root.gameObject.AddComponent<TapTarget>();
            target.Body = Node(root, "Body", 0, 0, w, h);
            target.Tapped = onTap;
            target.Sound = sound;
            return target;
        }

        public static TapTarget RoundButton(Transform parent, string icon, float x, float y, float w, float h, Color back, Color ink, Action onTap, string sound = "pop")
        {
            var b = Button(parent, icon, x, y, w, h, onTap, sound);
            Raised(b.Body, back, Palette.Shade, 0, 0, w, h, h * 0.36f, 7);
            var s = Mathf.Min(w, h) * 0.56f;
            b.Icon = Picture(b.Body, icon, (w - s) / 2, (h - s) / 2, s, s, ink);
            return b;
        }

        /// <summary>A large button with a picture and words.</summary>
        public static TapTarget WideButton(Transform parent, string icon, Color? iconTint, Core.Phrase phrase, int size, float x, float y, float w, float h, Color back, Color edge, Color ink, Action onTap)
        {
            var b = Button(parent, phrase.Id, x, y, w, h, onTap);
            Raised(b.Body, back, edge, 0, 0, w, h, h * 0.37f, 11);
            var s = h * 0.5f;
            var img = Drawing(b.Body, icon, h * 0.24f, (h - s) / 2, s, s);
            if (iconTint.HasValue) img.color = iconTint.Value;
            var left = h * 0.24f + s + h * 0.13f;
            TwoLines(b.Body, Assets.titleFont, size, 22, ink, left, h * 0.14f, w - left - h * 0.2f, h * 0.74f, TextAnchor.MiddleLeft).Set(phrase);
            return b;
        }
    }

    /// <summary>A picture card with a coloured ring that shows whether it is picked.</summary>
    public sealed class Card
    {
        public TapTarget Button;
        public RectTransform Rect;
        public Image Ring, Tick;
        public CanvasGroup Group;

        public static Card Create(Transform parent, string name, float x, float y, float w, float h, Color back, Action onTap, string sound = "pop")
        {
            var c = new Card { Button = Ui.Button(parent, name, x, y, w, h, onTap, sound) };
            c.Rect = (RectTransform)c.Button.transform;
            c.Group = c.Button.gameObject.AddComponent<CanvasGroup>();
            var body = c.Button.Body;
            Ui.Box(body, Palette.Shade, 0, 9, w, h, 36);
            c.Ring = Ui.Box(body, back, 0, 0, w, h, 36);
            Ui.Box(body, back, 8, 8, w - 16, h - 16, 28);
            return c;
        }

        /// <summary>A round tick in the corner.</summary>
        public void AddTick(float w)
        {
            var disc = Ui.Picture(Button.Body, "circle", w - 64, 12, 52, 52, Palette.Teal);
            Tick = Ui.Picture(disc.transform, "icon_check", 8, 8, 36, 36);
        }
    }

    /// <summary>Catches touches without drawing anything.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HitArea : Graphic
    {
        protected override void OnPopulateMesh(VertexHelper vh) { vh.Clear(); }
    }
}
