using UnityEngine;
using UnityEngine.UI;
using TodayIQuit.Player;

namespace TodayIQuit.UI
{
    /// <summary>
    /// 體力條 UI 控制器：訂閱 PlayerController 的體力變更事件並更新畫面顯示。
    /// </summary>
    public class StaminaBarUI : MonoBehaviour
    {
        [Header("參照綁定")]
        [SerializeField]
        [Tooltip("玩家控制器參照（用於訂閱 OnStaminaChanged 事件）")]
        private PlayerController _playerController;

        [SerializeField]
        [Tooltip("顯示體力進度的 UI Slider 元件")]
        private Slider _staminaSlider;

        [SerializeField]
        [Tooltip("體力條填充區域的 Image 元件（選填，用於切換正常／低體力顏色）")]
        private Image _fillImage;

        [Header("外觀設定")]
        [SerializeField]
        [Tooltip("體力充足時的填充顏色")]
        private Color _normalColor = new Color(0.36f, 0.75f, 0.92f, 1f);

        [SerializeField]
        [Tooltip("體力偏低時的警示顏色")]
        private Color _lowStaminaColor = new Color(0.90f, 0.22f, 0.27f, 1f);

        [SerializeField]
        [Range(0f, 1f)]
        [Tooltip("低體力警示比例門檻（0～1）")]
        private float _lowStaminaRatio = 0.25f;

        private void Awake()
        {
            if (_playerController == null)
            {
                _playerController = FindFirstObjectByType<PlayerController>();
            }

            if (_staminaSlider == null)
            {
                _staminaSlider = GetComponent<Slider>();
            }

            if (_fillImage == null)
            {
                Transform fillTransform = transform.Find("Fill Area/Fill");
                if (fillTransform != null)
                {
                    _fillImage = fillTransform.GetComponent<Image>();
                }
            }

            if (_fillImage != null)
            {
                _fillImage.type = Image.Type.Filled;
                _fillImage.fillMethod = Image.FillMethod.Horizontal;
                _fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            }
        }

        private void OnEnable()
        {
            if (_playerController != null)
            {
                _playerController.OnStaminaChanged += HandleStaminaChanged;
            }
        }

        private void OnDisable()
        {
            if (_playerController != null)
            {
                _playerController.OnStaminaChanged -= HandleStaminaChanged;
            }
        }

        /// <summary>
        /// 接收體力變更事件並更新 Slider 數值與顏色。
        /// </summary>
        /// <param name="currentStamina">目前體力值</param>
        /// <param name="maxStamina">最大體力值</param>
        private void HandleStaminaChanged(float currentStamina, float maxStamina)
        {
            if (maxStamina <= 0f) return;

            float ratio = Mathf.Clamp01(currentStamina / maxStamina);

            if (_fillImage != null)
            {
                _fillImage.fillAmount = ratio;
                _fillImage.color = ratio <= _lowStaminaRatio ? _lowStaminaColor : _normalColor;
            }
        }
    }
}
