using System.Collections.Generic;
using UnityEngine;

namespace Sheeko.App
{
    /// <summary>
    /// Every picture, sound, font and data file the app uses. The editor fills it from the Assets/Sheeko folders,
    /// so adding a file there is enough. Files are looked up by name.
    /// </summary>
    public sealed class AssetLibrary : ScriptableObject
    {
        public Sprite[] sprites = new Sprite[0];
        public AudioClip[] clips = new AudioClip[0];
        public TextAsset words, phrases, stickers, letters, starPictures, parents;
        public TextAsset[] stories = new TextAsset[0];
        public Font titleFont, textFont, boldFont;

        Dictionary<string, Sprite> _sprites;
        Dictionary<string, AudioClip> _clips;

        /// <summary>The editor can keep this object between runs, so the lists are made again at each start.</summary>
        public void ForgetLookups()
        {
            _sprites = null;
            _clips = null;
        }

        public Core.ContentPack LoadContent()
        {
            var files = new Core.ContentFiles { Words = words.text, Phrases = phrases.text, Stickers = stickers.text, Letters = letters.text, StarPictures = starPictures.text, Parents = parents.text };
            foreach (var s in stories) files.Stories.Add(s.text);
            return Core.ContentPack.Load(files);
        }

        public Sprite Sprite(string key)
        {
            if (_sprites == null)
            {
                _sprites = new Dictionary<string, Sprite>(sprites.Length);
                foreach (var s in sprites) if (s != null) _sprites[s.name] = s;
            }
            if (_sprites.TryGetValue(key, out var found)) return found;
            Debug.LogError("Missing picture: " + key);
            return null;
        }

        /// <summary>Returns null when there is no such sound. That is normal for voice lines that are not recorded yet.</summary>
        public AudioClip Clip(string key)
        {
            if (_clips == null)
            {
                _clips = new Dictionary<string, AudioClip>(clips.Length);
                foreach (var c in clips) if (c != null) _clips[c.name] = c;
            }
            return key != null && _clips.TryGetValue(key, out var found) ? found : null;
        }
    }
}
