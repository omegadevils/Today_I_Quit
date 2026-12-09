using System;
using System.Collections.Generic;
using UnityEngine;
using TodayIQuit.Core;

namespace TodayIQuit.AI
{
    /// <summary>
    /// 主管 AI 四狀態列舉。
    /// </summary>
    public enum BossState
    {
        Patrol,
        Alert,
        Chase,
        Return
    }

    /// <summary>
    /// 主管 AI 控制器：實作 Patrol、Alert、Chase、Return 四狀態有限狀態機（FSM）。
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class BossAI : MonoBehaviour
    {
        [Header("巡邏設定")]
        [SerializeField]
        [Tooltip("巡邏點清單（若留空將於 Awake 自動讀取子物件 PatrolPoints）")]
        private List<Transform> _patrolPoints = new List<Transform>();

        [SerializeField]
        [Tooltip("巡邏移動速度（單位：公尺/秒）")]
        private float _patrolSpeed = 2.5f;

        [SerializeField]
        [Tooltip("抵達巡邏點後的停留時間（單位：秒）")]
        private float _patrolWaitTime = 1.2f;

        [SerializeField]
        [Tooltip("判定抵達目標點的距離門檻（單位：公尺）")]
        private float _arrivalThreshold = 0.2f;

        [Header("警戒與追逐設定")]
        [SerializeField]
        [Tooltip("發現玩家時原地警戒停頓時間（單位：秒）")]
        private float _alertDuration = 0.6f;

        [SerializeField]
        [Tooltip("追逐玩家時的移動速度（單位：公尺/秒）")]
        private float _chaseSpeed = 4.5f;

        [SerializeField]
        [Tooltip("主管偵測玩家的視線距離（單位：公尺）")]
        private float _detectionRange = 6f;

        [SerializeField]
        [Tooltip("玩家離開視線後持續追逐的寬限時間（單位：秒）")]
        private float _loseSightDuration = 2.5f;

        [Header("參照綁定")]
        [SerializeField]
        [Tooltip("玩家 Transform 參照（若留空將於 Awake 自動搜尋 Player）")]
        private Transform _playerTransform;

        [SerializeField]
        [Tooltip("警戒狀態顯示的感嘆號提示物件（選填）")]
        private GameObject _alertIndicator;

        /// <summary>
        /// 主管狀態變更事件，供 UI 或音效系統訂閱。
        /// </summary>
        public event Action<BossState> OnStateChanged;

        /// <summary>
        /// 取得目前主管 AI 狀態。
        /// </summary>
        public BossState CurrentState { get; private set; } = BossState.Patrol;

        private Rigidbody2D _rb;
        private int _currentPatrolIndex;
        private float _stateTimer;
        private float _loseSightTimer;
        private Vector2 _lastKnownPlayerPos;
        private bool _hasReachedLastKnownPos;
        private Vector2 _lastStuckCheckPos;
        private float _stuckTimer;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();

            if (_playerTransform == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null)
                {
                    _playerTransform = playerObj.transform;
                }
            }

            if (_patrolPoints.Count == 0)
            {
                Transform patrolRoot = transform.Find("PatrolPoints");
                if (patrolRoot != null)
                {
                    // 將巡邏點根物件解除父子關係，避免巡邏點跟著主管一起移動
                    patrolRoot.SetParent(null);
                    foreach (Transform child in patrolRoot)
                    {
                        _patrolPoints.Add(child);
                    }
                }
            }

            if (_alertIndicator != null)
            {
                _alertIndicator.SetActive(false);
            }
        }

        private void Update()
        {
            // 遊戲暫停或非遊玩狀態時停止主管 AI 運作
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            UpdateStateLogic();
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            UpdateMovement();
        }

        /// <summary>
        /// 更新四狀態 FSM 的狀態轉換邏輯。
        /// </summary>
        private void UpdateStateLogic()
        {
            bool canSeePlayer = CanDetectPlayer();

            switch (CurrentState)
            {
                case BossState.Patrol:
                    if (canSeePlayer)
                    {
                        _lastKnownPlayerPos = _playerTransform.position;
                        ChangeState(BossState.Alert);
                    }
                    break;

                case BossState.Alert:
                    _stateTimer -= Time.deltaTime;
                    if (_stateTimer <= 0f)
                    {
                        ChangeState(BossState.Chase);
                    }
                    break;

                case BossState.Chase:
                    if (canSeePlayer)
                    {
                        _lastKnownPlayerPos = _playerTransform.position;
                        _loseSightTimer = 0f;
                    }
                    else
                    {
                        _loseSightTimer += Time.deltaTime;
                        if (_loseSightTimer >= _loseSightDuration)
                        {
                            _hasReachedLastKnownPos = false;
                            ChangeState(BossState.Return);
                        }
                    }
                    break;

                case BossState.Return:
                    if (canSeePlayer)
                    {
                        _lastKnownPlayerPos = _playerTransform.position;
                        ChangeState(BossState.Alert);
                    }
                    break;
            }
        }

        /// <summary>
        /// 依當前狀態執行物理移動。
        /// </summary>
        private void UpdateMovement()
        {
            switch (CurrentState)
            {
                case BossState.Patrol:
                    MovePatrol();
                    break;

                case BossState.Alert:
                    // 警戒狀態原地停頓，不移動
                    break;

                case BossState.Chase:
                    if (_playerTransform != null)
                    {
                        MoveTowards(_playerTransform.position, _chaseSpeed);
                    }
                    break;

                case BossState.Return:
                    MoveReturn();
                    break;
            }
        }

        private void MovePatrol()
        {
            if (_patrolPoints.Count == 0) return;

            if (_stateTimer > 0f)
            {
                _stateTimer -= Time.fixedDeltaTime;
                return;
            }

            Transform targetPoint = _patrolPoints[_currentPatrolIndex];
            if (targetPoint == null) return;

            if (MoveTowards(targetPoint.position, _patrolSpeed))
            {
                // 抵達巡邏點後短暫停留，再切換至下一個巡邏點
                _stateTimer = _patrolWaitTime;
                _currentPatrolIndex = (_currentPatrolIndex + 1) % _patrolPoints.Count;
            }
        }

        private void MoveReturn()
        {
            if (!_hasReachedLastKnownPos)
            {
                if (MoveTowards(_lastKnownPlayerPos, _patrolSpeed))
                {
                    _hasReachedLastKnownPos = true;
                }
                return;
            }

            if (_patrolPoints.Count == 0)
            {
                ChangeState(BossState.Patrol);
                return;
            }

            Transform nearestPoint = GetNearestPatrolPoint();
            if (nearestPoint == null || MoveTowards(nearestPoint.position, _patrolSpeed))
            {
                ChangeState(BossState.Patrol);
            }
        }

        /// <summary>
        /// 朝目標座標移動，若已抵達門檻距離內則回傳 true。
        /// </summary>
        private bool MoveTowards(Vector2 targetPos, float speed)
        {
            // 清除碰撞殘餘速度，避免主管被撞飛或滑動
            _rb.linearVelocity = Vector2.zero;

            Vector2 currentPos = _rb.position;
            Vector2 toTarget = targetPos - currentPos;

            if (toTarget.sqrMagnitude <= _arrivalThreshold * _arrivalThreshold)
            {
                _stuckTimer = 0f;
                return true;
            }

            Vector2 dir = toTarget.normalized;

            // 卡牆防呆：若超過 0.2 秒幾乎沒移動，嘗試沿障礙物切線方向滑動繞過
            if ((currentPos - _lastStuckCheckPos).sqrMagnitude < 0.0004f)
            {
                _stuckTimer += Time.fixedDeltaTime;
                if (_stuckTimer >= 0.2f)
                {
                    // 依當前巡邏索引決定左繞或右繞，避免在桌角來回震盪
                    Vector2 slideDir = (_currentPatrolIndex % 2 == 0)
                        ? new Vector2(-dir.y, dir.x)
                        : new Vector2(dir.y, -dir.x);
                    _rb.MovePosition(currentPos + slideDir * (speed * Time.fixedDeltaTime));

                    if (_stuckTimer >= 1.5f && (CurrentState == BossState.Patrol || CurrentState == BossState.Return))
                    {
                        _stuckTimer = 0f;
                        return true;
                    }
                    return false;
                }
            }
            else
            {
                _stuckTimer = 0f;
                _lastStuckCheckPos = currentPos;
            }

            Vector2 nextPos = currentPos + dir * (speed * Time.fixedDeltaTime);
            _rb.MovePosition(nextPos);
            return false;
        }

        /// <summary>
        /// 距離偵測：檢查玩家是否進入主管偵測範圍（3.2 節將再加入 Raycast2D 牆壁遮擋判定）。
        /// </summary>
        private bool CanDetectPlayer()
        {
            if (_playerTransform == null) return false;
            float sqrDist = ((Vector2)_playerTransform.position - _rb.position).sqrMagnitude;
            return sqrDist <= _detectionRange * _detectionRange;
        }

        private Transform GetNearestPatrolPoint()
        {
            Transform nearest = null;
            float minSqrDist = float.MaxValue;
            Vector2 currentPos = _rb.position;

            for (int i = 0; i < _patrolPoints.Count; i++)
            {
                Transform pt = _patrolPoints[i];
                if (pt == null) continue;

                float sqrDist = ((Vector2)pt.position - currentPos).sqrMagnitude;
                if (sqrDist < minSqrDist)
                {
                    minSqrDist = sqrDist;
                    nearest = pt;
                    _currentPatrolIndex = i;
                }
            }

            return nearest;
        }

        /// <summary>
        /// 切換主管 AI 狀態並處理進出狀態的計時器與警示標記。
        /// </summary>
        private void ChangeState(BossState newState)
        {
            if (CurrentState == newState) return;

            CurrentState = newState;
            _stateTimer = newState == BossState.Alert ? _alertDuration : 0f;
            _loseSightTimer = 0f;

            if (_alertIndicator != null)
            {
                _alertIndicator.SetActive(newState == BossState.Alert || newState == BossState.Chase);
            }

            Debug.Log($"[BossAI] 狀態切換為：{newState}");
            OnStateChanged?.Invoke(newState);
        }
    }
}
