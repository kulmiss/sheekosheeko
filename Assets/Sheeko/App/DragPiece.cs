using System;
using UnityEngine;
using UnityEngine.UI;

namespace Sheeko.App
{
    /// <summary>
    /// A piece to drag to its place. When it is let go anywhere else, it glides back. A tap makes it hop.
    /// It can also show the move by itself, for children who cannot read what to do.
    /// </summary>
    public sealed class DragPiece
    {
        const float TapDistance = 10, Lifted = 1.08f;

        public readonly RectTransform Rect, Body;
        /// <summary>Asked when the finger lifts, with the middle of the piece on the stage. True means the piece stays; the caller moves it.</summary>
        public Func<Vector2, bool> Dropped;
        /// <summary>Any touch, so the screen knows the child is busy.</summary>
        public Action Touched;

        readonly Motion _motion;
        readonly HitArea _hit;
        readonly Vector2 _home;
        Motion.Job _job, _show;
        bool _fixed;

        public bool Held { get; private set; }

        public DragPiece(Transform parent, Motion motion, string name, float x, float y, float w, float h)
        {
            _motion = motion;
            _home = new Vector2(x + w / 2, y + h / 2);
            Rect = Ui.Node(parent, name, x, y, w, h);
            _hit = Rect.gameObject.AddComponent<HitArea>();
            _hit.raycastPadding = new Vector4(-8, -8, -8, -8);
            Body = Ui.Node(Rect, "Body", 0, 0, w, h);

            var drag = Rect.gameObject.AddComponent<DragArea>();
            var grip = Vector2.zero;
            var start = Vector2.zero;
            var moved = false;
            drag.Down = at =>
            {
                if (_fixed) return;
                _job?.Stop();
                StopShowing();
                Held = true;
                moved = false;
                start = at;
                grip = at - Middle;
                Rect.SetAsLastSibling();
                Scale(Lifted);
                App.Current.Sound.Play("pop");
                Touched?.Invoke();
            };
            drag.Moved = at =>
            {
                if (!Held || (!moved && (at - start).magnitude < TapDistance)) return;
                moved = true;
                Middle = new Vector2(Mathf.Clamp(at.x - grip.x, 0, Stage.Width), Mathf.Clamp(at.y - grip.y, 0, Stage.Height));
            };
            drag.Up = () =>
            {
                if (!Held) return;
                Held = false;
                Scale(1);
                Touched?.Invoke();
                if (moved && Dropped(Middle)) return;
                if (!moved) Hop();
                GoTo(_home, 1, 0.3f);
            };
        }

        /// <summary>The middle of the piece on the stage, from the top left.</summary>
        Vector2 Middle
        {
            get => new Vector2(Rect.anchoredPosition.x, -Rect.anchoredPosition.y);
            set => Rect.anchoredPosition = new Vector2(value.x, -value.y);
        }

        void Scale(float k) { Rect.localScale = new Vector3(k, k, 1); }

        void GoTo(Vector2 to, float size, float seconds)
        {
            _job?.Stop();
            var from = Middle;
            var was = Rect.localScale.x;
            _job = _motion.Play(seconds, t =>
            {
                if (Rect == null) return;
                Middle = from + (to - from) * t;
                Scale(was + (size - was) * t);
            }, Ease.Out);
        }

        /// <summary>The piece found its place. It cannot be moved any more.</summary>
        public void Settle(Vector2 middle, float size = 1)
        {
            _fixed = true;
            _hit.raycastTarget = false;
            StopShowing();
            GoTo(middle, size, 0.2f);
        }

        void Hop() { _show = _motion.Play(0.4f, t => { if (Body != null) At(new Vector2(0, -24 * Ease.Arc(t))); }, Ease.Linear); }

        /// <summary>Glides to its place and back, to show what to do.</summary>
        public void ShowMove(Vector2 middle)
        {
            if (Held || _fixed) return;
            StopShowing();
            Rect.SetAsLastSibling();
            var way = middle - _home;
            if (_motion.Less)
            {
                At(way);
                _show = _motion.After(1.2f, () => { if (Body != null) At(Vector2.zero); });
                return;
            }
            // there, a short rest, and back
            _show = _motion.Play(2.2f, t => { if (Body != null) At(way * Ease.InOut(Mathf.Clamp(Mathf.Min(t, 1 - t) / 0.42f, 0, 1))); }, Ease.Linear);
        }

        void StopShowing()
        {
            _show?.Stop();
            At(Vector2.zero);
        }

        void At(Vector2 offset) { Body.anchoredPosition = new Vector2(Rect.sizeDelta.x / 2 + offset.x, -(Rect.sizeDelta.y / 2 + offset.y)); }
    }

    /// <summary>A game where pieces are dragged to places. After a quiet moment one piece shows the move by itself.</summary>
    public abstract class DragScreen : GameScreen
    {
        const float FirstHint = 2.5f, LaterHint = 8;
        float _quiet = LaterHint - FirstHint;

        protected bool Waiting;

        protected void Busy() { _quiet = 0; }

        /// <summary>Lets a waiting piece show its move.</summary>
        protected abstract void Hint();

        /// <summary>The nearest of these places, or -1 when the piece is not close to any.</summary>
        protected static int Nearest(Vector2 at, Vector2[] places, float reach)
        {
            var best = -1;
            for (var i = 0; i < places.Length; i++)
            {
                var far = (places[i] - at).magnitude;
                if (far >= reach) continue;
                reach = far;
                best = i;
            }
            return best;
        }

        protected static void Clear(RectTransform parent) { foreach (Transform t in parent) { t.gameObject.SetActive(false); Destroy(t.gameObject); } }

        protected virtual void Update()
        {
            if (!Waiting) return;
            _quiet += Mathf.Min(Time.deltaTime, 0.05f);
            if (_quiet < LaterHint) return;
            _quiet = 0;
            Hint();
        }
    }
}
