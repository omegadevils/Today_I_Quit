using System;
using System.Collections.Generic;
using UnityEngine;
using TodayIQuit.Core;

namespace TodayIQuit.Gameplay
{
    /// <summary>
    /// 逃脫所需關鍵物品類型列舉。
    /// </summary>
    public enum EscapeItemType
    {
        Keycard,
        WarehouseKey
    }

    /// <summary>
    /// 出口與逃脫管理器：管理門禁卡／倉庫鑰匙持有狀態、正門／後門逃脫判定與防鎖死路線檢查。
    /// </summary>
    public class ExitManager : MonoBehaviour
    {
        public static ExitManager Instance { get; private set; }

        [Header("防鎖死路線檢查（選填）")]
        [SerializeField]
        [Tooltip("正門物件參照")]
        private ExitDoor _frontDoor;

        [SerializeField]
        [Tooltip("後門物件參照")]
        private ExitDoor _backDoor;

        [SerializeField]
        [Tooltip("門禁卡拾取物件參照")]
        private EscapeItemPickup _keycardPickup;

        [SerializeField]
        [Tooltip("倉庫鑰匙拾取物件參照")]
        private EscapeItemPickup _warehouseKeyPickup;

        [Header("隨機路線與隨機位置設定")]
        [SerializeField]
        [Tooltip("是否在每局開始時隨機決定啟用的逃脫路線（保證至少一條可行）")]
        private bool _randomizeActiveRoutes = true;

        [SerializeField]
        [Tooltip("是否在每局開始時隨機分配逃脫物品（門禁卡／倉庫鑰匙）的出現位置")]
        private bool _randomizeItemPositions = true;

        [SerializeField]
        [Tooltip("自訂逃脫物品隨機生成點清單（若留空則使用下方預設安全座標）")]
        private List<Transform> _itemSpawnPoints = new List<Transform>();

        [SerializeField]
        [Tooltip("未設定生成點 Transform 時使用的備用安全座標清單")]
        private Vector2[] _fallbackSpawnPositions = new Vector2[]
        {
            new Vector2(10f, 7.2f),
            new Vector2(10f, 3.5f),
            new Vector2(-10.5f, 5f),
            new Vector2(-8.5f, 6f),
            new Vector2(11.5f, -5.5f),
            new Vector2(5.5f, -6.5f),
            new Vector2(-12f, -3.5f),
            new Vector2(-1.5f, 1.5f)
        };

        /// <summary>
        /// 拾取逃脫物品事件，供任務或狀態提示 UI 訂閱。
        /// </summary>
        public event Action<EscapeItemType> OnItemCollected;

        /// <summary>
        /// 缺少必要物品導致無法逃脫時的提示事件。
        /// </summary>
        public event Action<string> OnEscapeBlocked;

        private readonly HashSet<EscapeItemType> _collectedItems = new HashSet<EscapeItemType>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            SetupRoundEscapeRoutes();
            ValidateAtLeastOneRoute();
        }

        /// <summary>
        /// 每局開始時隨機決定可用逃脫路線與物品出現位置，並保證至少有一條完整可通關的逃脫路線。
        /// </summary>
        public void SetupRoundEscapeRoutes()
        {
            bool hasFrontRoute = _frontDoor != null && _keycardPickup != null;
            bool hasBackRoute = _backDoor != null && _warehouseKeyPickup != null;

            bool enableFront = hasFrontRoute;
            bool enableBack = hasBackRoute;

            if (_randomizeActiveRoutes && hasFrontRoute && hasBackRoute)
            {
                // 0 = 僅正門路線、1 = 僅後門路線、2 = 雙路線皆開放（保證至少一條可行）
                int mode = UnityEngine.Random.Range(0, 3);
                enableFront = mode == 0 || mode == 2;
                enableBack = mode == 1 || mode == 2;
            }

            if (_frontDoor != null) _frontDoor.gameObject.SetActive(enableFront);
            if (_keycardPickup != null) _keycardPickup.gameObject.SetActive(enableFront);

            if (_backDoor != null) _backDoor.gameObject.SetActive(enableBack);
            if (_warehouseKeyPickup != null) _warehouseKeyPickup.gameObject.SetActive(enableBack);

            if (_randomizeItemPositions)
            {
                AssignRandomItemPositions(enableFront, enableBack);
            }

            Debug.Log($"[ExitManager] 本局逃脫路線設定完成：正門={enableFront}，後門={enableBack}");
        }

        /// <summary>
        /// 為本局啟用的逃脫物品隨機分配不重複的出現位置。
        /// </summary>
        private void AssignRandomItemPositions(bool enableFront, bool enableBack)
        {
            List<Vector2> availablePositions = new List<Vector2>();

            for (int i = 0; i < _itemSpawnPoints.Count; i++)
            {
                if (_itemSpawnPoints[i] != null)
                {
                    availablePositions.Add(_itemSpawnPoints[i].position);
                }
            }

            if (availablePositions.Count == 0 && _fallbackSpawnPositions != null)
            {
                availablePositions.AddRange(_fallbackSpawnPositions);
            }

            if (availablePositions.Count == 0) return;

            if (enableFront && _keycardPickup != null)
            {
                int idx = UnityEngine.Random.Range(0, availablePositions.Count);
                _keycardPickup.transform.position = availablePositions[idx];
                if (availablePositions.Count > 1) availablePositions.RemoveAt(idx);
            }

            if (enableBack && _warehouseKeyPickup != null)
            {
                int idx = UnityEngine.Random.Range(0, availablePositions.Count);
                _warehouseKeyPickup.transform.position = availablePositions[idx];
            }
        }

        /// <summary>
        /// 記錄玩家取得指定的逃脫物品。
        /// </summary>
        public void CollectItem(EscapeItemType itemType)
        {
            if (_collectedItems.Add(itemType))
            {
                Debug.Log($"[ExitManager] 已取得逃脫物品：{itemType}");
                OnItemCollected?.Invoke(itemType);
            }
        }

        /// <summary>
        /// 檢查玩家是否已持有指定的逃脫物品。
        /// </summary>
        public bool HasItem(EscapeItemType itemType)
        {
            return _collectedItems.Contains(itemType);
        }

        /// <summary>
        /// 嘗試使用指定出口逃脫；若持有對應物品則觸發通關，否則發送缺少物品提示。
        /// </summary>
        public bool TryEscape(EscapeItemType requiredItem, string doorName, string missingHint)
        {
            if (HasItem(requiredItem))
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.TriggerGameClear($"透過 {doorName} 成功下班！");
                }
                return true;
            }

            Debug.Log($"[ExitManager] 無法從 {doorName} 逃脫：{missingHint}");
            OnEscapeBlocked?.Invoke(missingHint);
            return false;
        }

        /// <summary>
        /// 防鎖死檢查：確認當局至少存在一條「出口與對應物品皆可用」的逃脫路線。
        /// </summary>
        public bool ValidateAtLeastOneRoute()
        {
            bool frontValid = _frontDoor != null && _frontDoor.gameObject.activeInHierarchy &&
                              _keycardPickup != null && _keycardPickup.gameObject.activeInHierarchy;

            bool backValid = _backDoor != null && _backDoor.gameObject.activeInHierarchy &&
                             _warehouseKeyPickup != null && _warehouseKeyPickup.gameObject.activeInHierarchy;

            if (!frontValid && !backValid && (_frontDoor != null || _backDoor != null))
            {
                Debug.LogWarning("[ExitManager] 警告：未偵測到完整可用的逃脫路線，請檢查正門/後門與對應鑰匙配置！");
                return false;
            }

            return true;
        }

        /// <summary>
        /// 重設本局持有的逃脫物品狀態（用於重新開始新的一局）。
        /// </summary>
        public void ResetInventory()
        {
            _collectedItems.Clear();
        }
    }
}
