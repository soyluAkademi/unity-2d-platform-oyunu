using DG.Tweening;
using PayeGames.Platformer.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PayeGames.Platformer.UI
{
    // Oyun içi pause paneli. pauseButton paneli açar ve oyunu durdurur (timeScale = 0);
    // Play ve Exit paneli kapatıp oyuna döner, MainMenu ana menü sahnesini yükler.
    // Ses butonları MenuManager ile aynı SoundSettings değerini kullanır.
    public class PauseManager : MonoBehaviour
    {
        private const float PausedTimeScale = 0f;
        private const float NormalTimeScale = 1f;

        [Header("Panel")]
        [SerializeField] private Button pauseButton;
        [SerializeField] private GameObject pausePanel;

        [Tooltip("Panelin alpha'sı bununla değişir; panel objesinde olmalı")]
        [SerializeField] private CanvasGroup panelCanvasGroup;

        [Header("Animation")]
        [SerializeField, Range(0.05f, 1f)] private float animationDuration = 0.25f;

        [Tooltip("Panelin açılırken başladığı / kapanırken küçüldüğü ölçek")]
        [SerializeField, Range(0f, 1f)] private float hiddenScale = 0.7f;

        [SerializeField] private Ease openEase = Ease.OutBack;
        [SerializeField] private Ease closeEase = Ease.InBack;

        [Header("Buttons")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button exitButton;
        [SerializeField] private Button mainMenuButton;

        [Tooltip("MainMenu butonunun yükleyeceği sahne. Build Profiles > Scene List'te ekli olmalı.")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        [Header("SFX")]
        [SerializeField] private Button sfxButton;
        [SerializeField] private Sprite sfxOnSprite;
        [SerializeField] private Sprite sfxOffSprite;

        [Header("Music (Intro)")]
        [SerializeField] private Button musicButton;
        [SerializeField] private Sprite musicOnSprite;
        [SerializeField] private Sprite musicOffSprite;

        private Transform panelTransform;
        private Tween panelTween;
        private bool isPaused;

        private void Awake()
        {
            panelTransform = pausePanel.transform;
            pausePanel.SetActive(false);

            pauseButton.onClick.AddListener(Pause);
            resumeButton.onClick.AddListener(Resume);
            exitButton.onClick.AddListener(Resume);
            mainMenuButton.onClick.AddListener(LoadMainMenu);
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
            pauseButton.onClick.RemoveListener(Pause);
            resumeButton.onClick.RemoveListener(Resume);
            exitButton.onClick.RemoveListener(Resume);
            mainMenuButton.onClick.RemoveListener(LoadMainMenu);
            sfxButton.onClick.RemoveListener(ToggleSfx);
            musicButton.onClick.RemoveListener(ToggleMusic);

            panelTween?.Kill();

            // Sahne pause'dayken kapanırsa sonraki sahne donuk başlamasın
            if (isPaused)
                Time.timeScale = NormalTimeScale;
        }

        private void Pause()
        {
            if (isPaused) return;

            isPaused = true;
            Time.timeScale = PausedTimeScale;
            pauseButton.interactable = false;

            pausePanel.SetActive(true);
            panelCanvasGroup.alpha = 0f;
            panelTransform.localScale = Vector3.one * hiddenScale;

            PlayPanelTween(1f, 1f, openEase)
                .OnComplete(() => panelCanvasGroup.interactable = true);
        }

        private void Resume()
        {
            if (!isPaused) return;

            panelCanvasGroup.interactable = false;

            PlayPanelTween(0f, hiddenScale, closeEase)
                .OnComplete(() =>
                {
                    pausePanel.SetActive(false);
                    isPaused = false;
                    Time.timeScale = NormalTimeScale;
                    pauseButton.interactable = true;
                });
        }

        private void LoadMainMenu()
        {
            panelTween?.Kill();
            isPaused = false;
            Time.timeScale = NormalTimeScale;
            SceneManager.LoadScene(mainMenuSceneName);
        }

        // SetUpdate(true): timeScale = 0 iken de tween ilerlesin
        private Tween PlayPanelTween(float targetAlpha, float targetScale, Ease ease)
        {
            panelTween?.Kill();
            panelCanvasGroup.interactable = false;

            panelTween = DOTween.Sequence()
                .Join(panelCanvasGroup.DOFade(targetAlpha, animationDuration))
                .Join(panelTransform.DOScale(targetScale, animationDuration).SetEase(ease))
                .SetUpdate(true)
                .SetLink(gameObject);

            return panelTween;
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
