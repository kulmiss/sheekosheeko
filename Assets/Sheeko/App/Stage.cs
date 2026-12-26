using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sheeko.App
{
    /// <summary>
    /// The 1280 x 720 area everything is laid out on. It is centred in the safe area and shrinks if a notch or a
    /// system bar would cover it. Backgrounds reach past its edges, so any screen shape is filled.
    /// </summary>
    public sealed class Stage : MonoBehaviour, IPointerDownHandler
    {
        public const float Width = 1280, Height = 720;
        const int Rings = 5;

        RectTransform _rect;
        Rect _safe;
        Vector2Int _screen;
        readonly Image[] _rings = new Image[Rings];
        readonly float[] _ages = new float[Rings];
        int _next;

        public RectTransform Content { get; private set; }
        public Image Curtain { get; private set; }

        public void Prepare()
        {
            _rect = (RectTransform)transform;
            _rect.anchorMin = _rect.anchorMax = _rect.pivot = new Vector2(0.5f, 0.5f);
            _rect.sizeDelta = new Vector2(Width, Height);

            // behind everything: answers taps on empty places
            var floor = Ui.Node(_rect, "Floor", -1280, -720, Width * 3, Height * 3);
            floor.gameObject.AddComponent<HitArea>();
            Content = Ui.Node(_rect, "Content", 0, 0, Width, Height);
            Curtain = Ui.Picture(_rect, "circle", -1280, -720, Width * 3, Height * 3, Palette.Fade(Palette.Ink, 0));
            Curtain.sprite = null;
            Curtain.enabled = false;
            var top = Ui.Node(_rect, "Rings", 0, 0, Width, Height);
            for (var i = 0; i < Rings; i++)
            {
                _rings[i] = Ui.Picture(top, "orbit", 0, 0, 120, 120, Palette.Gold);
                _rings[i].enabled = false;
                _ages[i] = 1;
            }
            Fit();
        }

        public void OnPointerDown(PointerEventData e)
        {
            App.Current.Sound.Play("tick");
            Ring(e.position);
        }

        /// <summary>A screen position measured on the stage, from the top left with y going down. False when it cannot be worked out.</summary>
        public bool ToStage(Vector2 screenPoint, out Vector2 p)
        {
            var ok = RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, screenPoint, null, out p);
            p = new Vector2(p.x + Width / 2, Height / 2 - p.y);
            return ok;
        }

        public void Ring(Vector2 screenPoint)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, screenPoint, null, out var p)) return;
            var r = _rings[_next];
            // the parent's top left corner is the origin of anchored positions
            r.rectTransform.anchoredPosition = new Vector2(p.x + Width / 2, p.y - Height / 2);
            r.enabled = true;
            _ages[_next] = 0;
            Paint(_next);
            _next = (_next + 1) % Rings;
        }

        void Update()
        {
            if (Screen.safeArea != _safe || Screen.width != _screen.x || Screen.height != _screen.y) Fit();
            for (var i = 0; i < Rings; i++)
            {
                if (_ages[i] >= 1) continue;
                _ages[i] += Time.deltaTime / 0.43f;
                if (_ages[i] >= 1) _rings[i].enabled = false; else Paint(i);
            }
        }

        void Paint(int i)
        {
            var t = _ages[i];
            var k = App.Current.LessMovement ? 0.9f : 0.3f + 0.95f * t;
            _rings[i].rectTransform.localScale = new Vector3(k, k, 1);
            _rings[i].color = Palette.Fade(Palette.Gold, 1 - t);
        }

        void Fit()
        {
            _safe = Screen.safeArea;
            _screen = new Vector2Int(Screen.width, Screen.height);
            if (_safe.width < 1 || _safe.height < 1) return;
            // canvas units per pixel. The canvas scaler may not have run yet on the first frame, so work it out here
            var perPixel = Mathf.Max(Width / _screen.x, Height / _screen.y);
            var w = _safe.width * perPixel;
            var h = _safe.height * perPixel;
            var k = Mathf.Min(1, Mathf.Min(w / Width, h / Height));
            _rect.localScale = new Vector3(k, k, 1);
            _rect.anchoredPosition = (_safe.center - new Vector2(_screen.x, _screen.y) / 2) * perPixel;
        }
    }
}
