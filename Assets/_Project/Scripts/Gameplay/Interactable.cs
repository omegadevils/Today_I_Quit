using UnityEngine;

namespace TodayIQuit.Gameplay
{
    /// <summary>
    /// 互動物件基類：所有可透過 E 鍵互動的場景物件（門禁卡、鑰匙、文件、出口、事件物件等）皆繼承或使用此元件。
    /// </summary>
    public class Interactable : MonoBehaviour
    {
        [Header("互動基本設定")]
        [SerializeField]
        [Tooltip("靠近時顯示於 UI 的互動提示文字（例如：Interact）")]
        private string _promptText = "Interact";

        [SerializeField]
        [Tooltip("互動優先級（數值越高越優先顯示提示；同優先級則比較距離）")]
        private int _priority = 0;

        [SerializeField]
        [Tooltip("是否為一次性互動物件（拾取後自動隱藏或關閉互動）")]
        private bool _isOneTime = false;

        private bool _hasInteracted;

        /// <summary>
        /// 取得互動提示文字。
        /// </summary>
        public string PromptText => _promptText;

        /// <summary>
        /// 取得互動優先級。
        /// </summary>
        public int Priority => _priority;

        /// <summary>
        /// 目前是否可進行互動。
        /// </summary>
        public virtual bool CanInteract => !_isOneTime || !_hasInteracted;

        /// <summary>
        /// 執行互動邏輯（子類別可覆寫此方法實作具體行為）。
        /// </summary>
        /// <param name="interactor">發起互動的物件（通常為 Player）</param>
        public virtual void Interact(GameObject interactor)
        {
            if (!CanInteract) return;

            _hasInteracted = true;
            Debug.Log($"[Interactable] {interactor.name} 與 {gameObject.name} 互動：{_promptText}");

            if (_isOneTime)
            {
                // 一次性物件互動後隱藏，避免重複拾取
                gameObject.SetActive(false);
            }
        }
    }
}
