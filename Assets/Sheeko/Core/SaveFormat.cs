using System;
using System.Collections.Generic;

namespace Sheeko.Core
{
#pragma warning disable UAL0010, UAL0013 // the list never changes
    /// <summary>Turns SaveData into text and back. Old versions are upgraded one step at a time.</summary>
    public static class SaveFormat
    {
        public const int CurrentVersion = 2;

        // Upgrades[n] turns a version n save into version n + 1. Add an entry each time CurrentVersion goes up.
        static readonly Dictionary<int, Action<JsonObject>> Upgrades = new Dictionary<int, Action<JsonObject>>
        {
            // version 1 was the parent demo: one game, no letters and no camp
            [1] = o =>
            {
                foreach (var p in o.Objects("profiles"))
                    p.Set("level", p.Int("caravanLevel", 0)).Set("streak", p.Int("caravanStreak", 0)).Set("letters", new List<object>()).Set("camp", new List<object>()).Set("campDay", false);
            }
        };

        public static string Write(SaveData d)
        {
            var profiles = new List<object>();
            foreach (var p in d.Profiles) profiles.Add(WriteProfile(p));
            var s = d.Settings;
            return Json.Write(new JsonObject()
                .Set("version", CurrentVersion)
                .Set("settings", new JsonObject().Set("sound", s.Sound).Set("music", s.Music).Set("englishHelp", s.EnglishHelp).Set("lessMovement", s.LessMovement).Set("parentsInSomali", s.ParentsInSomali))
                .Set("activeId", d.ActiveId).Set("nextId", d.NextId).Set("profiles", profiles));
        }

        public static SaveData Read(string text) => Read(text, CurrentVersion, Upgrades);

        /// <summary>The version of a save, or -1 when the text is not a save at all.</summary>
        public static int VersionOf(string text)
        {
            try { return Json.ParseObject(text).Int("version"); }
            catch (DataException) { return -1; }
        }

        internal static SaveData Read(string text, int current, IReadOnlyDictionary<int, Action<JsonObject>> upgrades)
        {
            var o = Json.ParseObject(text);
            var version = o.Int("version");
            if (version > current) throw new DataException("The save is from a newer version of the app.");
            for (; version < current; version++)
            {
                if (!upgrades.TryGetValue(version, out var upgrade)) throw new DataException("There is no upgrade from save version " + version + ".");
                upgrade(o);
            }

            var d = new SaveData();
            var s = o.Object("settings");
            d.Settings.Sound = s.Bool("sound", true);
            d.Settings.Music = s.Bool("music", true);
            d.Settings.EnglishHelp = s.Bool("englishHelp", true);
            d.Settings.LessMovement = s.Bool("lessMovement", false);
            d.Settings.ParentsInSomali = s.Bool("parentsInSomali", false);
            var ids = new HashSet<int>();
            foreach (var j in o.Objects("profiles"))
            {
                var p = ReadProfile(j);
                if (!ids.Add(p.Id)) throw new DataException("Two profiles share the id " + p.Id + ".");
                d.Profiles.Add(p);
                d.NextId = Math.Max(d.NextId, p.Id + 1);
            }
            d.NextId = Math.Max(d.NextId, o.Int("nextId"));
            d.ActiveId = o.Int("activeId");
            return d;
        }

        static JsonObject WriteProfile(Profile p)
        {
            var words = new JsonObject();
            foreach (var pair in p.Words)
            {
                var r = pair.Value;
                words.Set(pair.Key, new JsonObject().Set("box", r.Box).Set("seen", r.Seen).Set("right", r.Right).Set("missed", r.Missed).Set("due", r.Due).Set("last", r.Last).Set("weak", r.Weak).Set("played", r.Played));
            }
            var stories = new JsonObject();
            foreach (var pair in p.Stories)
            {
                var stars = new List<int>(pair.Value.Stars);
                stars.Sort();
                stories.Set(pair.Key, new JsonObject().Set("finished", pair.Value.Finished).Set("stars", stars));
            }
            var camp = new List<object>();
            foreach (var c in p.Camp) camp.Add(new JsonObject().Set("sticker", c.Sticker).Set("x", c.X).Set("y", c.Y));
            var wins = new JsonObject();
            foreach (var pair in p.Wins) wins.Set(pair.Key, pair.Value);
            var letters = new List<string>(p.Letters);
            letters.Sort(StringComparer.Ordinal);
            return new JsonObject().Set("id", p.Id).Set("nickname", p.Nickname).Set("avatar", p.Avatar)
                .Set("level", p.Level).Set("streak", p.Streak)
                .Set("words", words).Set("stories", stories).Set("stickers", p.Stickers)
                .Set("letters", letters).Set("camp", camp).Set("campDay", p.CampDay).Set("wins", wins);
        }

        static Profile ReadProfile(JsonObject j)
        {
            var p = new Profile
            {
                Id = j.Int("id"), Nickname = j.Text("nickname"), Avatar = j.Text("avatar"),
                Level = Limit(j.Int("level", 0), 0, WordGame.TopLevel), Streak = Limit(j.Int("streak", 0), 0, 1), CampDay = j.Bool("campDay", false)
            };
            foreach (var pair in j.Object("words").Values)
            {
                var w = pair.Value as JsonObject ?? throw new DataException("The word \"" + pair.Key + "\" is not an object.");
                p.Words.Add(pair.Key, new WordRecord
                {
                    Box = Limit(w.Int("box"), 0, SpacedReview.TopBox), Seen = Math.Max(0, w.Int("seen")), Right = Math.Max(0, w.Int("right")), Missed = Math.Max(0, w.Int("missed")),
                    Due = w.Int("due"), Last = w.Int("last"), Weak = w.Bool("weak", false), Played = Math.Max(0, w.Int("played", 0)) // older saves do not have it
                });
            }
            foreach (var pair in j.Object("stories").Values)
            {
                var s = pair.Value as JsonObject ?? throw new DataException("The story \"" + pair.Key + "\" is not an object.");
                var r = new StoryRecord { Finished = Math.Max(0, s.Int("finished")) };
                foreach (var star in s.List("stars")) if (star is double d) r.Stars.Add((int)d);
                p.Stories.Add(pair.Key, r);
            }
            foreach (var id in j.Texts("stickers")) if (!p.Stickers.Contains(id)) p.Stickers.Add(id);
            foreach (var id in j.Texts("letters")) p.Letters.Add(id);
            foreach (var c in j.Objects("camp")) p.Camp.Add(new CampItem { Sticker = c.Text("sticker"), X = Place(c.Number("x")), Y = Place(c.Number("y")) });
            // older saves do not have it
            if (j.Has("wins")) foreach (var pair in j.Object("wins").Values) if (pair.Value is double n) p.Wins[pair.Key] = Limit((int)n, 0, 99);
            return p;
        }

        // a damaged number must not reach the next save, which can only hold finite ones
        static float Place(double v) => (float)Math.Max(-9999, Math.Min(9999, v));

        static int Limit(int v, int min, int max) => Math.Max(min, Math.Min(max, v));
    }
}
