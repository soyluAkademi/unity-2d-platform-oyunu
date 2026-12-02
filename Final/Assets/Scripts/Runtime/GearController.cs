using UnityEngine;

namespace PayeGames.Platformer.Hazards
{
    // Boş parent objeye eklenir. Çarkı (gear) Positions altındaki noktalar
    // boyunca sırayla taşır, uçlara gelince bekler ve ters yöne döner.
    // Çark yalnızca hareket ederken kendi ekseni etrafında döner.
    public class GearController : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Hareket edecek çark objesi")]
        [SerializeField] private Transform gear;

        [Tooltip("Waypoint'leri child olarak tutan obje (Positions)")]
        [SerializeField] private Transform waypointsParent;

        [Header("Movement")]
        [Tooltip("Noktalar arası hareket hızı (birim/saniye)")]
        [SerializeField, Range(0.1f, 20f)] private float moveSpeed = 2f;

        [Tooltip("İlk ve son noktada beklenecek süre (saniye)")]
        [SerializeField, Range(0f, 10f)] private float waitAtEnds = 1f;

        [Header("Rotation")]
        [Tooltip("Hareket sırasında dönüş hızı (derece/saniye)")]
        [SerializeField, Range(0f, 1440f)] private float rotationSpeed = 180f;

        [Tooltip("İşaretliyse saat yönünde döner")]
        [SerializeField] private bool rotateClockwise = true;

        private Transform[] waypoints;
        private int targetIndex;
        private int direction = 1;
        private float waitTimer;

        private bool HasPath => gear != null && waypoints != null && waypoints.Length > 1;

        private void Awake()
        {
            CacheWaypoints();
        }

        private void Start()
        {
            if (!HasPath)
            {
                enabled = false;
                return;
            }

            gear.position = waypoints[0].position;
            targetIndex = 1;
            direction = 1;
        }

        private void Update()
        {
            if (waitTimer > 0f)
            {
                waitTimer -= Time.deltaTime;
                return;
            }

            MoveTowardsTarget();
            Rotate();
        }

        private void MoveTowardsTarget()
        {
            Vector3 targetPosition = waypoints[targetIndex].position;
            gear.position = Vector3.MoveTowards(gear.position, targetPosition, moveSpeed * Time.deltaTime);

            if (gear.position != targetPosition) return;

            AdvanceTarget();
        }

        private void AdvanceTarget()
        {
            bool isAtEnd = targetIndex == 0 || targetIndex == waypoints.Length - 1;
            if (isAtEnd)
            {
                direction = -direction;
                waitTimer = waitAtEnds;
            }

            targetIndex += direction;
        }

        private void Rotate()
        {
            if (rotationSpeed <= 0f) return;

            float step = rotationSpeed * Time.deltaTime * (rotateClockwise ? -1f : 1f);
            gear.Rotate(0f, 0f, step);
        }

        private void CacheWaypoints()
        {
            Transform source = waypointsParent != null ? waypointsParent : transform;
            waypoints = new Transform[source.childCount];

            for (int i = 0; i < source.childCount; i++)
            {
                waypoints[i] = source.GetChild(i);
            }
        }

        private void OnDrawGizmos()
        {
            Transform source = waypointsParent != null ? waypointsParent : transform;
            if (source.childCount < 2) return;

            Gizmos.color = Color.cyan;
            for (int i = 0; i < source.childCount - 1; i++)
            {
                Gizmos.DrawLine(source.GetChild(i).position, source.GetChild(i + 1).position);
                Gizmos.DrawWireSphere(source.GetChild(i).position, 0.1f);
            }

            Gizmos.DrawWireSphere(source.GetChild(source.childCount - 1).position, 0.1f);
        }
    }
}
