using UnityEngine;
using UnityEngine.UI;

namespace Sheeko.App
{
    /// <summary>A small pool of stars that burst out from a point. Nothing is created after the screen opens.</summary>
    public sealed class Sparkles : MonoBehaviour
    {
        const int Size = 24;
        readonly Image[] _stars = new Image[Size];
        readonly Vector2[] _speed = new Vector2[Size];
        readonly float[] _age = new float[Size];
        int _next;

        public static Sparkles Create(Transform parent)
        {
            var s = Ui.Node(parent, "Sparkles", 0, 0, Stage.Width, Stage.Height).gameObject.AddComponent<Sparkles>();
            for (var i = 0; i < Size; i++)
            {
                s._stars[i] = Ui.Picture(s.transform, "star", 0, 0, 34, 34);
                s._stars[i].enabled = false;
                s._age[i] = 1;
            }
            return s;
        }

        /// <summary>x and y are stage positions from the top left.</summary>
        public void Burst(float x, float y, int count = 12)
        {
            if (App.Current.LessMovement) return;
            for (var i = 0; i < count; i++)
            {
                var a = (i + Random.value * 0.6f) / count * 2 * Mathf.PI;
                var v = 260 + Random.value * 220;
                _speed[_next] = new Vector2(Mathf.Cos(a) * v, Mathf.Sin(a) * v + 120);
                _age[_next] = 0;
                _stars[_next].rectTransform.anchoredPosition = new Vector2(x, -y);
                _stars[_next].enabled = true;
                _next = (_next + 1) % Size;
            }
        }

        void Update()
        {
            var dt = Mathf.Min(Time.deltaTime, 0.05f);
            for (var i = 0; i < Size; i++)
            {
                if (_age[i] >= 1) continue;
                _age[i] += dt / 0.75f;
                if (_age[i] >= 1) { _stars[i].enabled = false; continue; }
                _speed[i].y -= 900 * dt;
                var rt = _stars[i].rectTransform;
                rt.anchoredPosition += _speed[i] * dt;
                var k = 1.1f - _age[i];
                rt.localScale = new Vector3(k, k, 1);
                rt.localRotation = Quaternion.Euler(0, 0, _age[i] * 260);
            }
        }
    }
}
