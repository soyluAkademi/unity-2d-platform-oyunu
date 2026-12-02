using UnityEngine;

namespace PayeGames.Platformer.Player
{
    // Hareket kodunu değiştirmez; Animator'ı Rigidbody2D hızı ve zemin durumuyla besler.
    // Rigidbody2D ile aynı objede durur, Animator child objede olabilir.
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(PlayerHealth))]
    public class PlayerAnimationController : MonoBehaviour
    {
        [Tooltip("Görseli taşıyan child objedeki Animator")]
        [SerializeField] private Animator animator;

        private Rigidbody2D body;
        private PlayerController playerController;
        private PlayerHealth playerHealth;

        // Component eklendiğinde child'daki Animator'ı otomatik bağlar (sadece editör)
        private void Reset()
        {
            animator = GetComponentInChildren<Animator>();
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            playerController = GetComponent<PlayerController>();
            playerHealth = GetComponent<PlayerHealth>();

            if (animator == null)
            {
                Debug.LogError($"{nameof(PlayerAnimationController)}: Animator referansı atanmamış.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            playerHealth.OnDamaged += PlayHitAnimation;
        }

        private void OnDisable()
        {
            playerHealth.OnDamaged -= PlayHitAnimation;
        }

        // Hasar anında tek seferlik tetikleyici; süreklilik gerektiren durumlar Update'te bool olarak beslenir
        private void PlayHitAnimation()
        {
            animator.SetTrigger(AnimatorParams.Hit);
        }

        private void Update()
        {
            Vector2 velocity = body.linearVelocity;

            // xVelocity: sol yürüme (-0.1) / idle (0) / sağ yürüme (0.1)
            animator.SetFloat(AnimatorParams.XVelocity, velocity.x);
            // yVelocity: düşüş (-1) / zıplama (1)
            animator.SetFloat(AnimatorParams.YVelocity, velocity.y);
            animator.SetBool(AnimatorParams.IsGrounded, playerController.IsGrounded);
            animator.SetBool(AnimatorParams.IsWallSliding, playerController.IsWallSliding);
        }
    }
}
