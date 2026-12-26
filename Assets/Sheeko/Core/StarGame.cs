using System;
using System.Collections.Generic;

namespace Sheeko.Core
{
    public enum StarResult { Ignored, NotYet, Next, PictureDone }

    /// <summary>Counting: join the stars in order and a picture appears. Three pictures, each with more stars than the one before.</summary>
    public sealed class StarGame
    {
        public const int PicturesPerGame = 3;
        static readonly string[] NumberIds = { "kow", "laba", "saddex", "afar", "shan", "lix", "toddoba", "siddeed", "sagaal", "toban" };

        readonly ContentPack _content;
        readonly Profile _profile;
        readonly SpacedReview _review;
        readonly List<StarPicture> _pictures = new List<StarPicture>();

        public StarGame(ContentPack content, Profile profile, SpacedReview review, Random random)
        {
            _content = content;
            _profile = profile;
            _review = review;
            var left = new List<StarPicture>(content.StarPictures);
            while (left.Count > 0 && _pictures.Count < PicturesPerGame)
            {
                var i = random.Next(left.Count);
                _pictures.Add(left[i]);
                left.RemoveAt(i);
            }
            if (_pictures.Count == 0) throw new DataException("There are no star pictures.");
            _pictures.Sort((a, b) => a.Points.Length.CompareTo(b.Points.Length));
        }

        public int Index { get; private set; }
        public int Count { get; private set; }
        public StarPicture Picture => _pictures[Index];
        public bool PictureDone => Count == Picture.Points.Length;
        public bool IsLast => Index == _pictures.Count - 1;

        /// <summary>The number word of the last star that was tapped, or null before the first.</summary>
        public Word Number => Count == 0 ? null : _content.Word(NumberIds[Count - 1]);

        public StarResult Tap(int star)
        {
            if (star < Count || star >= Picture.Points.Length) return StarResult.Ignored;
            if (star > Count) return StarResult.NotYet;
            Count++;
            _review.Meet(_profile, Number.Id);
            if (!PictureDone) return StarResult.Next;
            _review.Meet(_profile, Picture.Word.Id);
            return StarResult.PictureDone;
        }

        /// <summary>Goes to the next picture. Returns false after the last one.</summary>
        public bool Next()
        {
            if (!PictureDone) throw new InvalidOperationException("The picture is not finished.");
            if (IsLast) return false;
            Index++;
            Count = 0;
            return true;
        }
    }
}
