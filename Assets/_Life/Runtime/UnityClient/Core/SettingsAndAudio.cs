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
        private const string KeyOnboardingDone = "life_onboarding_done";

        public float MusicVolume
        {
            get { return PlayerPrefs.GetFloat(KeyMusic, 0.40f); }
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

        public bool OnboardingDone
        {
            get { return PlayerPrefs.GetInt(KeyOnboardingDone, 0) == 1; }
            set { PlayerPrefs.SetInt(KeyOnboardingDone, value ? 1 : 0); PlayerPrefs.Save(); }
        }
    }

    /// <summary>
    /// Cozy procedural audio engine: gentle pentatonic ambient music loop + soft UI/milestone chimes
    /// (zero unlicensed audio files, full volume & lifecycle pause support — GDD M4/M6).
    /// </summary>
    public sealed class AudioService : MonoBehaviour
    {
        private AudioSource _sfxSource;
        private AudioSource _musicSource;
        private AudioClip _clickClip;
        private AudioClip _chimeClip;
        private AudioClip _milestoneClip;
        private AudioClip _ambientLoopClip;

        private void Awake()
        {
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;

            _clickClip = GenerateSoftTone(523.25f, 0.06f);
            _chimeClip = GenerateSoftTone(659.25f, 0.14f);
            _milestoneClip = GenerateChordChime(new float[] { 523.25f, 659.25f, 783.99f }, 0.36f);
            _ambientLoopClip = GenerateCozyPentatonicLoop();

            _musicSource.clip = _ambientLoopClip;
        }

        public void ApplySettings(SettingsService settings)
        {
            if (settings == null) return;
            if (_sfxSource != null) _sfxSource.volume = settings.SfxVolume;
            if (_musicSource != null)
            {
                _musicSource.volume = settings.MusicVolume * 0.45f;
                if (settings.MusicVolume > 0.01f)
                {
                    if (!_musicSource.isPlaying && _musicSource.clip != null) _musicSource.Play();
                }
                else if (_musicSource.isPlaying)
                {
                    _musicSource.Pause();
                }
            }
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

        public void PlayMilestoneFanfare()
        {
            if (_sfxSource != null && _milestoneClip != null && _sfxSource.volume > 0.01f)
            {
                _sfxSource.PlayOneShot(_milestoneClip);
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (_musicSource == null) return;
            if (paused) _musicSource.Pause();
            else if (_musicSource.clip != null && _musicSource.volume > 0.005f) _musicSource.UnPause();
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

        private static AudioClip GenerateChordChime(float[] freqs, float durationSec)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * durationSec));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float env = Mathf.Pow(1f - (i / (float)samples), 1.4f) * Mathf.Min(1f, i / 400f);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * t);
                }
                data[i] = (sum / freqs.Length) * env * 0.24f;
            }
            AudioClip clip = AudioClip.Create("milestone_chime", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip GenerateCozyPentatonicLoop()
        {
            // Warm 8-second C-major pentatonic music-box / kalimba loop (C4, D4, E4, G4, A4, C5)
            int sampleRate = 22050;
            float duration = 8.0f;
            int totalSamples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[totalSamples];

            float[] notes = new float[] { 261.63f, 329.63f, 392.00f, 440.00f, 392.00f, 329.63f, 293.66f, 329.63f };
            float[] bass = new float[] { 130.81f, 130.81f, 174.61f, 174.61f, 196.00f, 196.00f, 130.81f, 130.81f };
            int stepSamples = totalSamples / notes.Length;

            for (int i = 0; i < totalSamples; i++)
            {
                int step = Mathf.Min(notes.Length - 1, i / stepSamples);
                int local = i - step * stepSamples;
                float localT = local / (float)sampleRate;
                float localFrac = local / (float)stepSamples;

                float noteEnv = Mathf.Min(1f, local / 600f) * Mathf.Exp(-localFrac * 3.2f);
                float bassEnv = Mathf.Min(1f, local / 1200f) * (1f - localFrac * 0.55f);

                float melody = Mathf.Sin(2f * Mathf.PI * notes[step] * localT) * 0.65f
                             + Mathf.Sin(4f * Mathf.PI * notes[step] * localT) * 0.12f;
                float pad = Mathf.Sin(2f * Mathf.PI * bass[step] * localT) * 0.35f;

                data[i] = (melody * noteEnv + pad * bassEnv) * 0.16f;
            }

            AudioClip clip = AudioClip.Create("cozy_ambient_loop", totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
