using UnityEngine;
using UnityEngine.InputSystem;

namespace TodayIQuit.Player
{
    /// <summary>
    /// 玩家控制器：負責處理八方向移動與斜向速度正規化。
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("移動設定")]
        [SerializeField]
        [Tooltip("玩家基礎移動速度（單位：公尺/秒）")]
        private float _moveSpeed = 5f;

        private Rigidbody2D _rb;
        private Vector2 _moveInput;

        private void Awake()
        {
            // 快取 Rigidbody2D 元件參照，避免在 Update/FixedUpdate 中重複呼叫 GetComponent
            _rb = GetComponent<Rigidbody2D>();
        }

        private void Update()
        {
            ReadMoveInput();
        }

        private void FixedUpdate()
        {
            MovePlayer();
        }

        /// <summary>
        /// 讀取鍵盤 WASD 與方向鍵輸入，並進行斜向正規化。
        /// </summary>
        private void ReadMoveInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                _moveInput = Vector2.zero;
                return;
            }

            float horizontal = 0f;
            float vertical = 0f;

            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) horizontal -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) horizontal += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) vertical -= 1f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) vertical += 1f;

            Vector2 rawInput = new Vector2(horizontal, vertical);

            // 斜向移動時向量長度會大於 1（約 1.414），正規化後可確保八方向移動速度一致
            _moveInput = rawInput.sqrMagnitude > 1f ? rawInput.normalized : rawInput;
        }

        /// <summary>
        /// 透過 Rigidbody2D.MovePosition 執行物理移動，確保與牆壁及家具碰撞體正確互動。
        /// </summary>
        private void MovePlayer()
        {
            if (_rb == null || _moveInput == Vector2.zero) return;

            Vector2 targetPosition = _rb.position + _moveInput * (_moveSpeed * Time.fixedDeltaTime);
            _rb.MovePosition(targetPosition);
        }
    }
}
