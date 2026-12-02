using UnityEngine;

namespace PayeGames.Platformer.Enemies
{
    // Düşmanın kök objesine eklenir. Ayak ucundaki ışın boşluk ya da göz
    // hizasındaki ışın duvar görene kadar yürür; sonra durur, bir süre
    // bekler ve ters yöne döner.
    // Hasar bu scriptin işi değil; düşmana ayrıca DamageTrigger eklenir.
    // Fizik kullanmaz; hareket doğrudan Transform üzerinden yapılır.
    public class PatrolEnemy : MonoBehaviour
    {
        private enum PatrolState { Walking, Waiting }

        [Header("Movement")]
        [Tooltip("Yürüme hızı (birim/saniye)")]
        [SerializeField, Range(0.1f, 10f)] private float moveSpeed = 1.5f;

        [Tooltip("Dönmeden önce beklenecek süre (saniye)")]
        [SerializeField, Range(0f, 5f)] private float waitBeforeTurn = 1f;

        [Tooltip("Sprite varsayılan olarak sağa bakıyorsa işaretli bırak")]
        [SerializeField] private bool spriteFacesRight = true;

        [Tooltip("İşaretliyse oyun sola doğru yürüyerek başlar")]
        [SerializeField] private bool startMovingLeft;

        [Header("Checks")]
        [Tooltip("Ön ayak ucundaki kontrol noktası (aşağı ışın → boşluk kontrolü)")]
        [SerializeField] private Transform groundCheck;

        [Tooltip("Göz hizasındaki kontrol noktası (ileri ışın → duvar kontrolü)")]
        [SerializeField] private Transform wallCheck;

        [SerializeField, Range(0.05f, 2f)] private float groundCheckDistance = 0.3f;
        [SerializeField, Range(0.05f, 2f)] private float wallCheckDistance = 0.2f;

        [Tooltip("Zemin ve duvar sayılan katmanlar")]
        [SerializeField] private LayerMask groundLayer;

        [Header("Visuals")]
        [Tooltip("Boş bırakılırsa child'lardan otomatik bulunur")]
        [SerializeField] private Animator animator;

        [Header("Debug")]
        [SerializeField] private bool logDebugInfo;

        private PatrolState state;
        private float waitTimer;
        private float moveDirection;

        private void Reset()
        {
            animator = GetComponentInChildren<Animator>();
        }

        private void Awake()
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
        }

        private void Start()
        {
            SetFacing(startMovingLeft ? -1f : 1f);
            StartWalking();
        }

        private void Update()
        {
            if (state == PatrolState.Waiting)
            {
                TickWait();
                return;
            }

            if (ShouldTurn())
            {
                StartWaiting();
                return;
            }

            transform.position += Vector3.right * (moveDirection * moveSpeed * Time.deltaTime);
        }

        private void TickWait()
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer > 0f) return;

            SetFacing(-moveDirection);
            StartWalking();
        }

        private bool ShouldTurn()
        {
            if (!HasGroundAhead()) return LogTurn("edge");
            if (HasWallAhead()) return LogTurn("wall");

            return false;
        }

        private bool HasGroundAhead()
        {
            if (groundCheck == null) return true;

            return Physics2D.Raycast(groundCheck.position, Vector2.down, groundCheckDistance, groundLayer);
        }

        private bool HasWallAhead()
        {
            if (wallCheck == null) return false;

            Vector2 forward = new Vector2(moveDirection, 0f);
            return Physics2D.Raycast(wallCheck.position, forward, wallCheckDistance, groundLayer);
        }

        private void StartWalking()
        {
            state = PatrolState.Walking;
            SetWalkingAnimation(true);
        }

        private void StartWaiting()
        {
            state = PatrolState.Waiting;
            waitTimer = waitBeforeTurn;
            SetWalkingAnimation(false);
        }

        // Kök objenin scale.x'ini çevirir; kontrol noktaları da child olduğu için onlarla döner
        private void SetFacing(float direction)
        {
            moveDirection = direction;

            float visualSign = spriteFacesRight ? direction : -direction;
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * visualSign;
            transform.localScale = scale;
        }

        private void SetWalkingAnimation(bool isWalking)
        {
            if (animator == null) return;

            animator.SetBool(AnimatorParams.IsWalking, isWalking);
        }

        private bool LogTurn(string reason)
        {
            if (logDebugInfo)
            {
                Debug.Log($"[PatrolEnemy] {name} turning: {reason}", this);
            }

            return true;
        }

        private void OnDrawGizmosSelected()
        {
            float direction = Application.isPlaying ? moveDirection : Mathf.Sign(transform.localScale.x) * (spriteFacesRight ? 1f : -1f);

            if (groundCheck != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawLine(groundCheck.position, groundCheck.position + Vector3.down * groundCheckDistance);
            }

            if (wallCheck != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawLine(wallCheck.position, wallCheck.position + Vector3.right * (direction * wallCheckDistance));
            }
        }
    }
}
