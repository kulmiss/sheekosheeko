using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace Sheeko.Core.Tests
{
    sealed class FakeClock : IClock
    {
        public int Today { get; set; } = 9000;
    }

    static class TestData
    {
        /// <summary>The real content files, so the tests also catch mistakes in them.</summary>
        public static ContentPack RealContent() => ContentPack.Load(RealFiles());

        public static ContentFiles RealFiles()
        {
            string Read(string name) => File.ReadAllText(Path.Combine(AssetFolder(), "Content", name));
            var files = new ContentFiles
            {
                Words = Read("words.json"), Phrases = Read("phrases.json"), Stickers = Read("stickers.json"), Letters = Read("letters.json"),
                StarPictures = Read("star_pictures.json"), Parents = Read("parents.json")
            };
            var stories = Directory.GetFiles(Path.Combine(AssetFolder(), "Content", "Stories"), "*.json");
            Array.Sort(stories, StringComparer.Ordinal);
            foreach (var s in stories) files.Stories.Add(File.ReadAllText(s));
            return files;
        }

        public static string AssetFolder([CallerFilePath] string here = "")
        {
            // Unity compiles with paths relative to the project folder, dotnet with full paths; both work from here
            return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here), ".."));
        }

        public static Profile NewProfile(ContentPack pack) => new SaveData().AddProfile("Hodan", "word_geel", pack.StarterStickers);
    }
}
