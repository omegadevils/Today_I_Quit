using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TodayIQuit.Gameplay;
using TodayIQuit.Player;

namespace TodayIQuit.UI
{
    /// <summary>
    /// 互動提示 UI 控制器：訂閱 PlayerInteractor 的目標變更事件，於畫面顯示或隱藏 [E] 互動提示。
    /// </summary>
    public class InteractionPromptUI : MonoBehaviour
    {
        [Header("參照綁定")]
        [SerializeField]
        [Tooltip("玩家互動偵測器參照（若未綁定將於 Awake 自動搜尋）")]
        private PlayerInteractor _playerInteractor;

        [SerializeField]
        [Tooltip("提示面板根物件（用於顯示／隱藏）")]
        private GameObject _promptRoot;

        [SerializeField]
        [Tooltip("顯示互動文字的 TextMeshProUGUI 元件")]
        private TextMeshProUGUI _promptText;

        [Header("跟隨玩家設定")]
        [SerializeField]
        [Tooltip("提示框相對於玩家螢幕座標的偏移量（預設右上方）")]
        private Vector2 _screenOffset = new Vector2(55f, 55f);

        private Camera _mainCamera;
        private Transform _playerTransform;
        private Image _backgroundImage;
        private bool _isVisible;

        private void Awake()
        {
            _mainCamera = Camera.main;
            _backgroundImage = GetComponent<Image>();

            if (_playerInteractor == null)
            {
                _playerInteractor = FindFirstObjectByType<PlayerInteractor>();
            }

            if (_playerInteractor != null)
            {
                _playerTransform = _playerInteractor.transform;
            }

            if (_promptRoot == null)
            {
                _promptRoot = gameObject;
            }

            if (_promptText == null)
            {
                _promptText = GetComponentInChildren<TextMeshProUGUI>(true);
            }

            // 注意：若 _promptRoot 就是自身，不能直接 SetActive(false)，否則會停用自身腳本導致無法接收事件；
            // 改為僅隱藏子物件或保持自身啟用、透過 _promptText 顯示控制，或將 _promptRoot 設為子物件
            if (_promptRoot != null && _promptRoot != gameObject)
            {
                _promptRoot.SetActive(false);
            }
            else
            {
                if (_backgroundImage != null) _backgroundImage.enabled = false;
                if (_promptText != null) _promptText.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (_playerInteractor != null)
            {
                _playerInteractor.OnTargetChanged += HandleTargetChanged;
            }
        }

        private void OnDisable()
        {
            if (_playerInteractor != null)
            {
                _playerInteractor.OnTargetChanged -= HandleTargetChanged;
            }
        }

        private void LateUpdate()
        {
            if (!_isVisible || _playerTransform == null || _mainCamera == null) return;

            Vector3 screenPos = _mainCamera.WorldToScreenPoint(_playerTransform.position);
            transform.position = new Vector3(screenPos.x + _screenOffset.x, screenPos.y + _screenOffset.y, 0f);
        }

        /// <summary>
        /// 根據當前可互動目標更新提示面板的顯示狀態與文字內容。
        /// </summary>
        /// <param name="target">當前可互動目標，無目標時為 null</param>
        private void HandleTargetChanged(Interactable target)
        {
            _isVisible = target != null;

            if (_promptRoot != null && _promptRoot != gameObject)
            {
                _promptRoot.SetActive(_isVisible);
            }
            else if (_backgroundImage != null)
            {
                _backgroundImage.enabled = _isVisible;
            }

            if (_promptText != null)
            {
                _promptText.gameObject.SetActive(_isVisible);
                if (_isVisible)
                {
                    _promptText.text = $"[E] {target.PromptText}";
                }
            }
        }
    }
}
