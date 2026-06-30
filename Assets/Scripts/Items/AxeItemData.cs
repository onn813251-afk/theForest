using UnityEngine;

namespace TheForest.Items
{
    [CreateAssetMenu(fileName = "New Axe Item Data", menuName = "The Forest/Items/Axe")]
    public class AxeItemData : ItemData
    {
        [Header("Chỉ số công cụ")]
        public float chopDamage = 20f;

        [Header("Tốc độ vung")]
        [Tooltip("Số nhát vung thực hiện trong một giây. Chỉ số càng cao vung càng nhanh.")]
        public float swingSpeed = 1.2f;

        [Tooltip("Thời điểm vàng (tính từ 0 đến 1 của toàn tiến trình) lưỡi rìu chạm vào bề mặt vật thể để áp sát thương.")]
        [Range(0f, 1f)]
        public float hitTimeNormalized = 0.45f;
    }
}