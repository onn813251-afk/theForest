using UnityEngine;
using UnityEngine.InputSystem;

namespace TheForest.Player
{
    /// <summary>
    /// Di chuyển FPS: đi, sprint, nhảy, trọng lực. Gắn lên capsule Player
    /// (có CharacterController). Nối với SurvivalStats và PlayerBlock: 
    /// Chặn sprint và giảm tốc độ di chuyển tương ứng theo từng vũ khí khi block.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Tốc độ di chuyển")]
        [SerializeField] private float walkSpeed = 4f;
        [SerializeField] private float sprintSpeed = 7f;

        [Header("Nhảy & trọng lực")]
        [SerializeField] private float jumpHeight = 1.2f;
        [SerializeField] private float gravity = -19.62f;

        [Header("Sinh tồn & Phòng thủ")]
        [SerializeField] private SurvivalStats stats;
        [SerializeField] private PlayerBlock playerBlock;
        [Tooltip("Stamina tối thiểu để bắt đầu sprint (tránh nhấp nháy khi gần cạn)")]
        [SerializeField] private float minStaminaToSprint = 5f;

        private CharacterController _controller;
        private Vector2 _moveInput;
        private bool _sprintHeld;
        private bool _jumpQueued;
        private float _verticalVelocity;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (stats == null) stats = GetComponent<SurvivalStats>();
            if (playerBlock == null) playerBlock = GetComponent<PlayerBlock>();
        }

        public void OnMove(InputValue value) => _moveInput = value.Get<Vector2>();
        public void OnSprint(InputValue value) => _sprintHeld = value.isPressed;
        public void OnJump(InputValue value) { if (value.isPressed) _jumpQueued = true; }

        private void Update()
        {
            Vector3 move = transform.right * _moveInput.x + transform.forward * _moveInput.y;
            bool tryingToMove = _moveInput.sqrMagnitude > 0.01f;

            // Trích xuất trạng thái phòng thủ thời gian thực
            bool isBlocking = playerBlock != null && playerBlock.IsBlocking;

            // Điều kiện sprint: Đang giữ phím + di chuyển + còn stamina/energy + KHÔNG ĐANG BLOCK
            bool canSprint = _sprintHeld && tryingToMove && !isBlocking
                             && stats != null && stats.CanExert
                             && stats.StaminaCurrent > minStaminaToSprint;

            // Xác định vận tốc cơ sở dựa trên trạng thái chạy
            float baseSpeed = canSprint ? sprintSpeed : walkSpeed;

            // Áp dụng hệ số giảm tốc độ đặc trưng trích xuất từ dữ liệu vũ khí đang cầm
            float speed = baseSpeed * (playerBlock != null ? playerBlock.MoveSpeedMultiplier : 1f);

            // Đẩy trạng thái sang SurvivalStats để nó xử lý tiêu/hồi stamina (wantSprint đã loại block nên không trừ nhầm)
            if (stats != null)
            {
                stats.IsSprinting = canSprint;
                stats.IsStill = !tryingToMove && _controller.isGrounded;
            }

            // Trọng lực + nhảy
            if (_controller.isGrounded)
            {
                if (_verticalVelocity < 0f) _verticalVelocity = -2f;
                if (_jumpQueued) _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            _jumpQueued = false;
            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = move * speed + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);
        }
    }
}