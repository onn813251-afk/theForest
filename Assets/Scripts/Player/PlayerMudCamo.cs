using System;
using UnityEngine;

namespace TheForest.Player
{
    /// <summary>
    /// Bùn + nguồn tàng hình khác (giáp lizard/leaf, rabbit boots) giảm phát hiện.
    /// GDD: tổng stealth tối đa 50%. Ở đây stealth chủ yếu giảm ĐỘ TO tiếng động (nghe)
    /// và có thể giảm nhẹ tầm nhìn. Rửa trôi khi xuống nước (giống sơn).
    /// Đã tích hợp trần tàng hình phụ thuộc vào GameDifficulty.
    /// </summary>
    public class PlayerMudCamo : MonoBehaviour
    {
        [Header("Nguồn stealth (0..1 mỗi nguồn)")]
        [Range(0f, 1f)][SerializeField] private float mud = 0f;
        [Range(0f, 1f)][SerializeField] private float armorStealth = 0f;
        [Range(0f, 1f)][SerializeField] private float bootsStealth = 0f;

        [Header("Giới hạn (GDD: tối đa 50%)")]
        [Range(0f, 1f)][SerializeField] private float maxStealth = 0.5f;

        [Header("Rửa trôi")]
        [SerializeField] private SurvivalStats stats;

        public event Action<float> OnStealthChanged;

        /// <summary>
        /// Tổng stealth. Lấy giới hạn nhỏ nhất giữa maxStealth của component và MaxStealth từ Difficulty.
        /// </summary>
        public float TotalStealth
        {
            get
            {
                float cap = Mathf.Min(maxStealth, TheForest.World.GameDifficulty.MaxStealth);
                return Mathf.Min(cap, mud + armorStealth + bootsStealth);
            }
        }

        /// <summary>Hệ số nhân ĐỘ TO tiếng động (1 = bình thường, 0.5 = chỉ còn nửa).</summary>
        public float NoiseMultiplier => 1f - TotalStealth;

        private void Awake()
        {
            if (stats == null) stats = GetComponent<SurvivalStats>();
        }

        private void Update()
        {
            if (stats != null && stats.IsWet && mud > 0f)
            {
                mud = Mathf.Max(0f, mud - 0.5f * Time.deltaTime);
                OnStealthChanged?.Invoke(TotalStealth);
            }
        }

        public void ApplyMud(float amount)
        {
            mud = Mathf.Clamp01(mud + amount);
            OnStealthChanged?.Invoke(TotalStealth);
        }

        public void WashMud()
        {
            mud = 0f;
            OnStealthChanged?.Invoke(TotalStealth);
        }

        public void SetArmorStealth(float v)
        {
            armorStealth = Mathf.Clamp01(v);
            OnStealthChanged?.Invoke(TotalStealth);
        }

        public void SetBootsStealth(float v)
        {
            bootsStealth = Mathf.Clamp01(v);
            OnStealthChanged?.Invoke(TotalStealth);
        }

        // ===================== HELPER PHÁT TIẾNG ĐỘNG (Tránh lặp code) =====================
        /// <summary>
        /// Gọi hàm này khi Player tạo ra tiếng ồn (Chạy, chặt cây...). 
        /// Nó sẽ tự động trừ đi độ giảm âm do bùn ngụy trang.
        /// </summary>
        public void EmitPlayerNoise(float baseLoudness)
        {
            TheForest.AI.NoiseSystem.EmitNoise(transform.position, baseLoudness * NoiseMultiplier);
        }
    }
}