using UnityEngine;
using UnityEngine.InputSystem;

namespace PayeGames.Platformer.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        private const int MaxJumpCount = 2;
        private const float FastFallInputThreshold = -0.5f;

        [Header("Input")]
        [Tooltip("InputSystem_Actions içindeki Player/Move aksiyonu")]
        [SerializeField] private InputActionReference moveAction;

        [Tooltip("InputSystem_Actions içindeki Player/Jump aksiyonu")]
        [SerializeField] private InputActionReference jumpAction;

        [Tooltip("InputSystem_Actions içindeki Player/Dash aksiyonu")]
        [SerializeField] private InputActionReference dashAction;

        [Header("Movement")]
        [Tooltip("Yatay hareket hızı (birim/saniye)")]
        [SerializeField, Range(0f, 20f)] private float moveSpeed = 5f;

        [Header("Jump")]
        [Tooltip("Yerden yapılan ilk zıplamanın dikey hızı")]
        [SerializeField, Range(0f, 30f)] private float firstJumpVelocity = 8f;

        [Tooltip("Havada yapılan ikinci zıplamanın dikey hızı")]
        [SerializeField, Range(0f, 30f)] private float secondJumpVelocity = 11f;

        [Tooltip("Zeminden ayrıldıktan sonra yerden zıplama hakkının sürdüğü süre (saniye)")]
        [SerializeField, Range(0f, 0.5f)] private float coyoteTime = 0.1f;

        [Header("Dash")]
        [Tooltip("Dash sırasındaki yatay hız")]
        [SerializeField, Range(0f, 50f)] private float dashSpeed = 20f;

        [Tooltip("Dash'in süresi (saniye)")]
        [SerializeField, Range(0.05f, 1f)] private float dashDuration = 0.15f;

        [Tooltip("İki dash arasındaki bekleme süresi (saniye)")]
        [SerializeField, Range(0f, 5f)] private float dashCooldown = 0.5f;

        [Header("Ground Check")]
        [Tooltip("Ayak ucundaki GroundCheck child objesi")]
        [SerializeField] private Transform groundCheck;

        [SerializeField, Range(0.01f, 1f)] private float groundCheckRadius = 0.1f;

        [Tooltip("Zemin ve duvar sayılan layer'lar (Ground)")]
        [SerializeField] private LayerMask groundLayer;

        [Header("Wall Slide")]
        [Tooltip("Karakterin önündeki WallCheck child objesi; ışın buradan gönderilir")]
        [SerializeField] private Transform wallCheck;

        [Tooltip("Duvar ışınının uzunluğu")]
        [SerializeField, Range(0.01f, 1f)] private float wallCheckDistance = 0.1f;

        [Tooltip("Duvarda kayarken en fazla düşme hızı")]
        [SerializeField, Range(0f, 10f)] private float wallSlideMaxFallSpeed = 2f;

        [Header("Wall Jump")]
        [Tooltip("Duvardan zıplamada verilen hız: X duvardan dışarı, Y yukarı")]
        [SerializeField] private Vector2 wallJumpVelocity = new Vector2(6f, 10f);

        [Tooltip("Duvardan zıpladıktan sonra yatay kontrolün kilitli kaldığı süre (saniye)")]
        [SerializeField, Range(0f, 0.5f)] private float wallJumpInputLockDuration = 0.15f;

        [Header("Launch")]
        [Tooltip("Trambolin gibi fırlatıcılardan sonra yatay kontrolün kilitli kaldığı süre (saniye)")]
        [SerializeField, Range(0f, 1f)] private float launchInputLockDuration = 0.25f;

        [Header("Knockback")]
        [Tooltip("Hasar alındığında verilen hız: X baktığı yönün tersine, Y yukarı")]
        [SerializeField] private Vector2 knockbackVelocity = new Vector2(6f, 6f);

        [Tooltip("Knockback sonrası yatay kontrolün kilitli kaldığı süre (saniye)")]
        [SerializeField, Range(0f, 1f)] private float knockbackLockDuration = 0.2f;

        private Rigidbody2D body;
        private Vector2 moveInput;
        private bool isFacingRight = true;
        private bool isGrounded;
        private bool isTouchingWall;
        private bool isWallSliding;
        private bool hasJumpRequest;
        private int jumpCount;
        private bool hasDashRequest;
        private bool isDashing;
        private float dashDirection;
        private float dashEndTime;
        private float nextDashTime;
        private float wallJumpLockEndTime;
        private float knockbackLockEndTime;
        private float launchLockEndTime;
        private float lastGroundedTime;

        public bool IsGrounded => isGrounded;
        public bool IsWallSliding => isWallSliding;
        public bool IsDashing => isDashing;

        // Scale'den okunur ki editörde (Play dışında) de doğru yönü versin
        private Vector2 FacingDirection => transform.localScale.x >= 0f ? Vector2.right : Vector2.left;

        // Duvardan zıplamanın itmesi oyuncu inputuyla hemen ezilmesin diye kısa süre kontrol kilitlenir
        private bool IsWallJumpLocked => Time.time < wallJumpLockEndTime;

        // Aynı sebeple knockback süresince de yatay kontrol kilitlenir
        private bool IsKnockbackLocked => Time.time < knockbackLockEndTime;

        // Trambolin yana/çapraz fırlattığında hareket inputu hızı hemen ezmesin
        private bool IsLaunchLocked => Time.time < launchLockEndTime;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();

            if (groundCheck == null || wallCheck == null)
            {
                Debug.LogError($"{nameof(PlayerController)}: GroundCheck veya WallCheck referansı atanmamış.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (moveAction != null) moveAction.action.Enable();
            if (jumpAction != null) jumpAction.action.Enable();
            if (dashAction != null) dashAction.action.Enable();
        }

        private void OnDisable()
        {
            if (moveAction != null) moveAction.action.Disable();
            if (jumpAction != null) jumpAction.action.Disable();
            if (dashAction != null) dashAction.action.Disable();
        }

        // Input Update'te okunur, fizik FixedUpdate'te uygulanır
        private void Update()
        {
            ReadMoveInput();
            ReadJumpInput();
            ReadDashInput();
            UpdateFacing();
        }

        private void FixedUpdate()
        {
            UpdateGrounded();
            TryStartDash();

            // Dash sürerken normal hareket, duvar kayması ve zıplama devre dışı
            if (isDashing)
            {
                ApplyDash();
                return;
            }

            UpdateWallSlide();
            ApplyMovement();
            ApplyWallSlide();
            TryJump();
        }

        private void ReadMoveInput()
        {
            if (moveAction == null) return;
            moveInput = moveAction.action.ReadValue<Vector2>();
        }

        private void ReadJumpInput()
        {
            if (jumpAction == null) return;
            if (jumpAction.action.WasPressedThisFrame())
                hasJumpRequest = true;
        }

        private void ReadDashInput()
        {
            if (dashAction == null) return;
            if (dashAction.action.WasPressedThisFrame())
                hasDashRequest = true;
        }

        private void UpdateFacing()
        {
            // Dash, duvar zıplaması ve knockback sırasında yön kilitli
            if (isDashing || IsWallJumpLocked || IsKnockbackLocked || IsLaunchLocked) return;

            // Input yokken son baktığı yönü koru
            if (Mathf.Approximately(moveInput.x, 0f)) return;

            SetFacing(moveInput.x > 0f);
        }

        private void SetFacing(bool faceRight)
        {
            if (faceRight == isFacingRight) return;

            isFacingRight = faceRight;
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (isFacingRight ? 1f : -1f);
            transform.localScale = scale;
        }

        private void UpdateGrounded()
        {
            isGrounded = CheckGround();

            if (isGrounded)
                lastGroundedTime = Time.time;

            // Zıpladıktan hemen sonraki karelerde hâlâ zemine değiyor olabilir; yükselirken sayacı sıfırlama
            if (isGrounded && body.linearVelocity.y <= 0f)
                jumpCount = 0;

            ExpireCoyoteTime();
        }

        // Zıplamadan zeminden ayrılınca yerden zıplama hakkı sadece coyoteTime kadar sürer;
        // süre dolunca ilk hak harcanmış sayılır, havadaki ikinci zıplama kalır
        private void ExpireCoyoteTime()
        {
            if (isGrounded) return;
            if (jumpCount > 0) return;
            if (Time.time <= lastGroundedTime + coyoteTime) return;

            jumpCount = 1;
        }

        private bool CheckGround() =>
            Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

        private bool CheckWall() =>
            Physics2D.Raycast(wallCheck.position, FacingDirection, wallCheckDistance, groundLayer);

        private void UpdateWallSlide()
        {
            isTouchingWall = CheckWall();
            // Havada, duvara değiyor ve aşağı iniyorsa duvara yapışık sayılır
            isWallSliding = isTouchingWall && !isGrounded && body.linearVelocity.y < 0f;
        }

        private void ApplyMovement()
        {
            if (IsWallJumpLocked) return;
            if (IsKnockbackLocked) return;
            if (IsLaunchLocked) return;

            // Dikey hızı koru ki yerçekimi/zıplama bozulmasın
            body.linearVelocity = new Vector2(moveInput.x * moveSpeed, body.linearVelocity.y);
        }

        private void ApplyWallSlide()
        {
            if (!isWallSliding) return;

            // Aşağı basılıyken sınır kalkar, karakter normal yerçekimiyle hızlıca iner
            bool isFastFalling = moveInput.y < FastFallInputThreshold;
            if (isFastFalling) return;

            float limitedFallSpeed = Mathf.Max(body.linearVelocity.y, -wallSlideMaxFallSpeed);
            body.linearVelocity = new Vector2(body.linearVelocity.x, limitedFallSpeed);
        }

        private void TryStartDash()
        {
            if (!hasDashRequest) return;
            hasDashRequest = false;

            if (isDashing) return;
            if (IsKnockbackLocked) return;
            if (Time.time < nextDashTime) return;

            isDashing = true;
            isWallSliding = false;
            dashDirection = FacingDirection.x;
            dashEndTime = Time.time + dashDuration;
            nextDashTime = dashEndTime + dashCooldown;
        }

        private void ApplyDash()
        {
            if (Time.time >= dashEndTime)
            {
                isDashing = false;
                // Dash bitince kaymaya devam etmesin, normal hıza dönsün
                body.linearVelocity = new Vector2(moveInput.x * moveSpeed, 0f);
                return;
            }

            // Dikey hız sıfırlanır ki dash düz bir çizgide gitsin
            body.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);
        }

        private void TryJump()
        {
            if (!hasJumpRequest) return;
            hasJumpRequest = false;

            // Havada duvara değiyorsa normal zıplama yerine duvardan zıpla
            if (isTouchingWall && !isGrounded)
            {
                WallJump();
                return;
            }

            if (jumpCount >= MaxJumpCount) return;

            float jumpVelocity = jumpCount == 0 ? firstJumpVelocity : secondJumpVelocity;
            body.linearVelocity = new Vector2(body.linearVelocity.x, jumpVelocity);
            jumpCount++;
        }

        private void WallJump()
        {
            float awayFromWall = -FacingDirection.x;
            body.linearVelocity = new Vector2(awayFromWall * wallJumpVelocity.x, wallJumpVelocity.y);

            // Duvardan uzağa dön ki duvar ışını tekrar aynı duvara değmesin
            SetFacing(awayFromWall > 0f);
            isWallSliding = false;
            wallJumpLockEndTime = Time.time + wallJumpInputLockDuration;

            // Duvardan zıplama ilk hakkı harcar; havada bir kez daha (güçlü) zıplanabilir
            jumpCount = 1;
        }

        // Hasar kaynakları çağırır: karakteri baktığı yönün tersine iter
        public void ApplyKnockback()
        {
            float awayFromFacing = -FacingDirection.x;

            // Dash sürerken vurulursa dash iptal edilir, aksi hâlde ApplyDash knockback'i ezer
            isDashing = false;
            isWallSliding = false;

            body.linearVelocity = new Vector2(awayFromFacing * knockbackVelocity.x, knockbackVelocity.y);
            knockbackLockEndTime = Time.time + knockbackLockDuration;
        }

        // Trambolin gibi fırlatıcılar çağırır: karakteri verilen yönde fırlatır
        public void ApplyLaunch(Vector2 direction, float force)
        {
            if (direction.sqrMagnitude < Mathf.Epsilon) return;

            // Dash veya duvar kayması sürerken fırlatma ezilmesin
            isDashing = false;
            isWallSliding = false;

            Vector2 launchDirection = direction.normalized;

            // Fırlatma yönündeki eski hız atılır, ona dik olan (yatay) hız korunur
            Vector2 velocity = body.linearVelocity;
            Vector2 tangentVelocity = velocity - Vector2.Dot(velocity, launchDirection) * launchDirection;
            body.linearVelocity = tangentVelocity + launchDirection * force;

            // Fırlatma bitene kadar yatay input hızı ezmesin (yana/çapraz fırlatma)
            launchLockEndTime = Time.time + launchInputLockDuration;

            // Trambolinden sonra havadaki zıplama hakları yenilenir
            jumpCount = 0;
        }

        private void OnDrawGizmos()
        {
            DrawGroundCheckGizmo();
            DrawWallCheckGizmo();
        }

        private void DrawGroundCheckGizmo()
        {
            if (groundCheck == null) return;

            // Play modunda gerçek durumu, editörde anlık kontrolü göster
            bool grounded = Application.isPlaying ? isGrounded : CheckGround();

            Gizmos.color = grounded ? Color.green : Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }

        private void DrawWallCheckGizmo()
        {
            if (wallCheck == null) return;

            bool touchingWall = Application.isPlaying ? isTouchingWall : CheckWall();

            Vector3 end = wallCheck.position + (Vector3)FacingDirection * wallCheckDistance;

            Gizmos.color = isWallSliding ? Color.cyan : touchingWall ? Color.green : Color.red;
            Gizmos.DrawLine(wallCheck.position, end);
        }
    }
}
