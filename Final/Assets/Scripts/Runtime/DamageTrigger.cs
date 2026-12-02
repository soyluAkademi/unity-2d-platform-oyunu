using PayeGames.Platformer.Player;
using UnityEngine;

namespace PayeGames.Platformer.Hazards
{
    // Trigger'ına giren oyuncuya hasar verir. Can bitince ölüm işini PlayerHealth
    // yürütür; bu sınıf sadece hasarı bildirir.
    [RequireComponent(typeof(Collider2D))]
    public class DamageTrigger : MonoBehaviour
    {
        [Header("Damage")]
        [Tooltip("Temas başına verilen hasar")]
        [SerializeField, Range(1, 100)] private int damageAmount = 1;

        [Tooltip("Oyuncu engelin üzerinde kalırsa tekrar hasar alma aralığı (saniye). 0 ise sadece girişte bir kez hasar verir.")]
        [SerializeField, Range(0f, 5f)] private float damageInterval = 1f;

        [Header("Debug")]
        [Tooltip("Trigger'a ne girdigini ve hasarin neden verilmedigini Console'a yazar")]
        [SerializeField] private bool logDebugInfo;

        private float nextDamageTime;

        private void Reset()
        {
            // Engelin collider'ı trigger olmalı, aksi hâlde OnTrigger çağrılmaz
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void Awake()
        {
            // En sık yapılan hata: collider trigger olarak işaretlenmemiş
            if (!GetComponent<Collider2D>().isTrigger)
            {
                Debug.LogWarning($"{nameof(DamageTrigger)}: Collider2D'de Is Trigger kapalı, hasar verilemez.", this);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryDealDamage(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (damageInterval <= 0f) return;

            TryDealDamage(other);
        }

        private void TryDealDamage(Collider2D other)
        {
            if (Time.time < nextDamageTime) return;

            if (!IsPlayer(other))
            {
                Log($"'{other.name}' Player tag'ine sahip değil, hasar verilmedi.");
                return;
            }

            // Collider child objede olabilir, bu yüzden parent'a doğru aranır
            PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
            if (health == null)
            {
                Log($"'{other.name}' üzerinde PlayerHealth component'i yok.");
                return;
            }

            if (!health.IsAlive) return;

            health.TakeDamage(damageAmount);
            Log($"Hasar verildi: {damageAmount}. Kalan can: {health.CurrentHealth}/{health.MaxHealth}");
            nextDamageTime = Time.time + damageInterval;
        }

        private void Log(string message)
        {
            if (!logDebugInfo) return;

            Debug.Log($"{nameof(DamageTrigger)} ({name}): {message}", this);
        }

        private static bool IsPlayer(Collider2D other)
        {
            if (other.CompareTag(GameTags.Player)) return true;

            // Collider child objedeyse tag kök objede (Rigidbody2D'nin olduğu yerde) olur
            Rigidbody2D body = other.attachedRigidbody;
            return body != null && body.CompareTag(GameTags.Player);
        }
    }
}
