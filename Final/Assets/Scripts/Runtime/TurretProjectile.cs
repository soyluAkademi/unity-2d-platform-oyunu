using System;
using PayeGames.Platformer.Player;
using UnityEngine;

namespace PayeGames.Platformer.Enemies
{
    // Taretin fırlattığı mermi. Kinematic Rigidbody2D ile sabit hızda ilerler;
    // oyuncuya çarparsa hasar verir, engele çarparsa ya da ömrü dolarsa kaybolur.
    // Havuzdan geliyorsa Destroy yerine havuza geri döner.
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class TurretProjectile : MonoBehaviour
    {
        [Header("Damage")]
        [SerializeField, Range(1, 100)] private int damageAmount = 1;

        [Header("Lifetime")]
        [Tooltip("Hiçbir şeye çarpmazsa bu süre sonunda kaybolur (saniye)")]
        [SerializeField, Range(0.1f, 10f)] private float lifetime = 3f;

        [Tooltip("Çarpınca merminin yok olacağı katmanlar (zemin/duvar)")]
        [SerializeField] private LayerMask obstacleLayer;

        [Header("Visuals")]
        [Tooltip("Mermi görseli varsayılan olarak yukarı bakıyorsa -90, sağa bakıyorsa 0")]
        [SerializeField, Range(-180f, 180f)] private float spriteAngleOffset = -90f;

        private Rigidbody2D body;
        private Action<TurretProjectile> release;
        private float despawnTime;
        private bool isActive;

        private void Reset()
        {
            GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
        }

        public void Launch(Vector2 position, Vector2 direction, float speed, Action<TurretProjectile> release)
        {
            this.release = release;

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + spriteAngleOffset;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));

            gameObject.SetActive(true);
            body.position = position;
            body.linearVelocity = direction * speed;

            despawnTime = Time.time + lifetime;
            isActive = true;
        }

        private void Update()
        {
            if (Time.time >= despawnTime)
            {
                Despawn();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!isActive) return;

            PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
            if (health != null)
            {
                if (health.IsAlive)
                {
                    health.TakeDamage(damageAmount);
                }

                Despawn();
                return;
            }

            if (IsInLayerMask(other.gameObject.layer, obstacleLayer))
            {
                Despawn();
            }
        }

        private void Despawn()
        {
            // Aynı karede iki collider'a çarpınca havuza iki kez dönmesin
            if (!isActive) return;

            isActive = false;
            body.linearVelocity = Vector2.zero;

            if (release != null)
            {
                release(this);
                return;
            }

            Destroy(gameObject);
        }

        private static bool IsInLayerMask(int layer, LayerMask mask) => (mask.value & (1 << layer)) != 0;
    }
}
