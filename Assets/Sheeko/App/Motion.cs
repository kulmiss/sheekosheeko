using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sheeko.App
{
    public static class Ease
    {
        public static float Linear(float t) => t;
        public static float InOut(float t) => t * t * (3 - 2 * t);
        public static float Out(float t) => 1 - (1 - t) * (1 - t);
        public static float In(float t) => t * t;
        /// <summary>Goes a little past the end and settles.</summary>
        public static float Back(float t) { t -= 1; return 1 + t * t * (2.7f * t + 1.7f); }
        /// <summary>0 up to 1 and back to 0.</summary>
        public static float Arc(float t) => 4 * t * (1 - t);
    }

    /// <summary>
    /// Runs the timers and animations of one screen. It lives on the screen, so everything stops when the screen closes.
    /// It allocates only when an animation starts, never while one runs.
    /// </summary>
    public sealed class Motion : MonoBehaviour
    {
        public sealed class Job
        {
            internal float Wait, Length, Time;
            internal Action<float> Step;
            internal Action Done;
            internal Func<float, float> Curve;
            public bool Stopped { get; internal set; }
            public void Stop() { Stopped = true; }
        }

        readonly List<Job> _jobs = new List<Job>(32);

        /// <summary>With less movement, animations jump straight to their end. Delays stay the same.</summary>
        public bool Less;

        public Job After(float seconds, Action action) => Add(new Job { Wait = seconds, Done = action });

        /// <summary>Calls step with 0 to 1 (after easing) over the given time. The last call always has curve(1).</summary>
        public Job Play(float seconds, Action<float> step, Func<float, float> curve = null, float delay = 0, Action done = null)
            => Add(new Job { Wait = delay, Length = Less ? 0 : seconds, Step = step, Done = done, Curve = curve ?? Ease.InOut });

        Job Add(Job job) { _jobs.Add(job); return job; }

        void Update()
        {
            var dt = Mathf.Min(Time.deltaTime, 0.05f);
            var count = _jobs.Count; // jobs added by a callback start next frame
            for (var i = 0; i < count; i++)
            {
                var j = _jobs[i];
                if (j.Stopped) continue;
                if (j.Wait > 0) { j.Wait -= dt; if (j.Wait > 0) continue; }
                else j.Time += dt;
                if (j.Time < j.Length) { j.Step(j.Curve(j.Time / j.Length)); continue; }
                j.Stopped = true;
                j.Step?.Invoke(j.Curve(1));
                j.Done?.Invoke();
            }
            for (var i = _jobs.Count - 1; i >= 0; i--) if (_jobs[i].Stopped) _jobs.RemoveAt(i);
        }
    }

    /// <summary>A small endless movement, such as bobbing. Not added at all when the player wants less movement.</summary>
    public sealed class Idle : MonoBehaviour
    {
        public enum Kind { Bob, Pulse, Breathe, Flicker, Twinkle, Wander, Swing }

        Kind _kind;
        float _speed, _phase;
        RectTransform _rt;
        Vector2 _home;
        CanvasRenderer _paint;

        public static void Add(Component target, Kind kind, float period, float phase = 0)
        {
            if (App.Current.LessMovement) return;
            var idle = target.gameObject.AddComponent<Idle>();
            idle._kind = kind;
            idle._speed = 2 * Mathf.PI / period;
            idle._phase = phase;
            idle._rt = (RectTransform)target.transform;
            idle._home = idle._rt.anchoredPosition;
            idle._paint = target.GetComponent<CanvasRenderer>();
        }

        void Update()
        {
            var a = Time.time * _speed + _phase;
            var s = Mathf.Sin(a);
            switch (_kind)
            {
                case Kind.Bob: _rt.anchoredPosition = new Vector2(_home.x, _home.y + s * 7); break;
                case Kind.Pulse: { var k = 1.035f + s * 0.035f; _rt.localScale = new Vector3(k, k, 1); break; }
                case Kind.Breathe: _rt.localScale = new Vector3(1 + s * 0.008f, 1 - s * 0.008f, 1); break;
                case Kind.Flicker: { var f = s * 0.6f + Mathf.Sin(a * 2.7f) * 0.4f; _rt.localScale = new Vector3(1 + f * 0.03f, 1 - f * 0.05f, 1); break; }
                case Kind.Twinkle: if (_paint != null) _paint.SetAlpha(0.7f + s * 0.3f); break;
                case Kind.Wander: _rt.anchoredPosition = _home + new Vector2(Mathf.Sin(a) * 42, Mathf.Sin(a * 2.3f) * 26); break;
                case Kind.Swing: _rt.localRotation = Quaternion.Euler(0, 0, s * 9); break;
            }
        }
    }
}
