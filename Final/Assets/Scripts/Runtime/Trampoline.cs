using PayeGames.Platformer.Player;
using UnityEngine;

namespace PayeGames.Platformer.Hazards
{
    // Trigger'ına giren oyuncuyu trambolinin baktığı yönde fırlatır ve zıplama
    // animasyonunu tetikler. Yön yerel uzayda tanımlıdır; obje döndürülünce
    // (yan, ters, çapraz) fırlatma yönü de onunla birlikte döner.
    [RequireComponent(typeof(Collider2D))]
    public class Trampoline : MonoBehaviour
    {
        [Header("Launch")]
        [Tooltip("Fırlatma yönü, trambolinin yerel uzayında. Yukarı bakan yüzey için (0,1). Çapraz için örn. (1,1).")]
        [SerializeField] private Vector2 localLaunchDirection = Vector2.up;

        [Tooltip("Oyuncunun fırlatılma hızı (birim/saniye)")]
        [SerializeField, Range(0f, 50f)] private float launchForce = 16f;

        [Tooltip("İki fırlatma arasındaki en kısa süre (saniye)")]
        [SerializeField, Range(0f, 2f)] private float launchCooldown = 0.2f;

        [Header("Animation")]
        [Tooltip("Tramboline_AC controller'ının bağlı olduğu Animator")]
        [SerializeField] private Animator animator;

        [Header("Debug")]
        [Tooltip("Trigger'a ne girdiğini ve fırlatma yönünü Console'a yazar")]
        [SerializeField] private bool logDebugInfo;

        private float nextLaunchTime;

        // Yerel yön dünya uzayına çevrilir; objenin rotasyonu doğrudan buraya yansır
        private Vector2 LaunchDirection => ((Vector2)transform.TransformDirection(localLaunchDirection.normalized)).normalized;

        private void Reset()
        {
            GetComponent<Collider2D>().isTrigger = true;
            animator = GetComponentInChildren<Animator>();
        }

        private void Awake()
        {
            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            if (!GetComponent<Collider2D>().isTrigger)
                Debug.LogWarning($"{nameof(Trampoline)}: Collider2D'de Is Trigger kapalı, fırlatma çalışmaz.", this);

            if (localLaunchDirection.sqrMagnitude < Mathf.Epsilon)
                Debug.LogWarning($"{nameof(Trampoline)}: Local Launch Direction sıfır, fırlatma yapılamaz.", this);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryLaunch(other);
        }

        // Oyuncu trambolinin üstünde kalıp Enter tetiklenmezse tekrar fırlatılsın
        private void OnTriggerStay2D(Collider2D other)
        {
            TryLaunch(other);
        }

        private void TryLaunch(Collider2D other)
        {
            if (Time.time < nextLaunchTime) return;

            // Collider child objede olabilir, bu yüzden parent'a doğru aranır
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null)
            {
                Log($"'{other.name}' üzerinde PlayerController yok, fırlatma yapılmadı.");
                return;
            }

            Vector2 direction = LaunchDirection;
            player.ApplyLaunch(direction, launchForce);
            nextLaunchTime = Time.time + launchCooldown;

            if (animator != null)
                animator.SetTrigger(AnimatorParams.Jumping);

            Log($"'{other.name}' fırlatıldı. Yön: {direction}, güç: {launchForce}");
        }

        private void Log(string message)
        {
            if (!logDebugInfo) return;

            Debug.Log($"{nameof(Trampoline)} ({name}): {message}", this);
        }

        // Fırlatma yönü sahnede her zaman görünür, rotasyon denerken işe yarar
        private void OnDrawGizmos()
        {
            if (localLaunchDirection.sqrMagnitude < Mathf.Epsilon) return;

            Vector3 origin = transform.position;
            Vector3 tip = origin + (Vector3)LaunchDirection;

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(origin, tip);
            Gizmos.DrawWireSphere(tip, 0.08f);
        }
    }
}
