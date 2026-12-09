using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TodayIQuit.Core;

namespace TodayIQuit.UI
{
    /// <summary>
    /// 暫停畫面 UI 控制器：訂閱 GameManager 狀態變更事件，於暫停時顯示半透明暗底與紅色暫停文字。
    /// </summary>
    public class PausePanelUI : MonoBehaviour
    {
        [Header("參照綁定")]
        [SerializeField]
        [Tooltip("四周變暗的半透明遮罩 Image（若未綁定將於 Awake 自動取得自身 Image）")]
        private Image _dimOverlay;

        [SerializeField]
        [Tooltip("顯示暫停文字的 TextMeshProUGUI 元件（若未綁定將於 Awake 自動搜尋子物件）")]
        private TextMeshProUGUI _pauseText;

        private void Awake()
        {
            if (_dimOverlay == null)
            {
                _dimOverlay = GetComponent<Image>();
            }

            if (_pauseText == null)
            {
                _pauseText = GetComponentInChildren<TextMeshProUGUI>(true);
            }

            RectTransform panelRect = transform as RectTransform;
            if (panelRect != null)
            {
                panelRect.anchorMin = Vector2.zero;
                panelRect.anchorMax = Vector2.one;
                panelRect.offsetMin = Vector2.zero;
                panelRect.offsetMax = Vector2.zero;
            }

            if (_pauseText != null)
            {
                RectTransform textRect = _pauseText.rectTransform;
                textRect.anchorMin = new Vector2(0.5f, 1f);
                textRect.anchorMax = new Vector2(0.5f, 1f);
                textRect.pivot = new Vector2(0.5f, 1f);
                textRect.anchoredPosition = new Vector2(0f, -40f);
                textRect.sizeDelta = new Vector2(600f, 120f);

                _pauseText.alignment = TextAlignmentOptions.Center;
                _pauseText.fontSize = 84f;
                _pauseText.color = new Color(0.9f, 0.22f, 0.27f, 1f);
            }
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            }
        }

        private void Start()
        {
            // 確保訂閱與初始顯示狀態同步（避免 Awake 執行順序差異）
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
                HandleGameStateChanged(GameManager.Instance.CurrentState);
            }
            else
            {
                SetPauseVisible(false);
            }
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            }
        }

        /// <summary>
        /// 依據遊戲狀態顯示或隱藏暫停遮罩與文字。
        /// </summary>
        /// <param name="newState">最新遊戲狀態</param>
        private void HandleGameStateChanged(GameState newState)
        {
            SetPauseVisible(newState == GameState.Paused);
        }

        private void SetPauseVisible(bool isVisible)
        {
            if (_dimOverlay != null)
            {
                _dimOverlay.enabled = isVisible;
            }

            if (_pauseText != null)
            {
                _pauseText.gameObject.SetActive(isVisible);
            }
        }
    }
}
