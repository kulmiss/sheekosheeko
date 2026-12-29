using System;
using System.Collections.Generic;

namespace Sheeko.Core
{
    /// <summary>What a child knows about one word. The box goes from 0 (new) to 5 (known well).</summary>
    public sealed class WordRecord
    {
        public int Box, Seen, Right, Missed, Due, Last;
        /// <summary>The day of the last game it took part in. 0 when it never did.</summary>
        public int Game;
        /// <summary>The most recent game answer was a miss.</summary>
        public bool Weak;
        public bool Answered => Right + Missed > 0;
    }

    public sealed class StoryRecord
    {
        public int Finished;
        public readonly HashSet<int> Stars = new HashSet<int>();
    }

    /// <summary>A sticker the child put in the camp. X and Y are its top left corner on the stage.</summary>
    public sealed class CampItem
    {
        public string Sticker;
        public float X, Y;
    }

    /// <summary>One child. Only a nickname and an avatar are kept, and only on this device.</summary>
    public sealed class Profile
    {
        public int Id;
        public string Nickname, Avatar;
        /// <summary>How hard the word games are, 0 to 2. All of them share it.</summary>
        public int Level, Streak;
        public readonly HashSet<string> Letters = new HashSet<string>();
        public readonly List<CampItem> Camp = new List<CampItem>();
        public bool CampDay;
        public readonly Dictionary<string, WordRecord> Words = new Dictionary<string, WordRecord>();
        public readonly Dictionary<string, StoryRecord> Stories = new Dictionary<string, StoryRecord>();
        public readonly List<string> Stickers = new List<string>();

        /// <summary>How often some games were finished. They grow with it.</summary>
        public readonly Dictionary<string, int> Wins = new Dictionary<string, int>();
        const int WinsForMiddle = 2, WinsForTop = 5;

        /// <summary>The size of a game for this child: 0 at first, then 1, and 2 after a few more.</summary>
        public int SizeOf(string game)
        {
            Wins.TryGetValue(game, out var n);
            return n < WinsForMiddle ? 0 : n < WinsForTop ? 1 : 2;
        }

        public void Win(string game)
        {
            Wins.TryGetValue(game, out var n);
            Wins[game] = Math.Min(WinsForTop, n + 1);
        }

        public WordRecord Word(string id)
        {
            if (!Words.TryGetValue(id, out var r)) Words.Add(id, r = new WordRecord());
            return r;
        }

        public bool Knows(string id) => Words.TryGetValue(id, out var r) && r.Seen > 0;

        public StoryRecord Story(string id)
        {
            if (!Stories.TryGetValue(id, out var r)) Stories.Add(id, r = new StoryRecord());
            return r;
        }
    }

    public sealed class Settings
    {
        public bool Sound = true, Music = true, EnglishHelp = true, LessMovement;
        /// <summary>The grown-ups' area is in Somali instead of English.</summary>
        public bool ParentsInSomali;
    }

    /// <summary>Everything the app remembers.</summary>
    public sealed class SaveData
    {
        public const int MaxProfiles = 3;
        public const int MaxNickname = 12;

        public readonly Settings Settings = new Settings();
        public readonly List<Profile> Profiles = new List<Profile>();
        public int ActiveId, NextId = 1;

        public Profile Active
        {
            get
            {
                foreach (var p in Profiles) if (p.Id == ActiveId) return p;
                return Profiles.Count > 0 ? Profiles[0] : null;
            }
        }

        public Profile AddProfile(string nickname, string avatar, IEnumerable<string> starterStickers)
        {
            if (Profiles.Count >= MaxProfiles) throw new InvalidOperationException("There are already " + MaxProfiles + " profiles.");
            var p = new Profile { Id = NextId++, Nickname = CleanNickname(nickname), Avatar = avatar };
            p.Stickers.AddRange(starterStickers);
            Profiles.Add(p);
            ActiveId = p.Id;
            return p;
        }

        /// <summary>Forgets a child. The caller must also remove the older copies from the disk.</summary>
        public void Delete(Profile p)
        {
            if (!Profiles.Remove(p)) return;
            if (ActiveId == p.Id) ActiveId = Profiles.Count > 0 ? Profiles[0].Id : 0;
        }

        static string CleanNickname(string s)
        {
            s = (s ?? "").Trim();
            if (s.Length > MaxNickname)
            {
                var cut = char.IsHighSurrogate(s[MaxNickname - 1]) ? MaxNickname - 1 : MaxNickname;
                s = s.Substring(0, cut).TrimEnd();
            }
            return s.Length == 0 ? "Saaxiib" : s;
        }
    }
}
