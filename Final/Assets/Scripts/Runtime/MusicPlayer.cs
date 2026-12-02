using System.Collections;
using UnityEngine;

namespace PayeGames.Platformer.Audio
{
    // Arka plan müziklerini sırayla, sonsuz döngüde çalar. Liste bitince başa döner.
    // Parça geçişinde iki AudioSource arasında crossfade yapılır; biri kısılırken diğeri açılır.
    [DisallowMultipleComponent]
    public class MusicPlayer : MonoBehaviour
    {
        private const int SourceCount = 2;

        [Header("Playlist")]
        [Tooltip("Sırayla çalınacak müzikler. Son parçadan sonra ilk parçaya döner.")]
        [SerializeField] private AudioClip[] playlist;

        [Header("Settings")]
        [Tooltip("Müzik ses seviyesi. Play Mode'da canlı değiştirilebilir.")]
        [SerializeField, Range(0f, 1f)] private float volume = 0.5f;

        [Tooltip("Parçalar arası geçiş süresi (saniye). 0 = doğrudan geçiş.")]
        [SerializeField, Min(0f)] private float crossfadeDuration = 2f;

        private readonly AudioSource[] sources = new AudioSource[SourceCount];
        private int activeSourceIndex;
        private int currentTrackIndex = -1;

        private void Awake()
        {
            for (int i = 0; i < SourceCount; i++)
                sources[i] = CreateSource();

            if (!HasPlayableClip())
            {
                Debug.LogWarning($"{nameof(MusicPlayer)}: Playlist boş, müzik çalınmayacak.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            SoundSettings.OnMusicChanged += ApplyMute;
            ApplyMute(SoundSettings.IsMusicOn);
            StartCoroutine(PlayPlaylist());
        }

        private void OnDisable()
        {
            SoundSettings.OnMusicChanged -= ApplyMute;
            StopAllCoroutines();

            foreach (AudioSource source in sources)
                source.Stop();
        }

        private IEnumerator PlayPlaylist()
        {
            while (true)
            {
                AudioClip clip = GetNextClip();

                AudioSource previous = sources[activeSourceIndex];
                activeSourceIndex = (activeSourceIndex + 1) % SourceCount;
                AudioSource current = sources[activeSourceIndex];

                // Çok kısa parçada geçiş, parçanın yarısından uzun olamaz
                float fadeDuration = Mathf.Min(crossfadeDuration, clip.length * 0.5f);

                current.clip = clip;
                current.volume = 0f;
                current.Play();

                yield return Crossfade(previous, current, fadeDuration);

                // Bir sonraki geçiş, parça bitmeden fadeDuration kadar önce başlar
                float switchTime = clip.length - fadeDuration;
                while (current.isPlaying && current.time < switchTime)
                {
                    current.volume = volume;
                    yield return null;
                }
            }
        }

        // unscaledDeltaTime: oyun Time.timeScale = 0 ile durdurulsa da geçiş tamamlanır
        private IEnumerator Crossfade(AudioSource from, AudioSource to, float duration)
        {
            float startVolume = from.volume;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = elapsed / duration;

                from.volume = Mathf.Lerp(startVolume, 0f, progress);
                to.volume = Mathf.Lerp(0f, volume, progress);
                yield return null;
            }

            from.Stop();
            from.clip = null;
            to.volume = volume;
        }

        // Müzik kapalıyken çalmaya devam eder ama duyulmaz; açılınca kaldığı yerden duyulur
        private void ApplyMute(bool isMusicOn)
        {
            foreach (AudioSource source in sources)
                source.mute = !isMusicOn;
        }

        // Boş (null) slotları atlayarak sıradaki parçayı döndürür
        private AudioClip GetNextClip()
        {
            for (int i = 0; i < playlist.Length; i++)
            {
                currentTrackIndex = (currentTrackIndex + 1) % playlist.Length;
                AudioClip clip = playlist[currentTrackIndex];

                if (clip != null)
                    return clip;
            }

            return null;
        }

        private bool HasPlayableClip()
        {
            if (playlist == null) return false;

            foreach (AudioClip clip in playlist)
            {
                if (clip != null)
                    return true;
            }

            return false;
        }

        // Müzik 2D çalar, tek parça döngüye girmez (sıra MusicPlayer'da yönetilir)
        private AudioSource CreateSource()
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            return source;
        }
    }
}
