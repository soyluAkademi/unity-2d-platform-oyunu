using System;
using UnityEngine;

namespace PayeGames.Platformer.Audio
{
    // Müzik/SFX açık-kapalı durumunu PlayerPrefs'te saklar. Statik olduğu için
    // sahne değişse de aynı değer okunur; oyun kapanıp açılınca da korunur.
    public static class SoundSettings
    {
        private const string SfxKey = "Sound.SfxOn";
        private const string MusicKey = "Sound.MusicOn";
        private const int On = 1;
        private const int Off = 0;

        public static event Action<bool> OnSfxChanged;
        public static event Action<bool> OnMusicChanged;

        public static bool IsSfxOn
        {
            get => PlayerPrefs.GetInt(SfxKey, On) == On;
            set => Save(SfxKey, value, OnSfxChanged);
        }

        public static bool IsMusicOn
        {
            get => PlayerPrefs.GetInt(MusicKey, On) == On;
            set => Save(MusicKey, value, OnMusicChanged);
        }

        private static void Save(string key, bool isOn, Action<bool> changed)
        {
            PlayerPrefs.SetInt(key, isOn ? On : Off);
            PlayerPrefs.Save();
            changed?.Invoke(isOn);
        }
    }
}
