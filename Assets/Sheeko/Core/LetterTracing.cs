using System;
using System.Collections.Generic;

namespace Sheeko.Core
{
    /// <summary>
    /// Follows a finger along the lines of one letter. The finger may wobble, and lifting it loses nothing.
    /// It must go the right way: points far ahead do not count, so a child learns the writing order.
    /// </summary>
    public sealed class LetterTracing
    {
        const float Reach = 19;
        const int LookAhead = 12;

        public LetterTracing(Letter letter) { Letter = letter; }

        public Letter Letter { get; }
        /// <summary>The line being drawn now. It equals the number of lines when the letter is finished.</summary>
        public int Stroke { get; private set; }
        /// <summary>The last point reached on this line.</summary>
        public int At { get; private set; }
        public bool Finished => Stroke == Letter.Strokes.Count;
        public Point[] Line => Letter.Strokes[Math.Min(Stroke, Letter.Strokes.Count - 1)];
        /// <summary>Where the finger should be.</summary>
        public Point Tip => Finished ? Line[Line.Length - 1] : Line[At];

        public enum Step { None, Moved, LineDone, LetterDone }

        /// <summary>The finger went from one place to another, in the letter's own box.</summary>
        public Step Move(Point from, Point to)
        {
            if (Finished) return Step.None;
            // a fast finger jumps between frames, so check the places in between as well
            var hops = Math.Max(1, (int)Math.Ceiling(from.DistanceTo(to) / 6));
            var before = At;
            for (var i = 0; i <= hops; i++)
            {
                var t = i / (float)hops;
                Reached(new Point(from.X + (to.X - from.X) * t, from.Y + (to.Y - from.Y) * t));
            }
            if (At < Line.Length - 2) return At > before ? Step.Moved : Step.None;
            Stroke++;
            At = 0;
            return Finished ? Step.LetterDone : Step.LineDone;
        }

        void Reached(Point p)
        {
            var line = Line;
            var last = Math.Min(line.Length, At + LookAhead);
            for (var i = last - 1; i > At; i--)
                if (line[i].DistanceTo(p) < Reach && line[At].DistanceTo(p) < Reach * 2) { At = i; return; }
        }
    }

    /// <summary>Remembers traced letters and decides when tracing earns a sticker.</summary>
    public static class LetterProgress
    {
        public const int LettersPerSticker = 3;

        /// <summary>Returns true on every third new letter.</summary>
        public static bool Finish(Profile profile, Letter letter) => profile.Letters.Add(letter.Id) && profile.Letters.Count % LettersPerSticker == 0;

        /// <summary>The first letter in the alphabet the child has not traced yet, or the first one when all are done.</summary>
        public static int NextFor(Profile profile, IReadOnlyList<Letter> letters)
        {
            for (var i = 0; i < letters.Count; i++) if (!profile.Letters.Contains(letters[i].Id)) return i;
            return 0;
        }
    }
}
