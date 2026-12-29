using System;
using System.Collections.Generic;

namespace Sheeko.Core
{
    /// <summary>Where stickers may stand in the camp, and in which order they are drawn.</summary>
    public static class CampRules
    {
        public const float Left = -20, Right = 1290, Horizon = 420, Floor = 560;

        public static CampItem Find(Profile p, string sticker) => p.Camp.Find(c => c.Sticker == sticker);

        /// <summary>Puts a sticker the child owns into the camp. Returns null when it is not theirs or already there.</summary>
        public static CampItem Add(Profile p, Sticker s, float x)
        {
            if (!p.Stickers.Contains(s.Id) || Find(p, s.Id) != null) return null;
            var item = new CampItem { Sticker = s.Id };
            p.Camp.Add(item);
            Move(p, item, s, x, s.Flies ? 170 : Floor - s.Size);
            return item;
        }

        public static void Remove(Profile p, string sticker) { p.Camp.RemoveAll(c => c.Sticker == sticker); }

        public static void Move(Profile p, CampItem item, Sticker s, float x, float y)
        {
            item.X = Limit(x, Left, Right - s.Size);
            // everything but a flyer keeps its feet on the ground
            item.Y = Limit(y, s.Flies ? 0 : Horizon - s.Size * 0.93f, Floor - s.Size * 0.9f);
        }

        /// <summary>What stands nearer is drawn later. Stickers the app no longer knows are dropped.</summary>
        public static void Sort(Profile p, ContentPack content)
        {
            p.Stickers.RemoveAll(id => !content.HasSticker(id));
            p.Camp.RemoveAll(c => !content.HasSticker(c.Sticker));
            foreach (var c in p.Camp) Move(p, c, content.Sticker(c.Sticker), c.X, c.Y); // its size may have changed since
            float Feet(CampItem c) => c.Y + content.Sticker(c.Sticker).Size;
            var order = new List<CampItem>(p.Camp);
            // List.Sort may swap equal ones, which would make stickers flicker
            p.Camp.Sort((a, b) => { var k = Feet(a).CompareTo(Feet(b)); return k != 0 ? k : order.IndexOf(a).CompareTo(order.IndexOf(b)); });
        }

        static float Limit(float v, float min, float max) => Math.Max(min, Math.Min(max, v));
    }
}
