using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TodayIQuit.Core
{
    /// <summary>
    /// 遊戲全局狀態列舉。
    /// </summary>
    public enum GameState
    {
        Ready,
        Playing,
        Paused,
        Clear,
        Failed
    }

    /// <summary>
    /// 遊戲管理器：負責控制全局遊戲狀態切換與 Esc / P 鍵暫停流程。
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("狀態設定")]
        [SerializeField]
        [Tooltip("進入場景時的初始遊戲狀態（MVP 測試預設為 Playing）")]
        private GameState _initialState = GameState.Playing;

        /// <summary>
        /// 遊戲狀態變更事件，供各系統與 UI 訂閱。
        /// </summary>
        public event Action<GameState> OnGameStateChanged;

        /// <summary>
        /// 取得目前的遊戲狀態。
        /// </summary>
        public GameState CurrentState { get; private set; }

        /// <summary>
        /// 取得最近一次通關或失敗的原因訊息。
        /// </summary>
        public string LastEndReason { get; private set; }

        /// <summary>
        /// 目前是否處於遊玩進行中狀態。
        /// </summary>
        public bool IsPlaying => CurrentState == GameState.Playing;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            SetState(_initialState);
        }

        private void Update()
        {
            HandlePauseInput();
        }

        /// <summary>
        /// 偵測 Esc 或 P 鍵按下以切換暫停／恢復遊戲。
        /// </summary>
        private void HandlePauseInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame)
            {
                TogglePause();
            }
        }

        /// <summary>
        /// 切換遊戲暫停與進行中狀態，並同步調整 Time.timeScale。
        /// </summary>
        public void TogglePause()
        {
            if (CurrentState == GameState.Playing)
            {
                SetState(GameState.Paused);
            }
            else if (CurrentState == GameState.Paused)
            {
                SetState(GameState.Playing);
            }
        }

        /// <summary>
        /// 觸發成功下班通關，確保僅在 Playing 狀態單次觸發並鎖定玩家與 AI 操作。
        /// </summary>
        /// <param name="reason">通關說明</param>
        public void TriggerGameClear(string reason)
        {
            if (CurrentState != GameState.Playing) return;

            LastEndReason = reason;
            Debug.Log($"[GameManager] 通關成功：{reason}");
            SetState(GameState.Clear);
        }

        /// <summary>
        /// 觸發遊戲失敗（例如被主管抓到或時間歸零），確保僅在 Playing 狀態單次觸發。
        /// </summary>
        /// <param name="reason">失敗原因說明</param>
        public void TriggerGameFailed(string reason)
        {
            if (CurrentState != GameState.Playing) return;

            LastEndReason = reason;
            Debug.Log($"[GameManager] 遊戲失敗：{reason}");
            SetState(GameState.Failed);
        }

        /// <summary>
        /// 設定遊戲狀態並觸發狀態變更事件。
        /// </summary>
        /// <param name="newState">目標遊戲狀態</param>
        public void SetState(GameState newState)
        {
            CurrentState = newState;
            Time.timeScale = newState == GameState.Paused ? 0f : 1f;
            Debug.Log($"[GameManager] 遊戲狀態切換為：{newState}");
            OnGameStateChanged?.Invoke(newState);
        }
    }
}
