using System;
using UnityEngine;

namespace PayeGames.Platformer
{
    // Oyun genelindeki sayaçları tutan tek örnek (singleton).
    // Sahnedeki bir GameObject'e eklenir; sahnede yoksa ilk erişimde kendini oluşturur.
    [DisallowMultipleComponent]
    public class GameManager : MonoBehaviour
    {
        private static GameManager instance;

        public static GameManager Instance
        {
            get
            {
                // Unity "fake null": sahne kapanırken instance yok edilmiş olabilir
                if (instance == null)
                {
                    GameObject host = new GameObject(nameof(GameManager));
                    instance = host.AddComponent<GameManager>();
                }

                return instance;
            }
        }

        [Header("Collectables")]
        [Tooltip("Toplanan civata sayısı. Inspector'da Play Mode sırasında canlı izlenir.")]
        [SerializeField] private int collectedBolts;

        [Tooltip("Toplanan enerji çekirdeği sayısı. Inspector'da Play Mode sırasında canlı izlenir.")]
        [SerializeField] private int collectedEnergyCores;

        [Tooltip("Toplanan kalkan sayısı. Inspector'da Play Mode sırasında canlı izlenir.")]
        [SerializeField] private int collectedShields;

        [Header("Settings")]
        [Tooltip("Sahne değişince GameManager korunsun mu?")]
        [SerializeField] private bool persistBetweenScenes = true;

        [Tooltip("Toplanan her nesneyi Console'a yazar")]
        [SerializeField] private bool logDebugInfo;

        // UI ve diğer sistemler sayaca doğrudan referans vermek yerine bunu dinler
        public event Action<CollectableType, int> OnCollectableChanged;

        public int CollectedBolts => collectedBolts;
        public int CollectedEnergyCores => collectedEnergyCores;
        public int CollectedShields => collectedShields;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;

            if (persistBetweenScenes)
                DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            // UI ilk değerleri yakalayabilsin
            OnCollectableChanged?.Invoke(CollectableType.Bolt, collectedBolts);
            OnCollectableChanged?.Invoke(CollectableType.EnergyCore, collectedEnergyCores);
            OnCollectableChanged?.Invoke(CollectableType.Shield, collectedShields);
        }

        private void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }

        public void AddCollectable(CollectableType type, int amount)
        {
            if (amount <= 0) return;

            switch (type)
            {
                case CollectableType.Bolt:
                    collectedBolts += amount;
                    break;
                case CollectableType.EnergyCore:
                    collectedEnergyCores += amount;
                    break;
                case CollectableType.Shield:
                    collectedShields += amount;
                    break;
                default:
                    Debug.LogWarning($"{nameof(GameManager)}: Bilinmeyen tür '{type}', sayaç artırılmadı.", this);
                    return;
            }

            int total = GetCount(type);
            OnCollectableChanged?.Invoke(type, total);

            if (logDebugInfo)
                Debug.Log($"{nameof(GameManager)}: +{amount} {type}, toplam {total}", this);
        }

        public int GetCount(CollectableType type) => type switch
        {
            CollectableType.Bolt => collectedBolts,
            CollectableType.EnergyCore => collectedEnergyCores,
            CollectableType.Shield => collectedShields,
            _ => 0
        };

        public void ResetCollectables()
        {
            collectedBolts = 0;
            collectedEnergyCores = 0;
            collectedShields = 0;

            OnCollectableChanged?.Invoke(CollectableType.Bolt, collectedBolts);
            OnCollectableChanged?.Invoke(CollectableType.EnergyCore, collectedEnergyCores);
            OnCollectableChanged?.Invoke(CollectableType.Shield, collectedShields);
        }
    }
}
