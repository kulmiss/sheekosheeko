using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sheeko.App
{
    /// <summary>Answers on touch-down with sound and a squash, in the same frame. Acts when the finger lifts.</summary>
    public sealed class TapTarget : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public RectTransform Body;
        public Image Icon;
        public Action Tapped;
        public string Sound;

        int _finger = int.MinValue;
        float _squash;

        public void OnPointerDown(PointerEventData e)
        {
            _finger = e.pointerId;
            _squash = 1;
            Apply();
            App.Current.Sound.Play(Sound);
            App.Current.Stage.Ring(e.position);
        }

        public void OnPointerUp(PointerEventData e) { if (e.pointerId == _finger) _finger = int.MinValue; }

        public void OnPointerClick(PointerEventData e)
        {
            if (App.Current.ChangingScreen) return; // a second finger must not act on a screen that is closing
            Tapped?.Invoke();
        }

        void OnDisable()
        {
            _finger = int.MinValue;
            if (_squash <= 0) return;
            _squash = 0;
            if (Body != null) Apply(); // or it would come back a little too small
        }

        void Update()
        {
            if (_squash <= 0 || _finger != int.MinValue) return;
            _squash = Mathf.Max(0, _squash - Time.deltaTime * 9);
            Apply();
        }

        void Apply()
        {
            var k = 1 - 0.06f * _squash;
            Body.localScale = new Vector3(k, k, 1);
        }
    }
}
