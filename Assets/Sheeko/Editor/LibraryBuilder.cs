using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sheeko.App;
using Sheeko.Core;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Sheeko.EditorTools
{
    public static class Folders
    {
        public const string Root = "Assets/Sheeko", Generated = Root + "/Generated", Library = Generated + "/AssetLibrary.asset";
        public static readonly string[] Sources = { Root + "/Art", Root + "/Audio", Root + "/Content", Root + "/Fonts" };
    }

    /// <summary>Fills the AssetLibrary from the project folders, and checks the content.</summary>
    public static class LibraryBuilder
    {
        public static void RefreshIfPresent()
        {
            if (AssetDatabase.LoadAssetAtPath<AssetLibrary>(Folders.Library) != null) Refresh();
        }

        public static AssetLibrary Refresh()
        {
            var library = AssetDatabase.LoadAssetAtPath<AssetLibrary>(Folders.Library);
            if (library == null)
            {
                Directory.CreateDirectory(Folders.Generated);
                library = ScriptableObject.CreateInstance<AssetLibrary>();
                AssetDatabase.CreateAsset(library, Folders.Library);
            }
            library.sprites = All<Sprite>("t:Sprite", "Art").Where(s => !AssetDatabase.GetAssetPath(s).Contains("/Icon/")).ToArray();
            library.clips = All<AudioClip>("t:AudioClip", "Audio");
            library.stories = All<TextAsset>("t:TextAsset", "Content/Stories");
            library.words = One<TextAsset>("Content/words.json");
            library.phrases = One<TextAsset>("Content/phrases.json");
            library.stickers = One<TextAsset>("Content/stickers.json");
            library.letters = One<TextAsset>("Content/letters.json");
            library.starPictures = One<TextAsset>("Content/star_pictures.json");
            library.parents = One<TextAsset>("Content/parents.json");
            library.titleFont = One<Font>("Fonts/Grandstander-Black.ttf");
            library.textFont = One<Font>("Fonts/Andika-Regular.ttf");
            library.boldFont = One<Font>("Fonts/Andika-Bold.ttf");
            library.ForgetLookups(); // or a new recording is not found until Unity starts again
            WarnAboutTwins(library.sprites);
            WarnAboutTwins(library.clips);
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssetIfDirty(library);
            return library;
        }

        static T One<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Folders.Root + "/" + path);
            if (asset == null) Debug.LogError("Sheeko: " + path + " is missing.");
            return asset;
        }

        static T[] All<T>(string filter, string folder) where T : Object
        {
            var path = Folders.Root + "/" + folder;
            if (!AssetDatabase.IsValidFolder(path)) return new T[0];
            return AssetDatabase.FindAssets(filter, new[] { path }).Distinct().Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<T>).Where(a => a != null).ToArray();
        }

        // files are looked up by name, so two with the same name would hide each other
        static void WarnAboutTwins(IEnumerable<Object> assets)
        {
            foreach (var g in assets.GroupBy(a => a.name).Where(g => g.Count() > 1))
                Debug.LogError("Sheeko: these files share the name \"" + g.Key + "\": " + string.Join(", ", g.Select(AssetDatabase.GetAssetPath)));
        }

        [MenuItem("Sheeko/Check content", priority = 20)]
        public static void CheckContent()
        {
            var l = Refresh();
            var art = new HashSet<string>(l.sprites.Select(s => s.name));
            var audio = new HashSet<string>(l.clips.Select(c => c.name));
            var issues = ContentCheck.Run(l.LoadContent(), art.Contains, audio.Contains);
            foreach (var i in issues.Where(i => i.Kind == IssueKind.Error)) Debug.LogError("Sheeko: " + i);
            int Count(IssueKind k) => issues.Count(i => i.Kind == k);
            Debug.Log("Sheeko content check: " + Count(IssueKind.Error) + " errors, " + Count(IssueKind.Warning) + " warnings, " + Count(IssueKind.NeedsReview) + " lines that need native review.\n"
                + string.Join("\n", issues.Where(i => i.Kind != IssueKind.Error)));
        }

        [MenuItem("Sheeko/Export recording script", priority = 21)]
        public static void ExportScript()
        {
            const string path = "Docs/recording-script.csv";
            Directory.CreateDirectory("Docs");
            // the mark at the start makes Excel read it as UTF-8
            File.WriteAllText(path, RecordingScript.Csv(Refresh().LoadContent()), new System.Text.UTF8Encoding(true));
            Debug.Log("Sheeko: wrote " + path);
        }
    }
}
