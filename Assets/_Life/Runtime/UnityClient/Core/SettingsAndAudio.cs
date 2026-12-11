using UnityEngine;

namespace Life.UnityClient.Core
{
    public sealed class SettingsService
    {
        private const string KeyMusic = "life_music_vol";
        private const string KeySfx = "life_sfx_vol";
        private const string KeyReducedMotion = "life_reduced_motion";
        private const string KeyTapToMove = "life_tap_to_move";
        private const string KeyLargeText = "life_large_text";

        public float MusicVolume
        {
            get { return PlayerPrefs.GetFloat(KeyMusic, 0.55f); }
            set { PlayerPrefs.SetFloat(KeyMusic, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public float SfxVolume
        {
            get { return PlayerPrefs.GetFloat(KeySfx, 0.75f); }
            set { PlayerPrefs.SetFloat(KeySfx, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public bool ReducedMotion
        {
            get { return PlayerPrefs.GetInt(KeyReducedMotion, 0) == 1; }
            set { PlayerPrefs.SetInt(KeyReducedMotion, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public bool TapToMoveEnabled
        {
            get { return PlayerPrefs.GetInt(KeyTapToMove, 1) == 1; }
            set { PlayerPrefs.SetInt(KeyTapToMove, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public bool LargeText
        {
            get { return PlayerPrefs.GetInt(KeyLargeText, 0) == 1; }
            set { PlayerPrefs.SetInt(KeyLargeText, value ? 1 : 0); PlayerPrefs.Save(); }
        }
    }

    /// <summary>
    /// Cozy procedural audio fallback & volume manager for M1 (zero unlicensed audio files).
    /// </summary>
    public sealed class AudioService : MonoBehaviour
    {
        private AudioSource _sfxSource;
        private AudioSource _musicSource;
        private AudioClip _clickClip;
        private AudioClip _chimeClip;

        private void Awake()
        {
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;

            _clickClip = GenerateSoftTone(523.25f, 0.06f);
            _chimeClip = GenerateSoftTone(659.25f, 0.14f);
        }

        public void ApplySettings(SettingsService settings)
        {
            if (settings == null) return;
            if (_sfxSource != null) _sfxSource.volume = settings.SfxVolume;
            if (_musicSource != null) _musicSource.volume = settings.MusicVolume;
        }

        public void PlayClick()
        {
            if (_sfxSource != null && _clickClip != null && _sfxSource.volume > 0.01f)
            {
                _sfxSource.PlayOneShot(_clickClip);
            }
        }

        public void PlayClickChime()
        {
            if (_sfxSource != null && _chimeClip != null && _sfxSource.volume > 0.01f)
            {
                _sfxSource.PlayOneShot(_chimeClip);
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (_musicSource == null) return;
            if (paused) _musicSource.Pause();
            else if (_musicSource.clip != null) _musicSource.UnPause();
        }

        private static AudioClip GenerateSoftTone(float frequency, float durationSec)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * durationSec));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float env = Mathf.Sin(Mathf.PI * (i / (float)samples));
                data[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * env * 0.22f;
            }
            AudioClip clip = AudioClip.Create("soft_tone_" + (int)frequency, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
