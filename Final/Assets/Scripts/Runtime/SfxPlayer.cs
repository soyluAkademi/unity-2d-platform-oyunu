using UnityEngine;

namespace PayeGames.Platformer.Audio
{
    // Sahnede tek bir objede durur, SfxEventChannel'ı dinler ve gelen sesleri
    // tek bir 2D AudioSource üzerinden PlayOneShot ile çalar (allocation yok).
    [RequireComponent(typeof(AudioSource))]
    [DisallowMultipleComponent]
    public class SfxPlayer : MonoBehaviour
    {
        private const float BasePitch = 1f;

        [Header("Channel")]
        [Tooltip("Dinlenecek ses efekti kanalı. Ses çalan nesnelerle aynı asset olmalı.")]
        [SerializeField] private SfxEventChannel channel;

        [Header("Settings")]
        [Tooltip("Tüm efektler için genel ses seviyesi çarpanı")]
        [SerializeField, Range(0f, 1f)] private float masterVolume = 1f;

        [Tooltip("Her çalışta pitch bu kadar rastgele kayar; art arda aynı ses tekdüze duyulmaz. 0 = kapalı.")]
        [SerializeField, Range(0f, 0.3f)] private float pitchVariation = 0.05f;

        private AudioSource audioSource;

        private void Reset()
        {
            ConfigureSource(GetComponent<AudioSource>());
        }

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            ConfigureSource(audioSource);

            if (channel == null)
                Debug.LogWarning($"{nameof(SfxPlayer)}: Channel atanmamış, ses çalınmayacak.", this);
        }

        private void OnEnable()
        {
            if (channel != null)
                channel.OnSfxRequested += HandleSfxRequested;
        }

        private void OnDisable()
        {
            if (channel != null)
                channel.OnSfxRequested -= HandleSfxRequested;
        }

        private void HandleSfxRequested(AudioClip clip, float volume)
        {
            if (!SoundSettings.IsSfxOn) return;

            audioSource.pitch =BasePitch + Random.Range(-pitchVariation, pitchVariation);
            audioSource.PlayOneShot(clip, volume * masterVolume);
        }

        // 2D oyunda efektler konumsal olmamalı; kamera uzaklığı sesi kısmasın
        private static void ConfigureSource(AudioSource source)
        {
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
        }
    }
}
