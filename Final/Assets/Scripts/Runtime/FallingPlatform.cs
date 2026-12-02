using System.Collections;
using PayeGames.Platformer.Player;
using UnityEngine;

namespace PayeGames.Platformer.Hazards
{
    // Üstüne basılınca kısa bir süre titreyip düşen platform. Titreme, oyuncuya
    // "buradan kaç" bilgisini verir; kuvvet uygulanmaz, kaçma kararı oyuncunundur.
    // Düşüş sırasında collider kapanır, böylece platform hiçbir şeye takılmaz ve
    // oyuncu desteğini anında kaybeder.
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public class FallingPlatform : MonoBehaviour
    {
        [Header("Fall")]
        [Tooltip("Temastan düşüşe kadar geçen süre (saniye). Oyuncunun kaçmaya vakti olmalı.")]
        [SerializeField, Range(0f, 3f)] private float fallDelay = 0.4f;

        [Tooltip("Düşerken uygulanan yerçekimi çarpanı. 1'den büyük değer düşüşü ağırlaştırır.")]
        [SerializeField, Range(0f, 10f)] private float fallGravityScale = 2.5f;

        [Tooltip("Düşüş başlayınca collider kapatılsın mı? Kapalıysa platform aşağıdaki zeminlere takılmaz.")]
        [SerializeField] private bool disableColliderOnFall = true;

        [Tooltip("Düşüş başladıktan kaç saniye sonra sahneden silinsin")]
        [SerializeField, Range(0f, 10f)] private float destroyDelay = 2f;

        [Header("Shake")]
        [Tooltip("Titreme genliği (birim). Pixel art'ta küçük tutulmalı.")]
        [SerializeField, Range(0f, 0.5f)] private float shakeAmplitude = 0.04f;

        [Tooltip("Saniyedeki titreme sayısı")]
        [SerializeField, Range(0f, 60f)] private float shakeFrequency = 24f;

        [Header("Trigger")]
        [Tooltip("Sadece üst yüzeye basılınca tetiklensin. Kapalıysa yandan/alttan temas da düşürür.")]
        [SerializeField] private bool requireTopContact = true;

        [Tooltip("Temas noktasının üst yüzeye kabul edilme payı (birim)")]
        [SerializeField, Range(0.01f, 0.5f)] private float topContactTolerance = 0.08f;

        [Header("Animation")]
        [Tooltip("Falling_On / Falling_Off durumlarını taşıyan Animator")]
        [SerializeField] private Animator animator;

        [Header("Debug")]
        [Tooltip("Tetiklenme ve reddedilme sebeplerini Console'a yazar")]
        [SerializeField] private bool logDebugInfo;

        private Rigidbody2D body;
        private Collider2D platformCollider;
        private bool isFalling;

        private void Reset()
        {
            // Platform düşene kadar kinematik durur ve katı zemin olarak davranır
            GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            GetComponent<Collider2D>().isTrigger = false;
            animator = GetComponentInChildren<Animator>();
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            platformCollider = GetComponent<Collider2D>();

            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            if (platformCollider.isTrigger)
                Debug.LogWarning($"{nameof(FallingPlatform)}: Collider2D'de Is Trigger açık, oyuncu platformun üstünde duramaz.", this);

            if (body.bodyType == RigidbodyType2D.Dynamic)
                Debug.LogWarning($"{nameof(FallingPlatform)}: Rigidbody2D Dynamic, platform temas beklemeden düşer. Kinematic olmalı.", this);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (isFalling) return;

            // Collider child objede olabilir, bu yüzden parent'a doğru aranır
            PlayerController player = collision.collider.GetComponentInParent<PlayerController>();
            if (player == null)
            {
                Log($"'{collision.collider.name}' üzerinde PlayerController yok, tetiklenmedi.");
                return;
            }

            if (requireTopContact && !IsTopContact(collision))
            {
                Log($"'{collision.collider.name}' üst yüzeye basmadı, tetiklenmedi.");
                return;
            }

            StartCoroutine(FallRoutine());
        }

        // Temas noktası platformun üst kenarına yeterince yakınsa oyuncu üstte demektir.
        // Normal vektörü yerine konum kullanılır; yön karışıklığına açık değildir.
        private bool IsTopContact(Collision2D collision)
        {
            float topEdge = platformCollider.bounds.max.y - topContactTolerance;

            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).point.y >= topEdge) return true;
            }

            return false;
        }

        private IEnumerator FallRoutine()
        {
            isFalling = true;

            if (animator != null)
                animator.SetTrigger(AnimatorParams.FallingOff);

            Log($"Tetiklendi, {fallDelay} saniye sonra düşecek.");

            yield return Shake(fallDelay);

            if (disableColliderOnFall)
                platformCollider.enabled = false;

            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = fallGravityScale;

            Log("Düşüş başladı.");

            Destroy(gameObject, destroyDelay);
        }

        private IEnumerator Shake(float duration)
        {
            Vector3 restPosition = transform.position;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float offset = Mathf.Sin(elapsed * shakeFrequency * Mathf.PI * 2f) * shakeAmplitude;
                transform.position = restPosition + new Vector3(offset, 0f, 0f);

                yield return null;
            }

            transform.position = restPosition;
        }

        private void Log(string message)
        {
            if (!logDebugInfo) return;

            Debug.Log($"{nameof(FallingPlatform)} ({name}): {message}", this);
        }

        // Tetikleme bandı sahnede görünür, tolerans ayarlarken işe yarar
        private void OnDrawGizmosSelected()
        {
            Collider2D gizmoCollider = GetComponent<Collider2D>();
            if (gizmoCollider == null) return;

            Bounds bounds = gizmoCollider.bounds;
            Vector3 center = new Vector3(bounds.center.x, bounds.max.y - (topContactTolerance * 0.5f), bounds.center.z);
            Vector3 size = new Vector3(bounds.size.x, topContactTolerance, 0f);

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(center, size);
        }
    }
}
