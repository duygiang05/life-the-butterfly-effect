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
}
