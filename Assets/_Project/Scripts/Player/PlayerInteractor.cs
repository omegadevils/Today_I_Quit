using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TodayIQuit.Core;
using TodayIQuit.Gameplay;

namespace TodayIQuit.Player
{
    /// <summary>
    /// 玩家互動偵測器：負責偵測範圍內的可互動物件、篩選最高優先級／最近目標，並處理 E 鍵互動。
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        /// <summary>
        /// 當前可互動目標變更事件（參數為目標 Interactable，若無目標則為 null），供 UI 顯示／隱藏提示。
        /// </summary>
        public event Action<Interactable> OnTargetChanged;

        private readonly List<Interactable> _nearbyInteractables = new List<Interactable>();
        private Interactable _currentTarget;

        private void Update()
        {
            // 暫停或非遊玩狀態時禁止互動
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            UpdateBestTarget();
            HandleInteractInput();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            Interactable interactable = other.GetComponent<Interactable>();
            if (interactable != null && !_nearbyInteractables.Contains(interactable))
            {
                _nearbyInteractables.Add(interactable);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            Interactable interactable = other.GetComponent<Interactable>();
            if (interactable != null)
            {
                _nearbyInteractables.Remove(interactable);
            }
        }

        /// <summary>
        /// 清除無效物件並選出優先級最高（同優先級則距離最近）的唯一互動目標。
        /// </summary>
        private void UpdateBestTarget()
        {
            Interactable bestTarget = null;
            int bestPriority = int.MinValue;
            float bestSqrDistance = float.MaxValue;
            Vector2 playerPos = transform.position;

            for (int i = _nearbyInteractables.Count - 1; i >= 0; i--)
            {
                Interactable item = _nearbyInteractables[i];
                if (item == null || !item.gameObject.activeInHierarchy || !item.CanInteract)
                {
                    _nearbyInteractables.RemoveAt(i);
                    continue;
                }

                float sqrDist = ((Vector2)item.transform.position - playerPos).sqrMagnitude;

                // 優先比較 Priority，相同時再比較距離平方（避免開根號）
                if (item.Priority > bestPriority ||
                    (item.Priority == bestPriority && sqrDist < bestSqrDistance))
                {
                    bestTarget = item;
                    bestPriority = item.Priority;
                    bestSqrDistance = sqrDist;
                }
            }

            if (bestTarget != _currentTarget)
            {
                _currentTarget = bestTarget;
                OnTargetChanged?.Invoke(_currentTarget);
            }
        }

        /// <summary>
        /// 偵測 E 鍵按下並對當前目標執行互動。
        /// </summary>
        private void HandleInteractInput()
        {
            if (_currentTarget == null) return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
            {
                _currentTarget.Interact(gameObject);
            }
        }
    }
}
