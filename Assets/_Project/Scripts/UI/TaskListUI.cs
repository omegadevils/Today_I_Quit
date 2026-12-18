using System.Text;
using UnityEngine;
using TMPro;
using TodayIQuit.Gameplay;

namespace TodayIQuit.UI
{
    /// <summary>
    /// 選做任務清單 HUD UI：訂閱 TaskManager 更新並顯示本局任務進度與完成狀態。
    /// </summary>
    public class TaskListUI : MonoBehaviour
    {
        [Header("參照綁定")]
        [SerializeField]
        [Tooltip("顯示任務清單的 TextMeshProUGUI 元件（若未綁定將於 Awake 自動取得）")]
        private TextMeshProUGUI _taskListText;

        private readonly StringBuilder _builder = new StringBuilder();

        private void Awake()
        {
            if (_taskListText == null)
            {
                _taskListText = GetComponent<TextMeshProUGUI>();
            }
        }

        private void OnEnable()
        {
            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTasksUpdated += RefreshUI;
            }
        }

        private void Start()
        {
            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTasksUpdated -= RefreshUI;
                TaskManager.Instance.OnTasksUpdated += RefreshUI;
                RefreshUI();
            }
        }

        private void OnDisable()
        {
            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTasksUpdated -= RefreshUI;
            }
        }

        /// <summary>
        /// 重新繪製 HUD 任務清單文字。
        /// </summary>
        private void RefreshUI()
        {
            if (_taskListText == null || TaskManager.Instance == null) return;

            _builder.Clear();
            _builder.AppendLine("TASKS:");

            var tasks = TaskManager.Instance.ActiveTasks;
            for (int i = 0; i < tasks.Count; i++)
            {
                OptionalTaskEntry task = tasks[i];
                string mark = task.Status switch
                {
                    TaskStatus.Completed => "[V]",
                    TaskStatus.Skipped => "[-]",
                    _ => "[ ]"
                };
                _builder.AppendLine($"{mark} {task.DisplayName}");
            }

            _taskListText.text = _builder.ToString().TrimEnd();
        }
    }
}
