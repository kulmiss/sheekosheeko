namespace Sheeko.Core
{
    /// <summary>One reading of a story: which page is open and which hidden stars were found this time.</summary>
    public sealed class StorySession
    {
        readonly Profile _profile;
        readonly SpacedReview _review;
        readonly bool[] _found;

        public StorySession(Story story, Profile profile, SpacedReview review)
        {
            Story = story;
            _profile = profile;
            _review = review;
            _found = new bool[story.Pages.Count];
        }

        public Story Story { get; }
        public int Index { get; private set; }
        public StoryPage Page => Story.Pages[Index];
        public bool IsFirst => Index == 0;
        public bool IsLast => Index == Story.Pages.Count - 1;
        public bool Finished { get; private set; }

        public bool Found(int page) => _found[page];
        public bool StarWaiting => Page.Star != null && !_found[Index];

        /// <summary>The child tapped a picture. Returns true when it was hiding this page's star.</summary>
        public bool Tap(PageObject o)
        {
            _review.Meet(_profile, o.Word.Id);
            if (!StarWaiting || o.Word.Id != Page.Star) return false;
            _found[Index] = true;
            _profile.Story(Story.Id).Stars.Add(Index);
            return true;
        }

        /// <summary>Goes to the next page. Returns false on the last page, and then the story counts as finished.</summary>
        public bool Next()
        {
            if (!IsLast) { Index++; return true; }
            if (!Finished)
            {
                Finished = true;
                _profile.Story(Story.Id).Finished++;
            }
            return false;
        }

        public bool Back()
        {
            if (IsFirst) return false;
            Index--;
            return true;
        }
    }

    public static class Rewards
    {
        /// <summary>Gives a sticker: the preferred one, or the next one the child does not have. Returns null when they have them all.</summary>
        public static Sticker Give(Profile profile, ContentPack content, string preferred)
        {
            Sticker pick = null;
            if (content.HasSticker(preferred) && !profile.Stickers.Contains(preferred)) pick = content.Sticker(preferred);
            else
                foreach (var s in content.Stickers)
                    if (!profile.Stickers.Contains(s.Id)) { pick = s; break; }
            if (pick != null) profile.Stickers.Add(pick.Id);
            return pick;
        }
    }
}
