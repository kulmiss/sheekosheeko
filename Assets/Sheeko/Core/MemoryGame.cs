using System.Collections.Generic;

namespace Sheeko.Core
{
    public enum FlipResult { Ignored, First, Pair, NoPair }

    /// <summary>
    /// Cards lie face down, and every picture is there twice. The name stands under each picture, but nobody has to read it.
    /// </summary>
    public sealed class MemoryGame
    {
        public const string Id = "memory";
        static readonly int[] PairsAtSize = { 3, 4, 5 };

        public sealed class Slot
        {
            public Word Word;
            public bool Up, Done;
        }

        public readonly List<Slot> Cards = new List<Slot>();

        readonly Profile _profile;

        public MemoryGame(Profile profile, WordPicker picker, SpacedReview review)
        {
            _profile = profile;
            foreach (var w in picker.Targets(profile, PairsAtSize[profile.SizeOf(Id)], null, WordPicker.ByEye))
            {
                Cards.Add(new Slot { Word = w });
                Cards.Add(new Slot { Word = w });
                review.Play(profile, w.Id);
            }
            picker.Shuffle(Cards);
        }

        public bool Finished => Cards.TrueForAll(c => c.Done);

        /// <summary>Turns a card over. Two cards that did not belong together are put back first, if they are still open.</summary>
        public FlipResult Flip(int index)
        {
            var card = Cards[index];
            if (card.Done) return FlipResult.Ignored;
            var open = Cards.FindAll(c => c.Up && !c.Done);
            if (open.Count == 2) { PutBack(); open.Clear(); }
            else if (card.Up) return FlipResult.Ignored;
            card.Up = true;
            if (open.Count == 0) return FlipResult.First;
            if (open[0].Word != card.Word) return FlipResult.NoPair;
            open[0].Done = card.Done = true;
            if (Finished) _profile.Win(Id);
            return FlipResult.Pair;
        }

        /// <summary>Turns open cards face down again. Found pairs stay open.</summary>
        public void PutBack() { foreach (var c in Cards) if (!c.Done) c.Up = false; }
    }
}
