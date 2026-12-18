using System;
using UnityEngine;
using UnityEngine.InputSystem;
using TodayIQuit.Core;
using TodayIQuit.Gameplay;

namespace TodayIQuit.Player
{
    /// <summary>
    /// 玩家控制器：負責處理八方向移動、斜向速度正規化與奔跑體力控制。
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("移動設定")]
        [SerializeField]
        [Tooltip("玩家基礎移動速度（單位：公尺/秒）")]
        private float _moveSpeed = 5f;

        [Header("奔跑與體力設定")]
        [SerializeField]
        [Tooltip("按住 Left Shift 奔跑時的速度倍率")]
        private float _sprintSpeedMultiplier = 1.6f;

        [SerializeField]
        [Tooltip("玩家最大體力值")]
        private float _maxStamina = 100f;

        [SerializeField]
        [Tooltip("奔跑時每秒消耗的體力值")]
        private float _staminaDrainPerSecond = 25f;

        [SerializeField]
        [Tooltip("未奔跑時每秒恢復的體力值")]
        private float _staminaRegenPerSecond = 15f;

        [SerializeField]
        [Tooltip("體力耗盡後需恢復至此數值才可再次奔跑")]
        private float _staminaExhaustedThreshold = 20f;

        /// <summary>
        /// 體力數值變更事件（參數：目前體力、最大體力），供 UI 訂閱顯示。
        /// </summary>
        public event Action<float, float> OnStaminaChanged;

        /// <summary>
        /// 目前是否正在奔跑（可供噪音偵測或動畫系統讀取）。
        /// </summary>
        public bool IsSprinting { get; private set; }

        private Rigidbody2D _rb;
        private Vector2 _moveInput;
        private float _currentStamina;
        private bool _isExhausted;
        private float _externalSpeedMultiplier = 1f;

        /// <summary>
        /// 設定外部移動速度倍率（例如打翻咖啡減速區域）。
        /// </summary>
        /// <param name="multiplier">速度倍率（1 為正常速度）</param>
        public void SetSpeedMultiplier(float multiplier)
        {
            _externalSpeedMultiplier = Mathf.Clamp(multiplier, 0.1f, 3f);
        }

        private void Awake()
        {
            // 快取 Rigidbody2D 元件參照，避免在 Update/FixedUpdate 中重複呼叫 GetComponent
            _rb = GetComponent<Rigidbody2D>();
            _currentStamina = _maxStamina;
        }

        private void Update()
        {
            // 暫停、非遊玩狀態或正在執行任務中時鎖定玩家移動與奔跑輸入
            if ((GameManager.Instance != null && !GameManager.Instance.IsPlaying) ||
                (TaskManager.Instance != null && TaskManager.Instance.IsDoingTask))
            {
                _moveInput = Vector2.zero;
                IsSprinting = false;
                return;
            }

            ReadMoveInput();
            UpdateSprintAndStamina();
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
        /// 處理 Left Shift 奔跑狀態判定與體力消耗／恢復。
        /// </summary>
        private void UpdateSprintAndStamina()
        {
            Keyboard keyboard = Keyboard.current;
            bool wantsToSprint = keyboard != null && keyboard.leftShiftKey.isPressed;
            bool isMoving = _moveInput.sqrMagnitude > 0f;

            // 只有在有移動、按下 Left Shift、未處於力竭狀態且體力大於 0 時才進入奔跑
            IsSprinting = wantsToSprint && isMoving && !_isExhausted && _currentStamina > 0f;

            float previousStamina = _currentStamina;

            if (IsSprinting)
            {
                _currentStamina = Mathf.Max(0f, _currentStamina - _staminaDrainPerSecond * Time.deltaTime);
                if (_currentStamina <= 0f)
                {
                    // 體力歸零進入力竭狀態，避免在 0 體力邊緣反覆觸發奔跑閃爍
                    _isExhausted = true;
                    IsSprinting = false;
                }
            }
            else
            {
                _currentStamina = Mathf.Min(_maxStamina, _currentStamina + _staminaRegenPerSecond * Time.deltaTime);
                if (_isExhausted && _currentStamina >= _staminaExhaustedThreshold)
                {
                    _isExhausted = false;
                }
            }

            if (!Mathf.Approximately(previousStamina, _currentStamina))
            {
                OnStaminaChanged?.Invoke(_currentStamina, _maxStamina);
            }
        }

        /// <summary>
        /// 透過 Rigidbody2D.MovePosition 執行物理移動，確保與牆壁及家具碰撞體正確互動。
        /// </summary>
        private void MovePlayer()
        {
            if (_rb == null) return;

            // 清除碰撞產生的殘餘物理速度，避免玩家放開按鍵後自己滑動
            _rb.linearVelocity = Vector2.zero;

            if (_moveInput == Vector2.zero) return;

            float baseSpeed = IsSprinting ? _moveSpeed * _sprintSpeedMultiplier : _moveSpeed;
            float currentSpeed = baseSpeed * _externalSpeedMultiplier;
            Vector2 targetPosition = _rb.position + _moveInput * (currentSpeed * Time.fixedDeltaTime);
            _rb.MovePosition(targetPosition);
        }
    }
}
