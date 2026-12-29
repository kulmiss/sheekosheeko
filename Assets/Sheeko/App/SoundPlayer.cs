using UnityEngine;

namespace Sheeko.App
{
    /// <summary>Plays effects, voice lines and music. A voice line without a recording is silent and reports a length of 0.</summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        const int Effects = 6;
        const float MusicVolume = 0.22f, QuietVolume = 0.07f;

        AssetLibrary _assets;
        readonly AudioSource[] _effects = new AudioSource[Effects];
        AudioSource _voice, _music;
        Core.Settings _settings;
        int _next;
        string _lastName;
        float _lastTime;

        public void Prepare(AssetLibrary assets, Core.Settings settings)
        {
            _assets = assets;
            for (var i = 0; i < Effects; i++) _effects[i] = Source();
            _voice = Source();
            _music = Source();
            _music.loop = true;
            _music.volume = MusicVolume;
            _settings = settings;
            Tune("camp_tune");
            AudioSettings.OnAudioConfigurationChanged += OutputChanged;
        }

        void OnDestroy() { AudioSettings.OnAudioConfigurationChanged -= OutputChanged; }

        // everything stops when headphones or a loudspeaker are connected or removed
        void OutputChanged(bool deviceWasChanged) { Apply(_settings); }

        AudioSource Source()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0;
            return s;
        }

        /// <summary>Changes the background tune. The same tune carries on where it was.</summary>
        public void Tune(string name)
        {
            var clip = _assets.Clip(name);
            if (_music.clip == clip && clip != null) return;
            _music.Stop();
            _music.clip = clip;
            Apply(_settings);
        }

        // the tune steps back while someone speaks
        void Update()
        {
            if (_music != null) _music.volume = Mathf.MoveTowards(_music.volume, Talking ? QuietVolume : MusicVolume, Time.deltaTime * 0.6f);
        }

        public void Apply(Core.Settings settings)
        {
            AudioListener.volume = settings.Sound ? 1 : 0;
            var wanted = settings.Sound && settings.Music && _music.clip != null;
            if (wanted && !_music.isPlaying) _music.Play();
            else if (!wanted) _music.Pause();
        }

        public void Play(string effect, float volume = 1)
        {
            if (string.IsNullOrEmpty(effect)) return;
            var clip = _assets.Clip(effect);
            if (clip == null) return;
            // the same sound twice in one moment is only louder, so skip it
            if (effect == _lastName && Time.unscaledTime - _lastTime < 0.04f) return;
            _lastName = effect;
            _lastTime = Time.unscaledTime;
            var s = _effects[_next];
            _next = (_next + 1) % Effects;
            s.clip = clip;
            s.volume = volume;
            s.Play();
        }

        /// <summary>Whether a line is recorded. Buttons that would only repeat it are left out until then.</summary>
        public bool Has(string line) => _assets.Clip(line) != null;

        /// <summary>Says a line and returns its length in seconds, or 0 when it is not recorded yet.</summary>
        public float Say(string line)
        {
            _voice.Stop();
            var clip = _assets.Clip(line);
            if (clip == null) return 0;
            _voice.clip = clip;
            _voice.Play();
            return clip.length;
        }

        public void Hush() { _voice.Stop(); }
        public bool Talking => _voice.isPlaying;
        public float VoiceTime => _voice.time;
    }
}
