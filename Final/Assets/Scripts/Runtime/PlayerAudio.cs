using PayeGames.Platformer.Audio;
using UnityEngine;

namespace PayeGames.Platformer.Player
{
    // Oyuncu seslerini çalar. PlayerHealth event'lerini dinler, ona geri referans vermez;
    // ses isteği kanal üzerinden sahnedeki SfxPlayer'a gider.
    [RequireComponent(typeof(PlayerHealth))]
    public class PlayerAudio : MonoBehaviour
    {
        [Header("Channel")]
        [Tooltip("Ses isteğinin gönderileceği kanal. Sahnedeki SfxPlayer ile aynı asset olmalı.")]
        [SerializeField] private SfxEventChannel sfxChannel;

        [Header("Damage")]
        [Tooltip("Oyuncu hasar aldığında çalınacak ses")]
        [SerializeField] private AudioClip damageClip;

        [Tooltip("Hasar sesinin seviyesi")]
        [SerializeField, Range(0f, 1f)] private float damageVolume = 1f;

        [Tooltip("Açıkken öldüren darbede de hasar sesi çalınır (OnDamaged ölümde tetiklenmez)")]
        [SerializeField] private bool playDamageClipOnDeath = true;

        private PlayerHealth playerHealth;

        private void Awake()
        {
            playerHealth = GetComponent<PlayerHealth>();

            if (sfxChannel == null)
                Debug.LogWarning($"{nameof(PlayerAudio)}: Sfx Channel atanmamış, oyuncu sesleri çalınmayacak.", this);
        }

        private void OnEnable()
        {
            playerHealth.OnDamaged += PlayDamageSound;
            playerHealth.OnDied += HandleDied;
        }

        private void OnDisable()
        {
            playerHealth.OnDamaged -= PlayDamageSound;
            playerHealth.OnDied -= HandleDied;
        }

        // OnDied, obje kapanmadan önce yayınlanır; ses SfxPlayer'da çaldığı için kesilmez
        private void HandleDied()
        {
            if (!playDamageClipOnDeath) return;

            PlayDamageSound();
        }

        private void PlayDamageSound()
        {
            if (sfxChannel == null) return;

            sfxChannel.Play(damageClip, damageVolume);
        }
    }
}
