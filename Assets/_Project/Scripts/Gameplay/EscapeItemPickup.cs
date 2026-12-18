using UnityEngine;

namespace TodayIQuit.Gameplay
{
    /// <summary>
    /// 逃脫關鍵物品拾取元件（門禁卡／倉庫鑰匙）：互動後登錄至 ExitManager 並一次性消失。
    /// </summary>
    public class EscapeItemPickup : Interactable
    {
        [Header("逃脫物品設定")]
        [SerializeField]
        [Tooltip("此拾取物對應的逃脫物品類型（門禁卡或倉庫鑰匙）")]
        private EscapeItemType _itemType = EscapeItemType.Keycard;

        /// <summary>
        /// 執行拾取：登錄物品至 ExitManager 並透過基底類隱藏物件，防止重複拾取。
        /// </summary>
        public override void Interact(GameObject interactor)
        {
            if (!CanInteract) return;

            if (ExitManager.Instance != null)
            {
                ExitManager.Instance.CollectItem(_itemType);
            }

            base.Interact(interactor);
        }
    }
}
