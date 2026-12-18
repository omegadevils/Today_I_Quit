using System;
using System.Collections.Generic;
using UnityEngine;
using TodayIQuit.Core;

namespace TodayIQuit.Gameplay
{
    /// <summary>
    /// 額外選做任務狀態列舉。
    /// </summary>
    public enum TaskStatus
    {
        NotStarted,
        InProgress,
        Completed,
        Skipped
    }

    /// <summary>
    /// 額外選做任務類型列舉。
    /// </summary>
    public enum OptionalTaskType
    {
        FindDocument,
        CopyDocument,
        DeliverCoffee,
        TidyDesk
    }

    /// <summary>
    /// 單一選做任務的執行期資料結構。
    /// </summary>
    [Serializable]
    public class OptionalTaskEntry
    {
        [Tooltip("任務類型")]
        public OptionalTaskType TaskType;

        [Tooltip("顯示於 HUD 任務清單的名稱")]
        public string DisplayName;

        [Tooltip("完成此任務獲得的額外分數")]
        public int BonusScore = 100;

        [Tooltip("對應場景中的互動物件（選填，未指派時僅透過類型比對）")]
        public TaskInteractable TargetInteractable;

        /// <summary>
        /// 目前任務狀態。
        /// </summary>
        public TaskStatus Status { get; set; } = TaskStatus.NotStarted;
    }

    /// <summary>
    /// 額外選做任務管理器：每局隨機安排 1～2 個選做任務、追蹤狀態並計算額外分數。
    /// </summary>
    public class TaskManager : MonoBehaviour
    {
        public static TaskManager Instance { get; private set; }

        [Header("任務池與抽取設定")]
        [SerializeField]
        [Tooltip("每局最少抽取的選做任務數量")]
        private int _minTasksPerRound = 1;

        [SerializeField]
        [Tooltip("每局最多抽取的選做任務數量")]
        private int _maxTasksPerRound = 2;

        [SerializeField]
        [Tooltip("可抽取的選做任務定義池")]
        private List<OptionalTaskEntry> _taskPool = new List<OptionalTaskEntry>
        {
            new OptionalTaskEntry { TaskType = OptionalTaskType.FindDocument, DisplayName = "Find Missing File", BonusScore = 150 },
            new OptionalTaskEntry { TaskType = OptionalTaskType.TidyDesk, DisplayName = "Tidy Up Desk", BonusScore = 100 },
            new OptionalTaskEntry { TaskType = OptionalTaskType.CopyDocument, DisplayName = "Help Colleague Copy", BonusScore = 120 },
            new OptionalTaskEntry { TaskType = OptionalTaskType.DeliverCoffee, DisplayName = "Deliver Coffee", BonusScore = 150 }
        };

        /// <summary>
        /// 任務清單或狀態變更事件，供 HUD UI 訂閱更新。
        /// </summary>
        public event Action OnTasksUpdated;

        /// <summary>
        /// 本局已指派的選做任務清單。
        /// </summary>
        public IReadOnlyList<OptionalTaskEntry> ActiveTasks => _activeTasks;

        /// <summary>
        /// 本局已完成的選做任務數量。
        /// </summary>
        public int CompletedTaskCount { get; private set; }

        /// <summary>
        /// 本局累積的額外任務分數。
        /// </summary>
        public int TotalBonusScore { get; private set; }

        /// <summary>
        /// 本局選做任務是否全數完成。
        /// </summary>
        public bool AreAllTasksCompleted => _activeTasks.Count > 0 && CompletedTaskCount >= _activeTasks.Count;

        /// <summary>
        /// 玩家目前是否正在執行任務中（執行期間主管不會警戒、追擊或抓捕玩家）。
        /// </summary>
        public bool IsDoingTask { get; private set; }

        /// <summary>
        /// 任務執行狀態或訊息通知事件（參數：訊息文字）。
        /// </summary>
        public event Action<string> OnTaskStatusMessage;

        private readonly List<OptionalTaskEntry> _activeTasks = new List<OptionalTaskEntry>();
        private OptionalTaskType _currentWorkingTaskType;
        private float _workRemainingTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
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
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            }

            AutoBindSceneTaskInteractables();
            AssignRoundTasks();
        }

        private void Update()
        {
            if (!IsDoingTask) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            _workRemainingTimer -= Time.deltaTime;
            if (_workRemainingTimer <= 0f)
            {
                IsDoingTask = false;
                CompleteTask(_currentWorkingTaskType);
            }
        }

        /// <summary>
        /// 自動搜尋場景中未手動綁定的 TaskInteractable 並依 TaskType 配對至任務池。
        /// </summary>
        private void AutoBindSceneTaskInteractables()
        {
            TaskInteractable[] sceneTasks = FindObjectsByType<TaskInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < _taskPool.Count; i++)
            {
                if (_taskPool[i].TargetInteractable != null) continue;

                for (int j = 0; j < sceneTasks.Length; j++)
                {
                    if (sceneTasks[j] != null && sceneTasks[j].TaskType == _taskPool[i].TaskType)
                    {
                        _taskPool[i].TargetInteractable = sceneTasks[j];
                        break;
                    }
                }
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
        /// 每局開始時從任務池隨機抽選 1～2 個不重複選做任務。
        /// </summary>
        public void AssignRoundTasks()
        {
            _activeTasks.Clear();
            CompletedTaskCount = 0;
            TotalBonusScore = 0;

            // 先關閉所有池內目標物件，僅啟用本局抽中的任務物件
            for (int i = 0; i < _taskPool.Count; i++)
            {
                _taskPool[i].Status = TaskStatus.NotStarted;
                if (_taskPool[i].TargetInteractable != null)
                {
                    _taskPool[i].TargetInteractable.SetTaskAvailable(false);
                }
            }

            if (_taskPool.Count == 0)
            {
                OnTasksUpdated?.Invoke();
                return;
            }

            int minCount = Mathf.Clamp(_minTasksPerRound, 1, _taskPool.Count);
            int maxCount = Mathf.Clamp(_maxTasksPerRound, minCount, _taskPool.Count);
            int targetCount = UnityEngine.Random.Range(minCount, maxCount + 1);

            List<OptionalTaskEntry> candidates = new List<OptionalTaskEntry>(_taskPool);
            for (int i = 0; i < targetCount; i++)
            {
                int idx = UnityEngine.Random.Range(0, candidates.Count);
                OptionalTaskEntry chosen = candidates[idx];
                candidates.RemoveAt(idx);

                chosen.Status = TaskStatus.InProgress;
                if (chosen.TargetInteractable != null)
                {
                    chosen.TargetInteractable.SetTaskAvailable(true);
                }
                _activeTasks.Add(chosen);
            }

            Debug.Log($"[TaskManager] 本局已指派 {_activeTasks.Count} 個選做任務。");
            OnTasksUpdated?.Invoke();
        }

        /// <summary>
        /// 檢查指定任務類型是否為本局指派且尚未完成。
        /// </summary>
        public bool IsTaskActive(OptionalTaskType taskType)
        {
            for (int i = 0; i < _activeTasks.Count; i++)
            {
                if (_activeTasks[i].TaskType == taskType &&
                    (_activeTasks[i].Status == TaskStatus.NotStarted || _activeTasks[i].Status == TaskStatus.InProgress))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 開始執行指定類型的選做任務（需等待指定作業秒數後才完成，期間主管不會發現或抓捕玩家）。
        /// </summary>
        public bool StartTaskWork(OptionalTaskType taskType, float workDuration)
        {
            if (IsDoingTask || !IsTaskActive(taskType)) return false;

            if (workDuration <= 0f)
            {
                return CompleteTask(taskType);
            }

            IsDoingTask = true;
            _currentWorkingTaskType = taskType;
            _workRemainingTimer = workDuration;
            OnTaskStatusMessage?.Invoke($"Working on task ({workDuration:0.#}s)...");
            Debug.Log($"[TaskManager] 開始執行任務：{taskType}（需時 {workDuration} 秒）");
            return true;
        }

        /// <summary>
        /// 將指定類型的選做任務標記為已完成並累加額外分數。
        /// </summary>
        public bool CompleteTask(OptionalTaskType taskType)
        {
            for (int i = 0; i < _activeTasks.Count; i++)
            {
                OptionalTaskEntry task = _activeTasks[i];
                if (task.TaskType == taskType && task.Status != TaskStatus.Completed)
                {
                    task.Status = TaskStatus.Completed;
                    CompletedTaskCount++;
                    TotalBonusScore += task.BonusScore;

                    if (task.TargetInteractable != null)
                    {
                        task.TargetInteractable.SetTaskAvailable(false);
                    }

                    OnTaskStatusMessage?.Invoke($"Task Done! +{task.BonusScore}");
                    Debug.Log($"[TaskManager] 完成選做任務：{task.DisplayName}（+{task.BonusScore} 分）");
                    OnTasksUpdated?.Invoke();
                    return true;
                }
            }

            return false;
        }

        private void HandleGameStateChanged(GameState newState)
        {
            if (newState != GameState.Clear && newState != GameState.Failed) return;

            // 結算時將未完成的選做任務標記為 Skipped（已放棄）
            bool changed = false;
            for (int i = 0; i < _activeTasks.Count; i++)
            {
                if (_activeTasks[i].Status == TaskStatus.NotStarted || _activeTasks[i].Status == TaskStatus.InProgress)
                {
                    _activeTasks[i].Status = TaskStatus.Skipped;
                    changed = true;
                }
            }

            if (changed)
            {
                OnTasksUpdated?.Invoke();
            }
        }
    }
}
