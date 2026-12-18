using UnityEngine;
using TMPro;
using TodayIQuit.Core;

namespace TodayIQuit.UI
{
    /// <summary>
    /// 倒數計時 UI 控制器：訂閱 TimerManager 的時間變更事件並以 MM:SS 格式顯示於 HUD。
    /// </summary>
    public class TimerUI : MonoBehaviour
    {
        [Header("參照綁定")]
        [SerializeField]
        [Tooltip("計時管理器參照（若未綁定將於 Awake 自動搜尋）")]
        private TimerManager _timerManager;

        [SerializeField]
        [Tooltip("顯示剩餘時間的 TextMeshProUGUI 元件（若未綁定將於 Awake 自動取得）")]
        private TextMeshProUGUI _timerText;

        [Header("警示外觀設定")]
        [SerializeField]
        [Tooltip("剩餘時間低於此秒數時切換為警示顏色")]
        private float _warningThresholdSeconds = 60f;

        [SerializeField]
        [Tooltip("一般倒數文字顏色")]
        private Color _normalColor = Color.white;

        [SerializeField]
        [Tooltip("低時間警示文字顏色")]
        private Color _warningColor = new Color(0.90f, 0.22f, 0.27f, 1f);

        private void Awake()
        {
            if (_timerManager == null)
            {
                _timerManager = FindFirstObjectByType<TimerManager>();
            }

            if (_timerText == null)
            {
                _timerText = GetComponent<TextMeshProUGUI>();
            }
        }

        private void OnEnable()
        {
            if (_timerManager != null)
            {
                _timerManager.OnTimeChanged += HandleTimeChanged;
            }
        }

        private void OnDisable()
        {
            if (_timerManager != null)
            {
                _timerManager.OnTimeChanged -= HandleTimeChanged;
            }
        }

        /// <summary>
        /// 接收剩餘秒數並更新 MM:SS 格式文字與警示顏色。
        /// </summary>
        /// <param name="remainingSeconds">剩餘秒數</param>
        private void HandleTimeChanged(float remainingSeconds)
        {
            if (_timerText == null) return;

            int totalSeconds = Mathf.CeilToInt(remainingSeconds);
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;

            _timerText.text = $"{minutes:00}:{seconds:00}";
            _timerText.color = remainingSeconds <= _warningThresholdSeconds ? _warningColor : _normalColor;
        }
    }
}
