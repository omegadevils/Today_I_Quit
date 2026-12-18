using System;
using System.Collections.Generic;
using UnityEngine;
using TodayIQuit.Core;
using TodayIQuit.Gameplay;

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

        [SerializeField]
        [Tooltip("用來阻擋主管視線的牆壁圖層（Wall Layer）")]
        private LayerMask _wallLayerMask;

        [Header("抓捕判定設定")]
        [SerializeField]
        [Tooltip("主管抓捕玩家的距離門檻（單位：公尺）")]
        private float _catchDistance = 0.95f;

        [Header("A* 尋路設定")]
        [SerializeField]
        [Tooltip("A* 尋路網格左下角邊界")]
        private Vector2 _mapMinBounds = new Vector2(-13.5f, -8.5f);

        [SerializeField]
        [Tooltip("A* 尋路網格右上角邊界")]
        private Vector2 _mapMaxBounds = new Vector2(13.5f, 8.5f);

        [SerializeField]
        [Tooltip("A* 尋路網格大小（單位：公尺）")]
        private float _pathGridSize = 0.5f;

        [SerializeField]
        [Tooltip("主管碰撞半徑，用於尋路避開牆壁與家具")]
        private float _agentRadius = 0.45f;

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
        private GridPathfinder2D _pathfinder;
        private readonly List<Vector2> _currentPath = new List<Vector2>();
        private int _pathWaypointIndex;
        private float _chaseRepathTimer;
        private Vector2 _currentPathGoal;
        private bool _hasCaughtPlayer;
        private bool _hasTempPatrolOverride;
        private Vector2 _tempPatrolTarget;
        private float _tempPatrolTimer;

        /// <summary>
        /// 暫時覆寫主管巡邏目標（例如「臨時會議」隨機事件），抵達後停留指定秒數。
        /// </summary>
        /// <param name="targetPos">臨時目標座標</param>
        /// <param name="duration">停留或持續時間（單位：秒）</param>
        public void OverrideTemporaryPatrolTarget(Vector2 targetPos, float duration)
        {
            _hasTempPatrolOverride = true;
            _tempPatrolTarget = targetPos;
            _tempPatrolTimer = duration;
            _currentPath.Clear();
            Debug.Log($"[BossAI] 收到臨時巡邏目標：{targetPos}（持續 {duration} 秒）");
        }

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
                if (patrolRoot == null)
                {
                    GameObject rootObj = GameObject.Find("PatrolPoints");
                    if (rootObj != null) patrolRoot = rootObj.transform;
                }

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

            // 建立並烘焙 2D A* 尋路網格，讓主管能判斷路線可行性並繞過牆壁與家具
            _pathfinder = new GridPathfinder2D(_mapMinBounds, _mapMaxBounds, _pathGridSize, _agentRadius, transform);
            _currentPatrolIndex = GetRandomFeasiblePatrolIndex(-1);
        }

        private void Update()
        {
            // 遊戲暫停或非遊玩狀態時停止主管 AI 運作
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            if (CheckCatchPlayer()) return;

            UpdateStateLogic();
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            UpdateMovement();
        }

        /// <summary>
        /// 檢查主管與玩家距離是否小於抓捕距離，並確保僅單次觸發失敗流程。
        /// </summary>
        private bool CheckCatchPlayer()
        {
            if (_hasCaughtPlayer || _playerTransform == null) return _hasCaughtPlayer;
            if (TaskManager.Instance != null && TaskManager.Instance.IsDoingTask) return false;

            float sqrDist = ((Vector2)_playerTransform.position - _rb.position).sqrMagnitude;
            if (sqrDist <= _catchDistance * _catchDistance)
            {
                TriggerCatch();
                return true;
            }

            return false;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            if (TaskManager.Instance != null && TaskManager.Instance.IsDoingTask) return;

            if (!_hasCaughtPlayer && collision.gameObject.CompareTag("Player"))
            {
                TriggerCatch();
            }
        }

        private void TriggerCatch()
        {
            if (_hasCaughtPlayer) return;

            _hasCaughtPlayer = true;
            _rb.linearVelocity = Vector2.zero;
            Debug.Log("[BossAI] 主管抓到玩家！");

            if (GameManager.Instance != null)
            {
                GameManager.Instance.TriggerGameFailed("CAUGHT BY BOSS! FAILED!");
            }
        }

        /// <summary>
        /// 更新四狀態 FSM 的狀態轉換邏輯。
        /// </summary>
        private void UpdateStateLogic()
        {
            // 玩家正在做任務時，主管不進入警戒與追擊；若原本在警戒或追擊中則返回巡邏
            if (TaskManager.Instance != null && TaskManager.Instance.IsDoingTask)
            {
                if (CurrentState == BossState.Alert || CurrentState == BossState.Chase)
                {
                    ChangeState(BossState.Return);
                }
                return;
            }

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
                        FollowPathTo(_playerTransform.position, _chaseSpeed);
                    }
                    break;

                case BossState.Return:
                    MoveReturn();
                    break;
            }
        }

        private void MovePatrol()
        {
            // 若有臨時事件目標（如臨時會議），優先前往該位置並停留
            if (_hasTempPatrolOverride)
            {
                _tempPatrolTimer -= Time.fixedDeltaTime;
                if (_tempPatrolTimer <= 0f)
                {
                    _hasTempPatrolOverride = false;
                    _currentPath.Clear();
                }
                else
                {
                    FollowPathTo(_tempPatrolTarget, _patrolSpeed);
                    return;
                }
            }

            if (_patrolPoints.Count == 0) return;

            if (_stateTimer > 0f)
            {
                _stateTimer -= Time.fixedDeltaTime;
                return;
            }

            Transform targetPoint = _patrolPoints[_currentPatrolIndex];
            if (targetPoint == null) return;

            if (FollowPathTo(targetPoint.position, _patrolSpeed))
            {
                // 抵達巡邏點後短暫停留，並隨機選擇下一個具備可行路徑的巡邏點
                _stateTimer = _patrolWaitTime;
                _currentPatrolIndex = GetRandomFeasiblePatrolIndex(_currentPatrolIndex);
                _currentPath.Clear();
            }
        }

        private void MoveReturn()
        {
            if (!_hasReachedLastKnownPos)
            {
                if (FollowPathTo(_lastKnownPlayerPos, _patrolSpeed))
                {
                    _hasReachedLastKnownPos = true;
                    _currentPath.Clear();
                }
                return;
            }

            if (_patrolPoints.Count == 0)
            {
                ChangeState(BossState.Patrol);
                return;
            }

            Transform feasiblePoint = _patrolPoints[_currentPatrolIndex];
            if (feasiblePoint == null || FollowPathTo(feasiblePoint.position, _patrolSpeed))
            {
                _currentPath.Clear();
                ChangeState(BossState.Patrol);
            }
        }

        /// <summary>
        /// 透過 A* 尋路沿可行路徑移動至目標座標，若已抵達或無路可走則回傳 true。
        /// </summary>
        private bool FollowPathTo(Vector2 goalPos, float speed)
        {
            _rb.linearVelocity = Vector2.zero;

            // 若目標改變或路徑為空，重新計算 A* 可行路徑
            if (_currentPath.Count == 0 || ((_currentPathGoal - goalPos).sqrMagnitude > 0.25f && _chaseRepathTimer <= 0f))
            {
                _currentPathGoal = goalPos;
                _chaseRepathTimer = 0.35f;
                _pathWaypointIndex = 0;

                if (_pathfinder == null || !_pathfinder.TryFindPath(_rb.position, goalPos, _currentPath))
                {
                    // 若無可行路徑，放棄此目標避免撞牆卡死
                    return true;
                }
            }

            if (_chaseRepathTimer > 0f)
            {
                _chaseRepathTimer -= Time.fixedDeltaTime;
            }

            if (_pathWaypointIndex >= _currentPath.Count)
            {
                return true;
            }

            Vector2 currentPos = _rb.position;
            Vector2 waypoint = _currentPath[_pathWaypointIndex];
            Vector2 toWaypoint = waypoint - currentPos;

            if (toWaypoint.sqrMagnitude <= _arrivalThreshold * _arrivalThreshold)
            {
                _pathWaypointIndex++;
                return _pathWaypointIndex >= _currentPath.Count;
            }

            _rb.MovePosition(currentPos + toWaypoint.normalized * (speed * Time.fixedDeltaTime));
            return false;
        }

        /// <summary>
        /// 距離與 Raycast2D 視線遮擋判定：檢查玩家是否進入主管視線範圍且無牆壁遮擋。
        /// </summary>
        private bool CanDetectPlayer()
        {
            if (_playerTransform == null) return false;
            if (TaskManager.Instance != null && TaskManager.Instance.IsDoingTask) return false;

            Vector2 bossPos = _rb.position;
            Vector2 toPlayer = (Vector2)_playerTransform.position - bossPos;
            float sqrDist = toPlayer.sqrMagnitude;

            if (sqrDist > _detectionRange * _detectionRange) return false;

            float distance = Mathf.Sqrt(sqrDist);
            if (distance <= 0.001f) return true;

            // 發射 Raycast2D 檢查主管與玩家之間是否有 Wall Layer 遮擋
            RaycastHit2D hit = Physics2D.Raycast(bossPos, toPlayer / distance, distance, _wallLayerMask);
            return hit.collider == null;
        }

        /// <summary>
        /// 隨機取得下一個「路線可行」的巡邏點索引（避免連續選到同一點或無法抵達的點）。
        /// </summary>
        private int GetRandomFeasiblePatrolIndex(int excludeIndex)
        {
            if (_patrolPoints.Count <= 1) return 0;

            List<int> feasibleIndices = new List<int>();
            List<Vector2> testPath = new List<Vector2>();

            for (int i = 0; i < _patrolPoints.Count; i++)
            {
                if (i == excludeIndex || _patrolPoints[i] == null) continue;

                if (_pathfinder == null || _pathfinder.TryFindPath(_rb.position, _patrolPoints[i].position, testPath))
                {
                    feasibleIndices.Add(i);
                }
            }

            if (feasibleIndices.Count == 0) return 0;
            return feasibleIndices[UnityEngine.Random.Range(0, feasibleIndices.Count)];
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
            _currentPath.Clear();
            _chaseRepathTimer = 0f;

            if (newState == BossState.Return)
            {
                _currentPatrolIndex = GetRandomFeasiblePatrolIndex(-1);
            }

            if (_alertIndicator != null)
            {
                _alertIndicator.SetActive(newState == BossState.Alert || newState == BossState.Chase);
            }

            Debug.Log($"[BossAI] 狀態切換為：{newState}");
            OnStateChanged?.Invoke(newState);
        }
    }
}
