using System;

namespace Sheeko.Core
{
    /// <summary>When each word lights up while a page is read.</summary>
    public sealed class ReadingTimes
    {
        const float LeadIn = 0.5f, PerWord = 0.3f, PerLetter = 0.055f, Rest = 0.1f;

        public readonly float[] Starts;
        public readonly float Total;

        ReadingTimes(float[] starts, float total) { Starts = starts; Total = total; }

        /// <summary>
        /// With a recording and timing data, uses them. With a recording that has no timing data yet, spreads the words over it by length.
        /// With no recording, uses a calm reading speed. clipLength is 0 when there is no recording.
        /// </summary>
        public static ReadingTimes For(StoryPage page, float clipLength)
        {
            var words = page.Tokens;
            var starts = new float[words.Length];
            if (clipLength > 0 && page.WordStarts != null)
            {
                Array.Copy(page.WordStarts, starts, starts.Length);
                return new ReadingTimes(starts, Math.Max(clipLength, starts[starts.Length - 1] + PerWord));
            }
            float at = 0;
            for (var i = 0; i < words.Length; i++)
            {
                starts[i] = at;
                at += PerWord + words[i].Length * PerLetter;
            }
            if (clipLength > 0)
            {
                for (var i = 0; i < starts.Length; i++) starts[i] *= clipLength / at;
                return new ReadingTimes(starts, clipLength);
            }
            for (var i = 0; i < starts.Length; i++) starts[i] += LeadIn;
            return new ReadingTimes(starts, at + LeadIn + Rest);
        }

        /// <summary>The word being read at a time: -1 before the first, and the number of words once the page is done.</summary>
        public int WordAt(float time)
        {
            if (time >= Total) return Starts.Length;
            var i = -1;
            while (i + 1 < Starts.Length && time >= Starts[i + 1]) i++;
            return i;
        }
    }
}
