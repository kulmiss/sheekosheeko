using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Sheeko.App
{
    /// <summary>
    /// Follows every finger on the paper. Small children rest their hand on the screen while they write, and that hand must not
    /// keep the writing finger from drawing. Positions are on the stage, from the top left.
    /// </summary>
    public sealed class PaperArea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler
    {
        /// <summary>A finger went from one place to another. Both are the same when it touches the paper.</summary>
        public Action<Vector2, Vector2> Drawn;

        readonly Dictionary<int, Vector2> _fingers = new Dictionary<int, Vector2>();

        public void OnPointerDown(PointerEventData e)
        {
            if (App.Current.ChangingScreen || !App.Current.Stage.ToStage(e.position, out var p)) return;
            _fingers[e.pointerId] = p;
            App.Current.Stage.Ring(e.position);
            Drawn(p, p);
        }

        // without this the first few pixels of a movement are swallowed
        public void OnInitializePotentialDrag(PointerEventData e) { e.useDragThreshold = false; }

        public void OnDrag(PointerEventData e)
        {
            if (!_fingers.TryGetValue(e.pointerId, out var from) || !App.Current.Stage.ToStage(e.position, out var to)) return;
            _fingers[e.pointerId] = to;
            Drawn(from, to);
        }

        public void OnPointerUp(PointerEventData e) { _fingers.Remove(e.pointerId); }

        void OnDisable() { _fingers.Clear(); }
        void OnApplicationFocus(bool focused) { if (!focused) _fingers.Clear(); }
    }
}
