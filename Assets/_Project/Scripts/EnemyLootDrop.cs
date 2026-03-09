using UnityEngine;

namespace Akila.FPSFramework
{
    /// <summary>
    /// Component độc lập xử lý việc rớt đồ (Loot Drop) khi enemy chết.
    /// Chỉ cần gắn vào cùng GameObject có <see cref="Damageable"/> là hoạt động,
    /// KHÔNG cần sửa bất kỳ script AI nào.
    /// </summary>
    [RequireComponent(typeof(Damageable))]
    [AddComponentMenu("Akila/FPS Framework/Gameplay/Enemy Loot Drop")]
    public class EnemyLootDrop : MonoBehaviour
    {
        #region ── Inspector Fields ──────────────────────────────────────

        [Header("Loot Settings")]
        [Tooltip("Danh sách prefab ItemPickup có thể rớt (Máu, Đạn, v.v.).")]
        [SerializeField] private GameObject[] lootPrefabs;

        [Tooltip("Tỉ lệ rớt đồ (0 = không bao giờ, 100 = luôn luôn).")]
        [Range(0f, 100f)]
        [SerializeField] private float dropChance = 50f;

        [Tooltip("Độ cao sinh item so với tâm enemy (tránh item lún sàn).")]
        [SerializeField] private float dropHeightOffset = 1f;

        [Tooltip("Thời gian (giây) item tự hủy nếu không được nhặt – chống lag Mobile.")]
        [SerializeField] private float autoDestroyTime = 15f;

        #endregion

        #region ── Private State ─────────────────────────────────────────

        private Damageable damageable;

        #endregion

        #region ── Unity Lifecycle ───────────────────────────────────────

        private void Awake()
        {
            damageable = GetComponent<Damageable>();
        }

        private void OnEnable()
        {
            if (damageable != null)
            {
                // Xóa trước để tránh đăng ký trùng khi object được pool tái sử dụng
                damageable.onDeath.RemoveListener(HandleDeath);
                damageable.onDeath.AddListener(HandleDeath);
            }
        }

        private void OnDisable()
        {
            if (damageable != null)
            {
                damageable.onDeath.RemoveListener(HandleDeath);
            }
        }

        #endregion

        #region ── Loot Logic ────────────────────────────────────────────

        /// <summary>
        /// Callback được gọi khi <see cref="Damageable.onDeath"/> kích hoạt.
        /// Tung xúc xắc, nếu trúng thì spawn ngẫu nhiên 1 item từ mảng prefab.
        /// </summary>
        private void HandleDeath()
        {
            // Không có gì để rớt
            if (lootPrefabs == null || lootPrefabs.Length == 0)
                return;

            // Tung xúc xắc
            float roll = Random.Range(0f, 100f);
            if (roll > dropChance)
                return;

            // Chọn ngẫu nhiên 1 prefab
            int index = Random.Range(0, lootPrefabs.Length);
            GameObject prefab = lootPrefabs[index];

            if (prefab == null)
            {
                Debug.LogWarning($"[EnemyLootDrop] lootPrefabs[{index}] is null on '{gameObject.name}'.");
                return;
            }

            // Spawn item phía trên tâm enemy
            Vector3 spawnPos = transform.position + Vector3.up * dropHeightOffset;
            GameObject droppedItem = Instantiate(prefab, spawnPos, Quaternion.identity);

            // Tự hủy sau khoảng thời gian để giải phóng bộ nhớ
            Destroy(droppedItem, autoDestroyTime);
        }

        #endregion
    }
}
