using System;
using UnityEngine;
using TodayIQuit.AI;

namespace TodayIQuit.Gameplay
{
    /// <summary>
    /// 初版三種隨機事件類型列舉。
    /// </summary>
    public enum RandomEventType
    {
        PrinterJam,
        TempMeeting,
        CoffeeSpill
    }

    /// <summary>
    /// 隨機事件管理器：每局隨機抽取 1 個不重複事件並執行防鎖死檢查。
    /// </summary>
    public class EventManager : MonoBehaviour
    {
        public static EventManager Instance { get; private set; }

        [Header("事件物件參照")]
        [SerializeField]
        [Tooltip("印表機卡紙互動物件參照")]
        private PrinterJamInteractable _printerJamObject;

        [SerializeField]
        [Tooltip("茶水間打翻咖啡減速區域物件參照")]
        private CoffeeSpillZone _coffeeSpillZone;

        [SerializeField]
        [Tooltip("主管 AI 參照（用於臨時會議事件）")]
        private BossAI _bossAI;

        [Header("臨時會議事件設定")]
        [SerializeField]
        [Tooltip("臨時會議時主管前往的會議室座標")]
        private Vector2 _meetingRoomPosition = new Vector2(-3f, -1.5f);

        [SerializeField]
        [Tooltip("臨時會議事件持續時間（單位：秒）")]
        private float _tempMeetingDuration = 12f;

        /// <summary>
        /// 隨機事件觸發或解除通知事件，供狀態提示 UI 訂閱。
        /// </summary>
        public event Action<string> OnEventMessage;

        /// <summary>
        /// 本局抽中的隨機事件類型。
        /// </summary>
        public RandomEventType CurrentEvent { get; private set; }

        private bool _hasDrawnThisRound;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (_bossAI == null)
            {
                _bossAI = FindFirstObjectByType<BossAI>();
            }
        }

        private void Start()
        {
            DrawAndTriggerRoundEvent();
        }

        /// <summary>
        /// 每局抽取 1 個隨機事件並確保不造成逃脫路線鎖死。
        /// </summary>
        public void DrawAndTriggerRoundEvent()
        {
            if (_hasDrawnThisRound) return;
            _hasDrawnThisRound = true;

            // 預設先關閉打翻咖啡區域，僅於抽中該事件時啟用
            if (_coffeeSpillZone != null)
            {
                _coffeeSpillZone.gameObject.SetActive(false);
            }

            int eventIndex = UnityEngine.Random.Range(0, 3);
            CurrentEvent = (RandomEventType)eventIndex;

            switch (CurrentEvent)
            {
                case RandomEventType.PrinterJam:
                    if (_printerJamObject != null)
                    {
                        _printerJamObject.ActivateJam();
                    }
                    TriggerEventNotice("EVENT: Printer Jamming!");
                    break;

                case RandomEventType.TempMeeting:
                    if (_bossAI != null)
                    {
                        _bossAI.OverrideTemporaryPatrolTarget(_meetingRoomPosition, _tempMeetingDuration);
                    }
                    TriggerEventNotice("EVENT: Temp Meeting!");
                    break;

                case RandomEventType.CoffeeSpill:
                    if (_coffeeSpillZone != null)
                    {
                        _coffeeSpillZone.gameObject.SetActive(true);
                    }
                    TriggerEventNotice("EVENT: Coffee Spill!");
                    break;
            }

            // 防鎖死驗證：確認事件不會阻斷當局逃脫路線
            if (ExitManager.Instance != null)
            {
                ExitManager.Instance.ValidateAtLeastOneRoute();
            }
        }

        /// <summary>
        /// 由 PrinterJamInteractable 呼叫，通知印表機卡紙已解除。
        /// </summary>
        public void NotifyPrinterJamCleared()
        {
            TriggerEventNotice("Printer Fixed!");
        }

        private void TriggerEventNotice(string message)
        {
            Debug.Log($"[EventManager] {message}");
            OnEventMessage?.Invoke(message);
        }
    }
}
