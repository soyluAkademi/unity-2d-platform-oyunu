using DG.Tweening;
using PayeGames.Platformer.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PayeGames.Platformer.UI
{
    // Oyuncu ölünce Game Over panelini açar (DOFade + DOScale) ve oyunu durdurur.
    // Play mevcut seviyeyi baştan yükler, Main Menu ana menü sahnesini yükler.
    public class GameOverManager : MonoBehaviour
    {
        private const float PausedTimeScale = 0f;
        private const float NormalTimeScale = 1f;

        [Header("Player")]
        [Tooltip("Ölüm event'i dinlenecek oyuncu")]
        [SerializeField] private PlayerHealth playerHealth;

        [Header("Panel")]
        [SerializeField] private GameObject gameOverPanel;

        [Tooltip("Panelin alpha'sı bununla değişir; panel objesinde olmalı")]
        [SerializeField] private CanvasGroup panelCanvasGroup;

        [Tooltip("Game Over sırasında kapatılacak buton (örn. pauseBtn). Boş bırakılabilir.")]
        [SerializeField] private Button pauseButton;

        [Header("Animation")]
        [Tooltip("Ölümden panelin açılmasına kadar geçen süre (saniye)")]
        [SerializeField, Range(0f, 3f)] private float showDelay = 0.75f;

        [SerializeField, Range(0.05f, 1f)] private float animationDuration = 0.35f;

        [Tooltip("Panelin açılırken başladığı ölçek")]
        [SerializeField, Range(0f, 1f)] private float hiddenScale = 0.7f;

        [SerializeField] private Ease openEase = Ease.OutBack;

        [Header("Buttons")]
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button mainMenuButton;

        [Tooltip("Main Menu butonunun yükleyeceği sahne. Build Profiles > Scene List'te ekli olmalı.")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        private Transform panelTransform;
        private Tween panelTween;

        private void Awake()
        {
            panelTransform = gameOverPanel.transform;
            gameOverPanel.SetActive(false);

            playAgainButton.onClick.AddListener(RestartLevel);
            mainMenuButton.onClick.AddListener(LoadMainMenu);
        }

        private void OnEnable()
        {
            if (playerHealth != null)
                playerHealth.OnDied += Show;
        }

        private void OnDisable()
        {
            if (playerHealth != null)
                playerHealth.OnDied -= Show;
        }

        private void OnDestroy()
        {
            playAgainButton.onClick.RemoveListener(RestartLevel);
            mainMenuButton.onClick.RemoveListener(LoadMainMenu);
            panelTween?.Kill();
        }

        private void Show()
        {
            if (pauseButton != null)
                pauseButton.interactable = false;

            gameOverPanel.SetActive(true);
            panelCanvasGroup.alpha = 0f;
            panelCanvasGroup.interactable = false;
            panelTransform.localScale = Vector3.one * hiddenScale;

            // Gecikme boyunca oyun akmaya devam eder (ölüm anı görünsün), sonra durur;
            // SetUpdate(true) sayesinde animasyon timeScale = 0'da da tamamlanır
            panelTween = DOTween.Sequence()
                .AppendInterval(showDelay)
                .AppendCallback(() => Time.timeScale = PausedTimeScale)
                .Append(panelCanvasGroup.DOFade(1f, animationDuration))
                .Join(panelTransform.DOScale(1f, animationDuration).SetEase(openEase))
                .OnComplete(() => panelCanvasGroup.interactable = true)
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        // Aktif sahne yeniden yüklenir; Level_1'deyken Level_1 baştan başlar
        private void RestartLevel()
        {
            LoadScene(SceneManager.GetActiveScene().name);
        }

        private void LoadMainMenu()
        {
            LoadScene(mainMenuSceneName);
        }

        private void LoadScene(string sceneName)
        {
            panelTween?.Kill();
            Time.timeScale = NormalTimeScale;
            SceneManager.LoadScene(sceneName);
        }
    }
}
