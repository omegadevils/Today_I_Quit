using UnityEngine;

namespace TodayIQuit.Gameplay
{
    /// <summary>
    /// 額外選做任務互動物件：僅當該任務於本局被抽中且尚未完成時可透過 E 鍵互動完成。
    /// </summary>
    public class TaskInteractable : Interactable
    {
        [Header("任務設定")]
        [SerializeField]
        [Tooltip("此互動物件對應的選做任務類型")]
        private OptionalTaskType _taskType = OptionalTaskType.FindDocument;

        [SerializeField]
        [Tooltip("執行此任務所需的時間（單位：秒，執行期間主管不會抓捕或追擊）")]
        private float _workDuration = 2f;

        private bool _isAvailable = true;

        /// <summary>
        /// 取得此互動物件對應的任務類型。
        /// </summary>
        public OptionalTaskType TaskType => _taskType;

        /// <summary>
        /// 僅在該任務已被本局指派、尚未完成且目前未正在執行其他任務時允許互動。
        /// </summary>
        public override bool CanInteract
        {
            get
            {
                if (!_isAvailable) return false;
                if (TaskManager.Instance == null) return base.CanInteract;
                return !TaskManager.Instance.IsDoingTask && TaskManager.Instance.IsTaskActive(_taskType);
            }
        }

        /// <summary>
        /// 由 TaskManager 控制本局是否啟用此任務物件。
        /// </summary>
        public void SetTaskAvailable(bool available)
        {
            _isAvailable = available;
            gameObject.SetActive(available);
        }

        /// <summary>
        /// 執行任務互動：通報 TaskManager 開始作業，完成後依基底設定隱藏或關閉互動。
        /// </summary>
        public override void Interact(GameObject interactor)
        {
            if (!CanInteract) return;

            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.StartTaskWork(_taskType, _workDuration);
                return;
            }

            base.Interact(interactor);
        }
    }
}
