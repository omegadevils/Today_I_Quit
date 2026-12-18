using UnityEngine;

namespace TodayIQuit.Gameplay
{
    /// <summary>
    /// 出口門互動元件（正門／後門）：檢查是否持有對應逃脫物品並執行逃脫判定。
    /// </summary>
    public class ExitDoor : Interactable
    {
        [Header("出口條件設定")]
        [SerializeField]
        [Tooltip("開啟此出口所需的逃脫物品（正門＝Keycard，後門＝WarehouseKey）")]
        private EscapeItemType _requiredItem = EscapeItemType.Keycard;

        [SerializeField]
        [Tooltip("缺少必要物品時顯示於畫面的提示訊息")]
        private string _missingItemHint = "Need Keycard!";

        /// <summary>
        /// 執行出口互動：由 ExitManager 檢查條件並決定通關或顯示提示。
        /// </summary>
        public override void Interact(GameObject interactor)
        {
            if (!CanInteract) return;

            if (ExitManager.Instance != null)
            {
                ExitManager.Instance.TryEscape(_requiredItem, gameObject.name, _missingItemHint);
            }
        }
    }
}
