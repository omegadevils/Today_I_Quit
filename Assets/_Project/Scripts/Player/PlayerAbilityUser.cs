using System;
using UnityEngine;
using UnityEngine.InputSystem;
using TodayIQuit.Core;

namespace TodayIQuit.Player
{
    /// <summary>
    /// 玩家主動能力控制器：負責處理 Space 空白鍵觸發主動能力與冷卻計時。
    /// </summary>
    public class PlayerAbilityUser : MonoBehaviour
    {
        [Header("主動能力設定")]
        [SerializeField]
        [Tooltip("目前裝備的主動能力名稱（MVP 占位顯示）")]
        private string _equippedAbilityName = "Espresso Boost";

        [SerializeField]
        [Tooltip("主動能力冷卻時間（單位：秒）")]
        private float _cooldownDuration = 5f;

        /// <summary>
        /// 主動能力觸發事件。
        /// </summary>
        public event Action OnAbilityUsed;

        /// <summary>
        /// 冷卻時間變更事件（參數：剩餘冷卻秒數、總冷卻秒數），供 HUD UI 訂閱。
        /// </summary>
        public event Action<float, float> OnCooldownChanged;

        private float _remainingCooldown;

        /// <summary>
        /// 目前是否處於冷卻中。
        /// </summary>
        public bool IsOnCooldown => _remainingCooldown > 0f;

        private void Update()
        {
            // 暫停或非遊玩狀態時禁止使用能力
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            UpdateCooldown();
            HandleAbilityInput();
        }

        /// <summary>
        /// 更新冷卻計時並通知 UI。
        /// </summary>
        private void UpdateCooldown()
        {
            if (_remainingCooldown <= 0f) return;

            _remainingCooldown = Mathf.Max(0f, _remainingCooldown - Time.deltaTime);
            OnCooldownChanged?.Invoke(_remainingCooldown, _cooldownDuration);
        }

        /// <summary>
        /// 偵測 Space 空白鍵按下並觸發主動能力。
        /// </summary>
        private void HandleAbilityInput()
        {
            if (IsOnCooldown) return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            {
                UseActiveAbility();
            }
        }

        /// <summary>
        /// 執行目前選定的主動能力並進入冷卻。
        /// </summary>
        private void UseActiveAbility()
        {
            _remainingCooldown = _cooldownDuration;
            Debug.Log($"[PlayerAbilityUser] 使用主動能力：{_equippedAbilityName}（冷卻 {_cooldownDuration} 秒）");
            OnAbilityUsed?.Invoke();
            OnCooldownChanged?.Invoke(_remainingCooldown, _cooldownDuration);
        }
    }
}
