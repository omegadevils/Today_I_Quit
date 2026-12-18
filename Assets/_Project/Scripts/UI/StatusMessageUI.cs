using UnityEngine;
using TMPro;
using TodayIQuit.Core;
using TodayIQuit.Gameplay;

namespace TodayIQuit.UI
{
    /// <summary>
    /// 狀態提示訊息 UI：顯示缺少逃脫物品、拾取物品或通關／失敗結果等短暫通知。
    /// </summary>
    public class StatusMessageUI : MonoBehaviour
    {
        [Header("參照綁定")]
        [SerializeField]
        [Tooltip("顯示提示訊息的 TextMeshProUGUI 元件（若未綁定將於 Awake 自動取得）")]
        private TextMeshProUGUI _messageText;

        [Header("顯示設定")]
        [SerializeField]
        [Tooltip("一般提示訊息停留時間（單位：秒）")]
        private float _displayDuration = 2.5f;

        private float _hideTimer;

        private void Awake()
        {
            if (_messageText == null)
            {
                _messageText = GetComponent<TextMeshProUGUI>();
            }

            if (_messageText != null)
            {
                _messageText.enabled = false;
            }
        }

        private void OnEnable()
        {
            if (ExitManager.Instance != null)
            {
                ExitManager.Instance.OnItemCollected += HandleItemCollected;
                ExitManager.Instance.OnEscapeBlocked += HandleEscapeBlocked;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            }

            if (EventManager.Instance != null)
            {
                EventManager.Instance.OnEventMessage += HandleEventMessage;
            }

            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTaskStatusMessage += HandleTaskStatusMessage;
            }
        }

        private void Start()
        {
            // 確保在 Awake 順序晚於本地時仍能正確完成訂閱
            if (ExitManager.Instance != null)
            {
                ExitManager.Instance.OnItemCollected -= HandleItemCollected;
                ExitManager.Instance.OnEscapeBlocked -= HandleEscapeBlocked;
                ExitManager.Instance.OnItemCollected += HandleItemCollected;
                ExitManager.Instance.OnEscapeBlocked += HandleEscapeBlocked;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            }

            if (EventManager.Instance != null)
            {
                EventManager.Instance.OnEventMessage -= HandleEventMessage;
                EventManager.Instance.OnEventMessage += HandleEventMessage;
            }

            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTaskStatusMessage -= HandleTaskStatusMessage;
                TaskManager.Instance.OnTaskStatusMessage += HandleTaskStatusMessage;
            }
        }

        private void OnDisable()
        {
            if (ExitManager.Instance != null)
            {
                ExitManager.Instance.OnItemCollected -= HandleItemCollected;
                ExitManager.Instance.OnEscapeBlocked -= HandleEscapeBlocked;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            }

            if (EventManager.Instance != null)
            {
                EventManager.Instance.OnEventMessage -= HandleEventMessage;
            }

            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTaskStatusMessage -= HandleTaskStatusMessage;
            }
        }

        private void Update()
        {
            if (_hideTimer <= 0f) return;

            _hideTimer -= Time.unscaledDeltaTime;
            if (_hideTimer <= 0f && _messageText != null)
            {
                _messageText.enabled = false;
            }
        }

        private void HandleItemCollected(EscapeItemType itemType)
        {
            ShowMessage($"Got {itemType}!", new Color(1f, 0.84f, 0.2f, 1f), _displayDuration);
        }

        private void HandleEscapeBlocked(string hint)
        {
            ShowMessage(hint, new Color(0.95f, 0.45f, 0.35f, 1f), _displayDuration);
        }

        private void HandleEventMessage(string message)
        {
            ShowMessage(message, new Color(0.45f, 0.85f, 1f, 1f), _displayDuration);
        }

        private void HandleTaskStatusMessage(string message)
        {
            ShowMessage(message, new Color(0.45f, 0.95f, 0.60f, 1f), _displayDuration);
        }

        private void HandleGameStateChanged(GameState newState)
        {
            if (newState == GameState.Clear)
            {
                ShowMessage("ESCAPED! YOU QUIT!", new Color(0.30f, 0.85f, 0.45f, 1f), 999f);
            }
            else if (newState == GameState.Failed)
            {
                string failText = (GameManager.Instance != null && !string.IsNullOrEmpty(GameManager.Instance.LastEndReason))
                    ? GameManager.Instance.LastEndReason
                    : "FAILED!";
                ShowMessage(failText, new Color(0.90f, 0.22f, 0.27f, 1f), 999f);
            }
        }

        private void ShowMessage(string text, Color color, float duration)
        {
            if (_messageText == null) return;

            _messageText.text = text;
            _messageText.color = color;
            _messageText.enabled = true;
            _hideTimer = duration;
        }
    }
}
