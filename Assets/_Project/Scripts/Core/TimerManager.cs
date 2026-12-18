using System;
using UnityEngine;

namespace TodayIQuit.Core
{
    /// <summary>
    /// 計時管理器：負責單局倒數計時、暫停／結束時停止倒數，以及超時觸發被迫加班失敗結算。
    /// </summary>
    public class TimerManager : MonoBehaviour
    {
        [Header("時間設定")]
        [SerializeField]
        [Tooltip("單局總倒數時間（單位：秒，預設 360 秒＝6 分鐘）")]
        private float _roundDurationSeconds = 360f;

        /// <summary>
        /// 剩餘時間變更事件（參數：剩餘秒數），供 HUD UI 訂閱更新顯示。
        /// </summary>
        public event Action<float> OnTimeChanged;

        /// <summary>
        /// 取得目前剩餘秒數。
        /// </summary>
        public float RemainingSeconds { get; private set; }

        private bool _hasTimedOut;

        private void Awake()
        {
            ResetTimer();
        }

        private void Start()
        {
            // 於 Start 再廣播一次初始時間，確保晚於 Awake 訂閱的 UI 能正確同步
            OnTimeChanged?.Invoke(RemainingSeconds);
        }

        private void Update()
        {
            // 僅在遊戲進行中（Playing）才持續倒數；暫停、通關或失敗時自動停止
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            if (_hasTimedOut) return;

            RemainingSeconds = Mathf.Max(0f, RemainingSeconds - Time.deltaTime);
            OnTimeChanged?.Invoke(RemainingSeconds);

            if (RemainingSeconds <= 0f)
            {
                _hasTimedOut = true;
                Debug.Log("[TimerManager] 倒數歸零！觸發被迫加班失敗結算。");

                if (GameManager.Instance != null)
                {
                    GameManager.Instance.TriggerGameFailed("OVERTIME! FAILED!");
                }
            }
        }

        /// <summary>
        /// 重設倒數計時器與超時狀態（用於重新開始新的一局）。
        /// </summary>
        public void ResetTimer()
        {
            RemainingSeconds = Mathf.Max(0f, _roundDurationSeconds);
            _hasTimedOut = false;
            OnTimeChanged?.Invoke(RemainingSeconds);
        }
    }
}
