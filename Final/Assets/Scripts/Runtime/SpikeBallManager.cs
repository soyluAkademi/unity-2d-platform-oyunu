using UnityEngine;

namespace PayeGames.Platformer.Hazards
{
    // SpikeBall parent objesine eklenir. Sallanan topa (Spiked Ball)
    // oyun başında tek seferlik bir impulse kuvvet uygular; sarkaç
    // hareketi bundan sonra fizik (HingeJoint2D + yerçekimi) ile sürer.
    public class SpikeBallManager : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Sallanacak top objesinin Rigidbody2D'si")]
        [SerializeField] private Rigidbody2D ballBody;

        [Header("Initial Push")]
        [Tooltip("Başlangıçta uygulanacak kuvvetin yönü (normalize edilir)")]
        [SerializeField] private Vector2 pushDirection = Vector2.right;

        [Tooltip("Başlangıçta uygulanacak kuvvetin şiddeti")]
        [SerializeField, Range(0f, 100f)] private float pushForce = 10f;

        private void Reset()
        {
            // Inspector'da hızlı kurulum için child'daki ilk Rigidbody2D'yi yakala.
            ballBody = GetComponentInChildren<Rigidbody2D>();
        }

        private void Start()
        {
            ApplyInitialPush();
        }

        private void ApplyInitialPush()
        {
            if (ballBody == null)
            {
                Debug.LogWarning($"{name}: ballBody atanmamış, başlangıç kuvveti uygulanmadı.", this);
                return;
            }

            if (pushForce <= 0f) return;

            ballBody.AddForce(pushDirection.normalized * pushForce, ForceMode2D.Impulse);
        }
    }
}
