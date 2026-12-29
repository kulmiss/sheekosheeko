using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sheeko.App
{
    /// <summary>A row of buttons along the bottom. When there are too many for one row, arrows turn to the next ones.</summary>
    public sealed class Tray
    {
        const int PerPage = 11;
        const float SlotWidth = 92, SlotHeight = 88, Gap = 10;

        readonly RectTransform _row;
        readonly int _count;
        readonly float _y;
        readonly Action<int, TapTarget> _fill;
        readonly Action<int> _tap;
        readonly List<GameObject> _slots = new List<GameObject>();
        int _page;

        /// <summary>fill draws slot number i into its button. tap is called with the number.</summary>
        public Tray(Transform parent, Color colour, float top, int count, int shown, Action<int, TapTarget> fill, Action<int> tap)
        {
            _count = count;
            _y = top + (Stage.Height - top - SlotHeight) / 2 + 4;
            _fill = fill;
            _tap = tap;
            Ui.Fill(parent, colour, -Stage.Width, top, Stage.Width * 3, Stage.Height);
            Ui.Cloth(parent, -Stage.Width, top, Stage.Width * 3, 14);
            _row = Ui.Node(parent, "Tray", 0, 0, Stage.Width, Stage.Height);
            if (Pages > 1)
            {
                Ui.RoundButton(parent, "icon_back", 14, _y, 54, SlotHeight, Palette.Cream, Palette.Ink, () => Turn(-1), "page").gameObject.name = "Earlier";
                Ui.RoundButton(parent, "icon_next", 1212, _y, 54, SlotHeight, Palette.Cream, Palette.Ink, () => Turn(1), "page").gameObject.name = "Later";
            }
            _page = Mathf.Clamp(shown / PerPage, 0, Pages - 1);
            Refresh();
        }

        int Pages => Mathf.Max(1, (_count + PerPage - 1) / PerPage);

        void Turn(int by)
        {
            _page = (_page + by + Pages) % Pages;
            Refresh();
        }

        /// <summary>Turns to the page that has this slot, and draws it again.</summary>
        public void Open(int index)
        {
            _page = index / PerPage;
            Refresh();
        }

        /// <summary>Draws the visible slots again.</summary>
        public void Refresh()
        {
            foreach (var s in _slots) { s.SetActive(false); UnityEngine.Object.Destroy(s); }
            _slots.Clear();
            int first = _page * PerPage, n = Mathf.Min(PerPage, _count - first);
            var left = (Stage.Width - n * SlotWidth - (n - 1) * Gap) / 2;
            for (var i = 0; i < n; i++)
            {
                var index = first + i;
                var b = Ui.Button(_row, "slot " + index, left + i * (SlotWidth + Gap), _y, SlotWidth, SlotHeight, () => _tap(index));
                b.GetComponent<HitArea>().raycastPadding = new Vector4(-4, -10, -4, -10);
                _fill(index, b);
                _slots.Add(b.gameObject);
            }
        }
    }
}
