using UnityEngine;

namespace TodayIQuit.Gameplay
{
    /// <summary>
    /// 印表機卡紙事件物件：當局抽中「印表機卡紙」事件時啟用，玩家按 E 互動一次即可解除。
    /// </summary>
    public class PrinterJamInteractable : Interactable
    {
        /// <summary>
        /// 目前印表機是否處於卡紙待解除狀態。
        /// </summary>
        public bool IsJammed { get; private set; }

        /// <summary>
        /// 僅在卡紙狀態時允許互動。
        /// </summary>
        public override bool CanInteract => IsJammed;

        /// <summary>
        /// 啟動印表機卡紙狀態。
        /// </summary>
        public void ActivateJam()
        {
            IsJammed = true;
        }

        /// <summary>
        /// 玩家按 E 互動一次後解除卡紙並通報 EventManager。
        /// </summary>
        public override void Interact(GameObject interactor)
        {
            if (!CanInteract) return;

            IsJammed = false;
            Debug.Log("[PrinterJamInteractable] 印表機卡紙已解除！");

            if (EventManager.Instance != null)
            {
                EventManager.Instance.NotifyPrinterJamCleared();
            }
        }
    }
}
