using System;
using System.Collections.Generic;
using System.Globalization;

namespace Sheeko.Core
{
    public readonly struct Point
    {
        public readonly float X, Y;
        public Point(float x, float y) { X = x; Y = y; }

        public float DistanceTo(Point p)
        {
            float dx = X - p.X, dy = Y - p.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }

    /// <summary>Turns the letter shapes in letters.json into points. A shape uses M (start), L (line) and C (curve), like an SVG path.</summary>
    public static class LetterShapes
    {
        public const float Height = 160, Spacing = 3;
        const float FirstWidth = 100, NextWidth = 82;

        /// <summary>Letters such as "sh" are drawn side by side.</summary>
        public static float WidthOf(string letter) => FirstWidth + NextWidth * (letter.Length - 1);

        public static List<Point[]> Lines(string letter, JsonObject shapes)
        {
            var lines = new List<Point[]>();
            for (var i = 0; i < letter.Length; i++)
            {
                var strokes = shapes.Texts(letter[i].ToString());
                if (strokes.Count == 0) throw new DataException("The letter " + letter[i] + " has no lines.");
                foreach (var path in strokes) lines.Add(Line(path, NextWidth * i));
            }
            return lines;
        }

        /// <summary>Points along the path, all about the same distance apart.</summary>
        public static Point[] Line(string path, float right)
        {
            var fine = Fine(path, right);
            float length = 0;
            for (var i = 1; i < fine.Count; i++) length += fine[i].DistanceTo(fine[i - 1]);
            var count = Math.Max(2, (int)Math.Round(length / Spacing));
            var result = new Point[count + 1];
            result[0] = fine[0];
            float walked = 0;
            var at = 1;
            for (var n = 1; n < count; n++)
            {
                var goal = length * n / count;
                float step;
                while (at < fine.Count - 1 && walked + (step = fine[at].DistanceTo(fine[at - 1])) < goal) { walked += step; at++; }
                Point a = fine[at - 1], b = fine[at];
                var part = a.DistanceTo(b);
                var t = part > 0 ? (goal - walked) / part : 0;
                result[n] = new Point(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
            }
            result[count] = fine[fine.Count - 1];
            return result;
        }

        static List<Point> Fine(string path, float right)
        {
            const int curveSteps = 24;
            var numbers = new List<float>();
            var points = new List<Point>();
            var kind = ' ';
            void Finish()
            {
                if (kind == ' ') return;
                var group = kind == 'C' ? 6 : 2;
                if (numbers.Count == 0 || numbers.Count % group != 0 || (kind == 'M') != (points.Count == 0) || (kind == 'M' && numbers.Count != 2)) throw new DataException("The letter line \"" + path + "\" is not valid.");
                for (var i = 0; i < numbers.Count; i += group)
                {
                    Point P(int k) => new Point(numbers[i + k] + right, numbers[i + k + 1]);
                    if (kind != 'C') { points.Add(P(0)); continue; }
                    Point a = points[points.Count - 1], b = P(0), c = P(2), d = P(4);
                    for (var s = 1; s <= curveSteps; s++)
                    {
                        float t = s / (float)curveSteps, u = 1 - t, w0 = u * u * u, w1 = 3 * u * u * t, w2 = 3 * u * t * t, w3 = t * t * t;
                        points.Add(new Point(w0 * a.X + w1 * b.X + w2 * c.X + w3 * d.X, w0 * a.Y + w1 * b.Y + w2 * c.Y + w3 * d.Y));
                    }
                }
                numbers.Clear();
            }
            foreach (var part in path.Replace("M", " M ").Replace("L", " L ").Replace("C", " C ").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (part == "M" || part == "L" || part == "C") { Finish(); kind = part[0]; }
                else if (float.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out var f)) numbers.Add(f);
                else throw new DataException("The letter line \"" + path + "\" is not valid.");
            }
            Finish();
            if (points.Count < 2) throw new DataException("The letter line \"" + path + "\" is too short.");
            return points;
        }
    }
}
