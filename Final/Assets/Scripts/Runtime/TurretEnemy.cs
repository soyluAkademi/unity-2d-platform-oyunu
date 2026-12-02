using UnityEngine;
using UnityEngine.Pool;

namespace PayeGames.Platformer.Enemies
{
    // Taretin kök objesine eklenir. Hedef detectionRadius yarıçaplı dairenin
    // içine girince namlu Z ekseninde hedefe döner; namlu hedefe yeterince
    // yaklaşınca fireInterval aralıklarla mermi fırlatır.
    // Mermiler havuzdan (ObjectPool) gelir, her atışta Instantiate edilmez.
    public class TurretEnemy : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("Takip edilecek hedef (Player)")]
        [SerializeField] private Transform target;

        [Tooltip("Algılama dairesinin yarıçapı")]
        [SerializeField, Range(0.5f, 30f)] private float detectionRadius = 6f;

        [Tooltip("Hedefin pivotuna eklenen nişan kayması (pivot ayaktaysa gövdeye nişan almak için)")]
        [SerializeField] private Vector2 targetAimOffset;

        [Header("Aiming")]
        [Tooltip("Z ekseninde dönecek namlu. Pivotu namlunun dibinde olmalı")]
        [SerializeField] private Transform barrel;

        [Tooltip("Namlunun dönme hızı (derece/saniye)")]
        [SerializeField, Range(10f, 1080f)] private float rotationSpeed = 180f;

        [Tooltip("Namlu görseli varsayılan olarak yukarı bakıyorsa -90, sağa bakıyorsa 0")]
        [SerializeField, Range(-180f, 180f)] private float barrelAngleOffset = -90f;

        [Tooltip("Namlu hedefe bu açıdan daha yakınsa ateş edilir (derece)")]
        [SerializeField, Range(0f, 45f)] private float fireAngleTolerance = 5f;

        [Tooltip("Hedef menzilden çıkınca namlu başlangıç açısına geri döner")]
        [SerializeField] private bool returnToRestWhenIdle = true;

        [Header("Firing")]
        [SerializeField] private TurretProjectile projectilePrefab;

        [Tooltip("Merminin çıkacağı nokta (namlunun ucu, barrel'ın child'ı). Boşsa barrel pozisyonu kullanılır")]
        [SerializeField] private Transform firePoint;

        [SerializeField, Range(1f, 30f)] private float projectileSpeed = 8f;

        [Tooltip("İki atış arası süre (saniye)")]
        [SerializeField, Range(0.1f, 10f)] private float fireInterval = 1.5f;

        [Tooltip("Havuzda tutulacak maksimum mermi sayısı")]
        [SerializeField, Range(1, 50)] private int poolMaxSize = 10;

        private ObjectPool<TurretProjectile> projectilePool;
        private float currentAngle;
        private float restAngle;
        private float nextFireTime;

        private void Awake()
        {
            if (barrel != null)
            {
                currentAngle = barrel.eulerAngles.z;
                restAngle = currentAngle;
            }

            projectilePool = new ObjectPool<TurretProjectile>(
                CreateProjectile,
                actionOnRelease: projectile => projectile.gameObject.SetActive(false),
                actionOnDestroy: DestroyProjectile,
                maxSize: poolMaxSize);
        }

        // Sahne kapanırken mermiler taretten önce yok edilmiş olabilir
        private static void DestroyProjectile(TurretProjectile projectile)
        {
            if (projectile == null) return;

            Destroy(projectile.gameObject);
        }

        private void OnDestroy()
        {
            projectilePool?.Dispose();
        }

        private void Update()
        {
            if (barrel == null) return;

            if (!TryGetTargetDirection(out Vector2 direction))
            {
                if (returnToRestWhenIdle)
                {
                    RotateBarrelTowards(restAngle);
                }

                return;
            }

            float desiredAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + barrelAngleOffset;
            RotateBarrelTowards(desiredAngle);

            if (Mathf.Abs(Mathf.DeltaAngle(currentAngle, desiredAngle)) > fireAngleTolerance) return;

            TryFire();
        }

        // Mesafe kontrolü turretin merkezinden, nişan yönü namlunun pivotundan hesaplanır
        private bool TryGetTargetDirection(out Vector2 direction)
        {
            direction = Vector2.zero;

            if (target == null) return false;
            if (!target.gameObject.activeInHierarchy) return false;

            Vector2 aimPoint = (Vector2)target.position + targetAimOffset;
            Vector2 toTarget = aimPoint - (Vector2)transform.position;
            if (toTarget.sqrMagnitude > detectionRadius * detectionRadius) return false;

            direction = aimPoint - (Vector2)barrel.position;
            return direction.sqrMagnitude > Mathf.Epsilon;
        }

        private void RotateBarrelTowards(float angle)
        {
            currentAngle = Mathf.MoveTowardsAngle(currentAngle, angle, rotationSpeed * Time.deltaTime);
            barrel.rotation = Quaternion.Euler(0f, 0f, currentAngle);
        }

        private void TryFire()
        {
            if (Time.time < nextFireTime) return;
            if (projectilePrefab == null) return;

            Vector2 spawnPosition = firePoint != null ? firePoint.position : barrel.position;
            Vector2 fireDirection = Quaternion.Euler(0f, 0f, currentAngle - barrelAngleOffset) * Vector2.right;

            TurretProjectile projectile = projectilePool.Get();
            projectile.Launch(spawnPosition, fireDirection, projectileSpeed, projectilePool.Release);

            nextFireTime = Time.time + fireInterval;
        }

        private TurretProjectile CreateProjectile()
        {
            TurretProjectile projectile = Instantiate(projectilePrefab);
            projectile.gameObject.SetActive(false);
            return projectile;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRadius);

            if (target == null || barrel == null) return;

            Vector2 aimPoint = (Vector2)target.position + targetAimOffset;
            bool isInRange = (aimPoint - (Vector2)transform.position).sqrMagnitude <= detectionRadius * detectionRadius;
            if (!isInRange) return;

            Gizmos.color = Color.red;
            Gizmos.DrawLine(barrel.position, aimPoint);
        }
    }
}
