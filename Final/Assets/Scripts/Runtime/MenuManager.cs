using PayeGames.Platformer.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PayeGames.Platformer.UI
{
    // Ana menü: Play ile oyun sahnesini yükler, SFX ve müzik butonları sesi açıp kapatır.
    // Ses durumu SoundSettings'te (PlayerPrefs) tutulduğu için diğer sahnelerde de geçerlidir.
    public class MenuManager : MonoBehaviour
    {
        [Header("Play")]
        [SerializeField] private Button playButton;

        [Tooltip("Play'e basınca yüklenecek sahne. Build Profiles > Scene List'te ekli olmalı.")]
        [SerializeField] private string gameSceneName = "Level_1";

        [Header("SFX")]
        [SerializeField] private Button sfxButton;
        [SerializeField] private Sprite sfxOnSprite;
        [SerializeField] private Sprite sfxOffSprite;

        [Header("Music (Intro)")]
        [SerializeField] private Button musicButton;
        [SerializeField] private Sprite musicOnSprite;
        [SerializeField] private Sprite musicOffSprite;

        private void Awake()
        {
            playButton.onClick.AddListener(LoadGameScene);
            sfxButton.onClick.AddListener(ToggleSfx);
            musicButton.onClick.AddListener(ToggleMusic);
        }

        private void Start()
        {
            RefreshSfxButton();
            RefreshMusicButton();
        }

        private void OnDestroy()
        {
            playButton.onClick.RemoveListener(LoadGameScene);
            sfxButton.onClick.RemoveListener(ToggleSfx);
            musicButton.onClick.RemoveListener(ToggleMusic);
        }

        private void LoadGameScene()
        {
            SceneManager.LoadScene(gameSceneName);
        }

        private void ToggleSfx()
        {
            SoundSettings.IsSfxOn = !SoundSettings.IsSfxOn;
            RefreshSfxButton();
        }

        private void ToggleMusic()
        {
            SoundSettings.IsMusicOn = !SoundSettings.IsMusicOn;
            RefreshMusicButton();
        }

        private void RefreshSfxButton()
        {
            sfxButton.image.sprite = SoundSettings.IsSfxOn ? sfxOnSprite : sfxOffSprite;
        }

        private void RefreshMusicButton()
        {
            musicButton.image.sprite = SoundSettings.IsMusicOn ? musicOnSprite : musicOffSprite;
        }
    }
}
