using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Sheeko.App
{
    /// <summary>Follows one finger from touch to lift. Positions are on the stage, from the top left. A second finger is ignored.</summary>
    public sealed class DragArea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler
    {
        public Action<Vector2> Down, Moved;
        public Action Up;

        const int NoFinger = int.MinValue;
        int _finger = NoFinger;

        public void OnPointerDown(PointerEventData e)
        {
            if (_finger != NoFinger || App.Current.ChangingScreen || !App.Current.Stage.ToStage(e.position, out var p)) return;
            _finger = e.pointerId;
            App.Current.Stage.Ring(e.position);
            Down?.Invoke(p);
        }

        // without this the first few pixels of a movement are swallowed
        public void OnInitializePotentialDrag(PointerEventData e) { e.useDragThreshold = false; }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId == _finger && App.Current.Stage.ToStage(e.position, out var p)) Moved?.Invoke(p);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != _finger) return;
            _finger = NoFinger;
            Up?.Invoke();
        }

        // the app was paused, or the thing was hidden while a finger was on it
        void OnDisable() { _finger = NoFinger; }
        void OnApplicationFocus(bool focused)
        {
            if (focused || _finger == NoFinger) return;
            _finger = NoFinger;
            Up?.Invoke();
        }
    }
}
