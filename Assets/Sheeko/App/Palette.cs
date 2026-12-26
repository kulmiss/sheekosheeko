using UnityEngine;

namespace Sheeko.App
{
    /// <summary>The style guide in code: every colour used outside the drawings.</summary>
    public static class Palette
    {
        public static readonly Color Ink = Hex(0x2a1638), Cream = Hex(0xfff6e6), Gold = Hex(0xffd06b), GoldEdge = Hex(0xc26a2c), Coral = Hex(0xff7a5c),
            Teal = Hex(0x1f8a86), DeepTeal = Hex(0x12655f), Shade = new Color32(0x2a, 0x16, 0x38, 0x55), TitleEdge = Hex(0x5a1f5c), DeepGreen = Hex(0x17767a), Sand = Hex(0xffb06a), Mint = Hex(0x8fe0d4), Red = Hex(0xd8344f), Night = Hex(0x23265f), Danger = Hex(0xb3203a), Ember = new Color32(0xff, 0xb0, 0x4a, 0x99);

        public static readonly Color[] Confetti = { Gold, Hex(0x3cc7bd), Coral, Cream };

        public static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        public static Color Fade(Color c, float alpha) { c.a = alpha; return c; }
    }

#pragma warning disable UAL0010, UAL0013 // the list never changes
    /// <summary>The colours of one time of day.</summary>
    public sealed class SkyColours
    {
        public string Name;
        public Color Far, Mid, Near, Ground, Bush, Tuft;
        public bool Stars, Clouds;

        static readonly SkyColours[] All =
        {
            new SkyColours { Name = "day", Far = Palette.Hex(0xf6c07c), Mid = Palette.Hex(0xee9f58), Near = Palette.Hex(0xe08444), Ground = Palette.Hex(0xc96a35), Bush = Palette.Hex(0x2f7d5b), Tuft = Palette.Hex(0x8f4322), Clouds = true },
            new SkyColours { Name = "dusk", Far = Palette.Hex(0xa8456f), Mid = Palette.Hex(0x7a2f66), Near = Palette.Hex(0x4c1f52), Ground = Palette.Hex(0x35163f), Bush = Palette.Hex(0x2a1136), Tuft = Palette.Hex(0x8a3a6a) },
            new SkyColours { Name = "night", Far = Palette.Hex(0x444a9a), Mid = Palette.Hex(0x31357c), Near = Palette.Hex(0x23265f), Ground = Palette.Hex(0x191b48), Bush = Palette.Hex(0x141539), Tuft = Palette.Hex(0x4b50a0), Stars = true }
        };

        public static SkyColours Named(string name)
        {
            foreach (var s in All) if (s.Name == name) return s;
            Debug.LogError("Unknown sky: " + name);
            return All[0];
        }
    }
}
