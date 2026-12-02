using PayeGames.Platformer.Audio;
using PayeGames.Platformer.Player;
using UnityEngine;

namespace PayeGames.Platformer.Collectables
{
    // Oyuncu trigger'a girince türüne göre etki uygulayıp kendini yok eden
    // toplanabilir nesne. Tür Inspector'dan seçilir (civata / enerji çekirdeği).
    [RequireComponent(typeof(Collider2D))]
    public class Collectable : MonoBehaviour
    {
        [Header("Type")]
        [Tooltip("Nesnenin türü. GameManager sayacı ve uygulanan etki buna göre değişir.")]
        [SerializeField] private CollectableType type = CollectableType.Bolt;

        [Tooltip("Bu nesne toplanınca sayaca eklenecek miktar")]
        [SerializeField, Min(1)] private int amount = 1;

        [Header("Energy Core")]
        [Tooltip("Sadece Energy Core türünde kullanılır: oyuncunun canına eklenecek miktar")]
        [SerializeField, Min(1)] private int healAmount = 1;

        [Tooltip("Açıkken, oyuncunun canı zaten doluysa çekirdek toplanmaz (sahnede kalır)")]
        [SerializeField] private bool requireMissingHealth = true;

        [Header("Shield")]
        [Tooltip("Sadece Shield türünde kullanılır: koruma süresi (saniye). 0 ise PlayerShield'deki varsayılan süre kullanılır.")]
        [SerializeField, Min(0f)] private float shieldDuration;

        [Header("Feedback")]
        [Tooltip("Ses isteğinin gönderileceği kanal. Sahnedeki SfxPlayer ile aynı asset olmalı.")]
        [SerializeField] private SfxEventChannel sfxChannel;

        [Tooltip("Toplanınca çalınacak ses (opsiyonel)")]
        [SerializeField] private AudioClip pickupClip;

        [Tooltip("Toplama sesinin seviyesi")]
        [SerializeField, Range(0f, 1f)] private float pickupVolume = 1f;

        [Tooltip("Toplanınca oluşturulacak efekt prefab'ı (opsiyonel)")]
        [SerializeField] private GameObject pickupEffect;

        [Header("Debug")]
        [Tooltip("Trigger'a ne girdiğini Console'a yazar")]
        [SerializeField] private bool logDebugInfo;

        private bool isCollected;

        private void Reset()
        {
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void Awake()
        {
            if (!GetComponent<Collider2D>().isTrigger)
                Debug.LogWarning($"{nameof(Collectable)}: Collider2D'de Is Trigger kapalı, toplama çalışmaz.", this);

            if (pickupClip != null && sfxChannel == null)
                Debug.LogWarning($"{nameof(Collectable)}: Pickup Clip atanmış ama Sfx Channel boş, ses çalınmayacak.", this);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryCollect(other);
        }

        // Can dolayken bekleyen çekirdek, oyuncu hasar alınca üstündeyken de toplanabilsin
        private void OnTriggerStay2D(Collider2D other)
        {
            TryCollect(other);
        }

        private void TryCollect(Collider2D other)
        {
            if (isCollected) return;

            // Collider child objede olabilir, bu yüzden parent'a doğru aranır
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null)
            {
                Log($"'{other.name}' oyuncu değil, toplanmadı.");
                return;
            }

            if (!TryApplyEffect(player))
                return;

            isCollected = true;
            GameManager.Instance.AddCollectable(type, amount);
            PlayFeedback();

            Log($"Toplandı: {type} (+{amount}).");
            Destroy(gameObject);
        }

        // Türe özel etki. false dönerse nesne toplanmaz, sahnede kalır.
        private bool TryApplyEffect(PlayerController player) => type switch
        {
            CollectableType.EnergyCore => TryHeal(player),
            CollectableType.Shield => TryActivateShield(player),
            _ => true
        };

        private bool TryActivateShield(PlayerController player)
        {
            PlayerShield shield = player.GetComponent<PlayerShield>();
            if (shield == null)
            {
                Log("Oyuncuda PlayerShield yok, kalkan açılamadı.");
                return false;
            }

            if (shieldDuration > 0f)
                shield.Activate(shieldDuration);
            else
                shield.Activate();

            return true;
        }

        private bool TryHeal(PlayerController player)
        {
            PlayerHealth health = player.GetComponent<PlayerHealth>();
            if (health == null)
            {
                Log("Oyuncuda PlayerHealth yok, can artırılamadı.");
                return false;
            }

            if (requireMissingHealth && health.CurrentHealth >= health.MaxHealth)
            {
                Log("Oyuncunun canı zaten dolu, çekirdek bekliyor.");
                return false;
            }

            health.Heal(healAmount);
            return true;
        }

        // Nesne hemen yok olduğu için ses kendi AudioSource'undan değil,
        // kanal üzerinden sahnedeki SfxPlayer'dan çalınır
        private void PlayFeedback()
        {
            if (pickupClip != null && sfxChannel != null)
                sfxChannel.Play(pickupClip, pickupVolume);

            if (pickupEffect != null)
                Instantiate(pickupEffect, transform.position, Quaternion.identity);
        }

        private void Log(string message)
        {
            if (!logDebugInfo) return;

            Debug.Log($"{nameof(Collectable)} ({name}): {message}", this);
        }
    }
}
