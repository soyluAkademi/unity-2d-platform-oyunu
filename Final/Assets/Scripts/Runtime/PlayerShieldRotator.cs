using UnityEngine;

namespace PayeGames.Platformer.Player
{
    // Oyuncunun child'ı olan kalkanı kendi ekseni (Z) etrafında sürekli döndürür.
    // Oyuncu koduyla bağı yoktur; sadece görsel bir efekttir.
    public class PlayerShieldRotator : MonoBehaviour
    {
        [Header("Rotation")]
        [Tooltip("Dönüş hızı (derece/saniye)")]
        [SerializeField, Range(0f, 1440f)] private float rotationSpeed = 180f;

        [Tooltip("İşaretliyse saat yönünde döner")]
        [SerializeField] private bool rotateClockwise = true;

        [Tooltip("Oyuncu yön değiştirdiğinde (localScale.x negatif) dönüş yönü görsel olarak sabit kalsın")]
        [SerializeField] private bool compensateParentFlip = true;

        private float currentAngle;

        private void Update()
        {
            if (rotationSpeed <= 0f) return;

            currentAngle += rotationSpeed * Time.deltaTime * RotationSign;
            transform.localRotation = Quaternion.Euler(0f, 0f, currentAngle);
        }

        private float RotationSign
        {
            get
            {
                float sign = rotateClockwise ? -1f : 1f;
                if (compensateParentFlip && IsParentFlipped) sign = -sign;

                return sign;
            }
        }

        private bool IsParentFlipped => transform.lossyScale.x * transform.lossyScale.y < 0f;
    }
}
