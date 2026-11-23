
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// CORE-01 - Quản lý Zimbo khi Chunk unload.
///
/// - Di chuyển từ Chunk load sang Chunk unload.
/// - Sử dụng dữ liệu điều hướng đã Bake theo Seed.
/// - Mô phỏng đường đi A* không cần Chunk GameObject.
/// - Đồng bộ tốc độ từ ZimboEnemyMovement.
/// - Giữ HP và cá thể khi trở về Chunk load.
/// - Chống nhấp nháy Sleep/Wake tại ranh giới.
/// - Ngắt các đòn đánh thông thường khi unload.
/// - Bảo toàn hành động và rìu của Zimbo Axe.
/// - Không chạy Combat khi Zimbo đang unload.
/// - Tự dọn cá thể ngủ đông sau thời gian cấu hình.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(700)]
public sealed class ZimboEnemyChunkDormancy : MonoBehaviour
{
    private sealed class Enemy
    {
        public int id;

        public GameObject root;

        public ZimboEnemyHealth health;
        public ZimboEnemyMovement movement;
        public ZimboEnemyAttack meleeAttack;
        public ZimboAxeCombat axeCombat;

        public NavMeshAgent agent;
        public CharacterController controller;

        public Vector3 position;
        public Vector3 lastLoadedPosition;
        public Vector3 goal;

        // Bản sao runtime từ Movement.
        // Không phải thông số tốc độ riêng.
        public float movementSpeed;

        public float dormantSeconds;
        public float focusSeconds;
        public float pauseSeconds;
        public float retrySeconds;

        public float nextBoundaryCheck;
        public float nextWakeAttempt;

        public float crossingSeconds;
        public float stuckSeconds;

        public bool dormant;
        public bool crossing;
        public bool pursuingLastSeen;
        public bool hasGoal;

        public bool movementWasEnabled;
        public bool agentWasEnabled;

        public bool enteredLoadedChunk;

        // Axe đang thực hiện hành động riêng
        // trước khi Chunk unload.
        public bool pausedAxeAction;

        public uint randomState;

        public readonly List<long> route =
            new List<long>(64);

        public int routeIndex;
    }

    [Header("1. World")]

    [Tooltip(
        "Chunk Manager hiện tại.\n" +
        "Để trống để tự tìm qua Instance."
    )]
    [SerializeField]
    private ZimboWorldChunkManager chunkManager;

    [Tooltip(
        "World Navigation đọc dữ liệu điều hướng\n" +
        "đã Bake từ prefab Chunk theo Seed."
    )]
    [SerializeField]
    private ZimboWorldNavigation navigation;

    [Header("2. Quản lý Zimbo")]

    [Tooltip(
        "Chu kỳ phát hiện Zimbo mới trong Scene.\n" +
        "Đơn vị: giây thực."
    )]
    [SerializeField]
    private float discoveryInterval = 0.25f;

    [Tooltip(
        "Chu kỳ cập nhật mô phỏng ngầm.\n" +
        "Đơn vị: giây gameplay."
    )]
    [SerializeField]
    private float simulationInterval = 0.2f;

    [Tooltip(
        "Số bước mô phỏng ngầm tối đa mỗi frame.\n" +
        "Dùng để giới hạn CPU khi FPS thấp."
    )]
    [SerializeField]
    private int maxSimulationStepsPerFrame = 8;

    [Header("3. Mô phỏng ngầm")]

    [Tooltip(
        "Khoảng cách chọn mục tiêu lang thang mới.\n" +
        "Tính từ vị trí hiện tại, không phải Spawn."
    )]
    [SerializeField]
    private float wanderDistance = 6f;

    [Tooltip(
        "Thời gian nghỉ tối thiểu khi lang thang.\n" +
        "Đơn vị: giây gameplay."
    )]
    [SerializeField]
    private float wanderPauseMin = 0.2f;

    [Tooltip(
        "Thời gian nghỉ tối đa khi lang thang.\n" +
        "Đơn vị: giây gameplay."
    )]
    [SerializeField]
    private float wanderPauseMax = 1.2f;

    [Tooltip(
        "Thời gian tìm vị trí Player cuối cùng\n" +
        "được Zimbo trực tiếp quan sát.\n" +
        "Không cập nhật vị trí Player khi unload."
    )]
    [SerializeField]
    private float lastKnownFocusSeconds = 12f;

    [Tooltip(
        "Khoảng cách mỗi đoạn lập đường A*.\n" +
        "Không giới hạn tổng hành trình trong World."
    )]
    [SerializeField]
    private float planningSegmentDistance = 18f;

    [Tooltip(
        "Số lượt A* mới tối đa trong mỗi\n" +
        "bước mô phỏng ngầm của cả đàn."
    )]
    [SerializeField]
    private int maxNewPathsPerStep = 2;

    [Tooltip(
        "Số ô tối đa được xét trong một lượt A*.\n" +
        "Đây là giới hạn xử lý, không phải giới hạn World."
    )]
    [SerializeField]
    private int maxPathSearchNodes = 4096;

    [Tooltip(
        "Thời gian chờ trước khi tìm lại đường\n" +
        "sau một lần thất bại."
    )]
    [SerializeField]
    private float retryPathSeconds = 0.8f;

    [Header("4. Chuyển từ Load sang Unload")]

    [Tooltip(
        "Cho Zimbo active chủ động đi sang\n" +
        "Chunk chưa load dựa trên Navigation Database."
    )]
    [SerializeField]
    private bool allowLoadedToUnloadedTravel = true;

    [Tooltip(
        "Khoảng cách tới mép Chunk để Zimbo\n" +
        "lang thang thử chọn lối đi ra ngoài."
    )]
    [SerializeField]
    private float edgeActivationDistance = 2.5f;

    [Tooltip(
        "Xác suất mỗi giây Zimbo lang thang\n" +
        "chọn đi sang Chunk unload.\n" +
        "0: không chủ động, 1: luôn thử."
    )]
    [SerializeField]
    private float roamingChancePerSecond = 0.45f;

    [Tooltip(
        "Chu kỳ xét chuyển tiếp ở mép Chunk.\n" +
        "Đơn vị: giây thực."
    )]
    [SerializeField]
    private float boundaryCheckInterval = 0.5f;

    [Tooltip(
        "Số lượt kiểm tra đường chuyển tiếp\n" +
        "tối đa trong một frame."
    )]
    [SerializeField]
    private int maxBoundarySearchesPerFrame = 2;

    [Tooltip(
        "Số Zimbo tối đa được bắt đầu chuyển tiếp\n" +
        "sang unload trong một frame."
    )]
    [SerializeField]
    private int maxTransitionsPerFrame = 1;

    [Tooltip(
        "Số ô tối đa của đường đi vượt ranh giới.\n" +
        "Không giới hạn hành trình sau khi unload."
    )]
    [SerializeField]
    private int maxTransitionPathCells = 96;

    [Tooltip(
        "Thời gian tối đa cho một lần vượt mép Chunk.\n" +
        "Nếu bị kẹt sẽ trả lại Movement."
    )]
    [SerializeField]
    private float maxCrossingSeconds = 12f;

    [Header("5. Chống nhấp nháy Sleep/Wake")]

    [Tooltip(
        "Khoảng cách Zimbo phải đi sâu vào\n" +
        "Chunk đang load trước khi hiện trở lại."
    )]
    [SerializeField]
    private float wakeInteriorDistance = 0.9f;

    [Tooltip(
        "Thời gian tối thiểu Zimbo phải ở trạng thái\n" +
        "ngủ đông trước khi được đánh thức."
    )]
    [SerializeField]
    private float minimumDormantSecondsBeforeWake = 1.25f;

    [Tooltip(
        "Thời gian không cho Zimbo bắt đầu\n" +
        "chuyển tiếp ngay sau khi Wake.\n" +
        "Không khóa AI di chuyển bình thường."
    )]
    [SerializeField]
    private float boundaryCooldownAfterWake = 3f;

    [Tooltip(
        "Thời gian chờ trước khi thử Wake lại\n" +
        "nếu chưa khôi phục được NavMeshAgent."
    )]
    [SerializeField]
    private float wakeFailureRetrySeconds = 1f;

    [Header("6. Đánh thức và dọn RAM")]

    [Tooltip(
        "Bán kính tìm điểm NavMesh hợp lệ\n" +
        "khi Zimbo chuẩn bị trở lại Chunk load."
    )]
    [SerializeField]
    private float wakeNavMeshDistance = 1.2f;

    [Tooltip(
        "Thời gian tối đa Zimbo được ngủ đông.\n" +
        "Mặc định 60 giây gameplay.\n" +
        "0: không tự xóa theo thời gian."
    )]
    [SerializeField]
    private float maxDormantSeconds = 60f;

    [Header("7. Debug")]

    [Tooltip(
        "In sự kiện chuyển Chunk, Sleep, Wake,\n" +
        "và hủy Zimbo ngủ đông vào Console."
    )]
    [SerializeField]
    private bool logEvents = false;

    [Tooltip(
        "Vẽ vị trí và đường đi Zimbo ngủ đông\n" +
        "trong Scene View khi chọn GameObject."
    )]
    [SerializeField]
    private bool showGizmos = true;

    private readonly Dictionary<int, Enemy> enemies =
        new Dictionary<int, Enemy>();

    private readonly List<int> removeIds =
        new List<int>();

    private readonly List<long> candidatePath =
        new List<long>(128);

    private readonly List<long> bestPath =
        new List<long>(128);

    private static readonly Vector2Int[] Sides =
    {
        new Vector2Int(1, 0),
        new Vector2Int(-1, 0),
        new Vector2Int(0, 1),
        new Vector2Int(0, -1)
    };

    private ZimboWorldSaveSystem saveSystem;
    private string activeWorldId = string.Empty;

    private float nextDiscovery;
    private float simulationAccumulator;

    private int pathBudget;

    public int TrackedCount => enemies.Count;

    public int DormantCount
    {
        get
        {
            int count = 0;

            foreach (Enemy enemy in enemies.Values)
            {
                if (enemy.dormant && enemy.root)
                    count++;
            }

            return count;
        }
    }

    private void Awake()
    {
        ResolveReferences();
    }

    private void ResolveReferences()
    {
        if (!chunkManager)
            chunkManager = ZimboWorldChunkManager.Instance;

        if (!navigation)
            navigation = ZimboWorldNavigation.Instance;

        if (!saveSystem)
            saveSystem = ZimboWorldSaveSystem.Instance;
    }

    private void SyncMovementSpeed(Enemy enemy)
    {
        if (!enemy.root ||
            !enemy.root.activeInHierarchy ||
            !enemy.agent ||
            !enemy.agent.enabled ||
            !enemy.movement ||
            !enemy.movement.isActiveAndEnabled)
        {
            return;
        }

        // Tốc độ nhặt rìu/lùi của Axe không phải
        // tốc độ di chuyển bình thường.
        if (enemy.axeCombat && enemy.axeCombat.IsBusy)
            return;

        enemy.movementSpeed =
            Mathf.Max(0f, enemy.agent.speed);
    }

    private void LateUpdate()
    {
        ResolveReferences();

        if (!chunkManager ||
            !navigation ||
            !navigation.isActiveAndEnabled ||
            !saveSystem ||
            !saveSystem.IsReady)
        {
            return;
        }

        if (activeWorldId != saveSystem.WorldId)
            ResetForWorld(saveSystem.WorldId);

        if (Time.unscaledTime >= nextDiscovery)
        {
            nextDiscovery =
                Time.unscaledTime +
                Mathf.Max(0.05f, discoveryInterval);

            DiscoverEnemies();
        }

        if (chunkManager.LoadedChunkCount == 0)
        {
            // Không được ngừng tính thời gian dọn
            // cá thể ngủ đông chỉ vì không còn
            // một Chunk nào đang hiển thị.
            RemoveExpiredEnemies(Time.deltaTime);
            return;
        }

        int boundarySearchBudget =
            maxBoundarySearchesPerFrame;

        int transitionsStarted = 0;

        foreach (Enemy enemy in enemies.Values)
        {
            if (!enemy.root ||
                !enemy.health ||
                enemy.health.IsDead ||
                enemy.dormant)
            {
                continue;
            }

            if (!enemy.root.activeInHierarchy)
                continue;

            Vector3 position =
                enemy.root.transform.position;

            SyncMovementSpeed(enemy);

            if (!IsChunkLoaded(position))
            {
                PutToSleep(enemy, position);
                continue;
            }

            enemy.position = position;

            if (!enemy.crossing)
                enemy.lastLoadedPosition = position;

            if (enemy.crossing)
            {
                AdvanceCrossing(
                    enemy,
                    Time.deltaTime
                );

                continue;
            }

            if (!allowLoadedToUnloadedTravel ||
                Time.deltaTime <= 0f ||
                boundarySearchBudget <= 0 ||
                transitionsStarted >= maxTransitionsPerFrame)
            {
                continue;
            }

            if (Time.time < enemy.nextBoundaryCheck)
                continue;

            enemy.nextBoundaryCheck =
                Time.time + boundaryCheckInterval;

            if (!CanStartCrossing(enemy))
                continue;

            boundarySearchBudget--;

            if (TryStartCrossing(enemy))
                transitionsStarted++;
        }

        simulationAccumulator +=
            Mathf.Max(0f, Time.deltaTime);

        float interval =
            Mathf.Max(0.02f, simulationInterval);

        int steps = 0;

        while (simulationAccumulator >= interval &&
               steps < maxSimulationStepsPerFrame)
        {
            pathBudget = maxNewPathsPerStep;

            SimulateDormant(interval);

            simulationAccumulator -= interval;
            steps++;
        }

        TryWakeEnemies();
        RemoveExpiredEnemies(Time.deltaTime);
    }

    private void ResetForWorld(string newWorldId)
    {
        foreach (Enemy enemy in enemies.Values)
        {
            if (!enemy.root)
                continue;

            if (enemy.dormant)
            {
                DisposeEnemy(enemy);
            }
            else if (enemy.crossing)
            {
                CancelCrossing(enemy);
            }
        }

        enemies.Clear();
        simulationAccumulator = 0f;
        nextDiscovery = 0f;
        activeWorldId = newWorldId;
    }

    private void DiscoverEnemies()
    {
        ZimboEnemyHealth[] found =
            FindObjectsByType<ZimboEnemyHealth>(
                FindObjectsSortMode.None
            );

        foreach (ZimboEnemyHealth health in found)
        {
            if (!health ||
                !health.isActiveAndEnabled ||
                health.IsDead)
            {
                continue;
            }

            GameObject root = health.gameObject;
            int id = root.GetInstanceID();

            if (enemies.ContainsKey(id))
                continue;

            NavMeshAgent agent =
                root.GetComponent<NavMeshAgent>();

            Enemy enemy = new Enemy
            {
                id = id,
                root = root,
                health = health,

                movement =
                    root.GetComponent<ZimboEnemyMovement>(),

                meleeAttack =
                    root.GetComponent<ZimboEnemyAttack>(),

                axeCombat =
                    root.GetComponent<ZimboAxeCombat>(),

                agent = agent,

                controller =
                    root.GetComponent<CharacterController>(),

                position = root.transform.position,

                lastLoadedPosition =
                    root.transform.position,

                movementSpeed = agent
                    ? Mathf.Max(0f, agent.speed)
                    : 0f,

                randomState = MakeRandomSeed(id)
            };

            DetachFromChunk(enemy);

            enemies.Add(id, enemy);

            SyncMovementSpeed(enemy);
        }
    }

    private void DetachFromChunk(Enemy enemy)
    {
        if (!enemy.root)
            return;

        Transform parent =
            enemy.root.transform.parent;

        while (parent)
        {
            if (parent.name.StartsWith(
                "Chunk [",
                StringComparison.Ordinal))
            {
                enemy.root.transform.SetParent(
                    transform,
                    true
                );

                break;
            }

            parent = parent.parent;
        }
    }

    private bool IsChunkLoaded(Vector3 position)
    {
        return chunkManager.TryGetLoadedChunk(
            chunkManager.WorldToChunkCoordinate(position),
            out GameObject loadedChunk
        );
    }

    private float DistanceToChunkBoundary(Vector3 position)
    {
        Vector2Int coordinate =
            chunkManager.WorldToChunkCoordinate(position);

        Vector3 minimum =
            chunkManager.NavigationChunkMinimumWorld(
                coordinate
            );

        Vector2 size =
            chunkManager.NavigationChunkSize;

        float left = position.x - minimum.x;
        float right = minimum.x + size.x - position.x;
        float bottom = position.z - minimum.z;
        float top = minimum.z + size.y - position.z;

        return Mathf.Min(
            Mathf.Min(left, right),
            Mathf.Min(bottom, top)
        );
    }

    private bool CanWakeAtPosition(Vector3 position)
    {
        return IsChunkLoaded(position) &&
            DistanceToChunkBoundary(position) >=
                wakeInteriorDistance;
    }

    private bool CanStartCrossing(Enemy enemy)
    {
        if (!enemy.controller ||
            !enemy.controller.enabled ||
            !enemy.agent ||
            !enemy.agent.enabled ||
            !enemy.agent.isOnNavMesh ||
            !enemy.movement ||
            !enemy.movement.enabled)
        {
            return false;
        }

        if (enemy.health.IsKnockedBack)
            return false;

        if (enemy.meleeAttack &&
            enemy.meleeAttack.IsAttacking)
        {
            return false;
        }

        if (enemy.axeCombat &&
            enemy.axeCombat.IsBusy)
        {
            return false;
        }

        return true;
    }

    private bool TryStartCrossing(Enemy enemy)
    {
        Vector3 position =
            enemy.root.transform.position;

        Vector2Int currentChunk =
            chunkManager.WorldToChunkCoordinate(position);

        if (!navigation.TryGetGrid(
            currentChunk,
            out ZimboChunkNavigationData currentData))
        {
            return false;
        }

        if (!navigation.TryGetWorldNode(
            position,
            out int sx,
            out int sz))
        {
            return false;
        }

        if (!navigation.IsWalkable(sx, sz))
            return false;

        ZimboEnemyMovement movement = enemy.movement;

        bool pursuing =
            !movement.IsFollowingPack &&
            (
                movement.CurrentMode ==
                    ZimboEnemyMovement.AwarenessMode.Chasing ||
                movement.CurrentMode ==
                    ZimboEnemyMovement.AwarenessMode.Searching
            ) &&
            Flat(movement.LastSeenPosition - position)
                .sqrMagnitude > 0.25f;

        bool wandering =
            movement.CurrentMode ==
                ZimboEnemyMovement.AwarenessMode.Wandering;

        if (!pursuing && !wandering)
            return false;

        if (pursuing &&
            IsChunkLoaded(movement.LastSeenPosition))
        {
            return false;
        }

        if (wandering)
        {
            float probability =
                1f - Mathf.Pow(
                    1f - roamingChancePerSecond,
                    boundaryCheckInterval
                );

            if (RandomRange(enemy, 0f, 1f) > probability)
                return false;
        }

        Vector3 desired = pursuing
            ? Flat(movement.LastSeenPosition - position)
            : Flat(movement.LookDirection);

        if (desired.sqrMagnitude > 0.001f)
            desired.Normalize();

        Vector3 minimum =
            chunkManager.NavigationChunkMinimumWorld(
                currentChunk
            );

        Vector2 size =
            chunkManager.NavigationChunkSize;

        bestPath.Clear();

        float bestScore = float.PositiveInfinity;
        Vector3 bestGoal = default;
        bool found = false;

        foreach (Vector2Int side in Sides)
        {
            Vector2Int neighbor =
                currentChunk + side;

            if (chunkManager.TryGetLoadedChunk(
                neighbor,
                out GameObject loaded))
            {
                continue;
            }

            if (!navigation.TryGetGrid(
                neighbor,
                out ZimboChunkNavigationData neighborData))
            {
                continue;
            }

            if (currentData.Columns != neighborData.Columns ||
                currentData.Rows != neighborData.Rows)
            {
                continue;
            }

            float edgeDistance =
                side.x < 0
                    ? position.x - minimum.x
                    : side.x > 0
                        ? minimum.x + size.x - position.x
                        : side.y < 0
                            ? position.z - minimum.z
                            : minimum.z + size.y - position.z;

            if (wandering &&
                edgeDistance > edgeActivationDistance)
            {
                continue;
            }

            Vector3 sideVector =
                new Vector3(side.x, 0f, side.y);

            float alignment =
                Vector3.Dot(desired, sideVector);

            if (pursuing && alignment <= 0.01f)
                continue;

            int length = side.x != 0
                ? currentData.Rows
                : currentData.Columns;

            for (int i = 0; i < length; i++)
            {
                int tx;
                int tz;
                int fromX;
                int fromZ;

                if (side.x > 0)
                {
                    tx = neighbor.x * currentData.Columns;
                    tz = currentChunk.y * currentData.Rows + i;
                    fromX = tx - 1;
                    fromZ = tz;
                }
                else if (side.x < 0)
                {
                    tx = currentChunk.x *
                         currentData.Columns - 1;

                    tz = currentChunk.y * currentData.Rows + i;
                    fromX = tx + 1;
                    fromZ = tz;
                }
                else if (side.y > 0)
                {
                    tx = currentChunk.x * currentData.Columns + i;
                    tz = neighbor.y * currentData.Rows;
                    fromX = tx;
                    fromZ = tz - 1;
                }
                else
                {
                    tx = currentChunk.x * currentData.Columns + i;
                    tz = currentChunk.y * currentData.Rows - 1;
                    fromX = tx;
                    fromZ = tz + 1;
                }

                if (!navigation.IsWalkable(fromX, fromZ) ||
                    !navigation.IsWalkable(tx, tz))
                {
                    continue;
                }

                candidatePath.Clear();

                if (!navigation.FindPathNodes(
                    sx,
                    sz,
                    tx,
                    tz,
                    candidatePath,
                    maxPathSearchNodes))
                {
                    continue;
                }

                if (candidatePath.Count == 0 ||
                    candidatePath.Count > maxTransitionPathCells)
                {
                    continue;
                }

                if (!navigation.TryGetNodePosition(
                    tx,
                    tz,
                    out Vector3 candidateGoal))
                {
                    continue;
                }

                float score =
                    candidatePath.Count - alignment * 8f;

                if (score >= bestScore)
                    continue;

                bestScore = score;
                bestGoal = candidateGoal;

                bestPath.Clear();
                bestPath.AddRange(candidatePath);
                found = true;
            }
        }

        if (!found || bestPath.Count == 0)
            return false;

        enemy.route.Clear();
        enemy.route.AddRange(bestPath);
        enemy.routeIndex = 0;

        enemy.goal = bestGoal;
        enemy.hasGoal = true;

        enemy.agentWasEnabled =
            enemy.agent.enabled;

        enemy.movementWasEnabled =
            enemy.movement.enabled;

        enemy.crossing = true;
        enemy.crossingSeconds = 0f;
        enemy.stuckSeconds = 0f;

        enemy.agent.ResetPath();
        enemy.agent.enabled = false;
        enemy.movement.enabled = false;

        if (logEvents)
        {
            Debug.Log(
                "[Zimbo Dormancy] Cross: " +
                enemy.root.name +
                " | Speed: " +
                enemy.movementSpeed.ToString("F2"),
                this
            );
        }

        return true;
    }

    private void AdvanceCrossing(
        Enemy enemy,
        float deltaTime)
    {
        if (!enemy.controller ||
            !enemy.controller.enabled ||
            deltaTime <= 0f)
        {
            CancelCrossing(enemy);
            return;
        }

        enemy.crossingSeconds += deltaTime;

        if (enemy.crossingSeconds > maxCrossingSeconds)
        {
            CancelCrossing(enemy);
            return;
        }

        if ((enemy.meleeAttack &&
             enemy.meleeAttack.IsAttacking) ||
            (enemy.axeCombat &&
             enemy.axeCombat.IsBusy) ||
            enemy.health.IsKnockedBack)
        {
            CancelCrossing(enemy);
            return;
        }

        Vector3 originalPosition =
            enemy.root.transform.position;

        float remaining =
            Mathf.Max(0f, enemy.movementSpeed) *
            deltaTime;

        int safety = 0;

        while (remaining > 0.0001f &&
               enemy.routeIndex < enemy.route.Count &&
               safety++ < 8)
        {
            long key =
                enemy.route[enemy.routeIndex];

            int gx =
                ZimboWorldNavigation.UnpackX(key);

            int gz =
                ZimboWorldNavigation.UnpackZ(key);

            if (!navigation.IsWalkable(gx, gz) ||
                !navigation.TryGetNodePosition(
                    gx,
                    gz,
                    out Vector3 target))
            {
                CancelCrossing(enemy);
                return;
            }

            Vector3 here =
                enemy.root.transform.position;

            Vector3 direction =
                Flat(target - here);

            float distance = direction.magnitude;

            if (distance <= 0.035f)
            {
                enemy.routeIndex++;
                continue;
            }

            float step =
                Mathf.Min(distance, remaining);

            enemy.controller.Move(
                direction / distance * step
            );

            remaining -= step;

            Vector3 current =
                enemy.root.transform.position;

            if (!IsChunkLoaded(current))
            {
                PutToSleep(enemy, current);
                return;
            }

            if (Flat(current - target).sqrMagnitude <
                0.04f * 0.04f)
            {
                enemy.routeIndex++;
            }
            else
            {
                break;
            }
        }

        float traveled =
            Flat(
                enemy.root.transform.position -
                originalPosition
            ).magnitude;

        if (traveled < 0.001f)
            enemy.stuckSeconds += deltaTime;
        else
            enemy.stuckSeconds = 0f;

        if (enemy.stuckSeconds >= 1f ||
            enemy.routeIndex >= enemy.route.Count)
        {
            CancelCrossing(enemy);
        }
    }

    private void CancelCrossing(Enemy enemy)
    {
        if (!enemy.crossing)
            return;

        enemy.crossing = false;
        enemy.route.Clear();
        enemy.routeIndex = 0;
        enemy.hasGoal = false;

        enemy.nextBoundaryCheck =
            Time.time + boundaryCheckInterval * 3f;

        if (!enemy.root)
            return;

        if (enemy.agent && enemy.agentWasEnabled)
        {
            Vector3 target =
                enemy.lastLoadedPosition;

            Vector3 current =
                enemy.root.transform.position;

            int mask = enemy.agent.areaMask;

            if (NavMesh.SamplePosition(
                current,
                out NavMeshHit hit,
                wakeNavMeshDistance,
                mask))
            {
                if (IsChunkLoaded(hit.position))
                    target = hit.position;
            }

            enemy.root.transform.position = target;
            enemy.agent.enabled = true;

            if (enemy.agent.isOnNavMesh)
                enemy.agent.Warp(target);
        }

        if (enemy.movement)
        {
            // Không mở Movement nếu Axe đang
            // khóa quyền điều khiển để thực hiện
            // hành động chiến đấu riêng.
            bool axeIsBusy =
                enemy.axeCombat &&
                enemy.axeCombat.IsBusy;

            if (!axeIsBusy)
            {
                enemy.movement.enabled =
                    enemy.movementWasEnabled;
            }
        }
    }

    /// <summary>
    /// Đưa Zimbo sang mô phỏng ngầm.
    ///
    /// Generic Attack được ngắt trước khi ẩn.
    /// Axe Combat được Suspend trước OnDisable.
    /// </summary>
    private void PutToSleep(
        Enemy enemy,
        Vector3 position)
    {
        if (enemy.dormant || !enemy.root)
            return;

        bool wasCrossing = enemy.crossing;

        bool preserveCrossingRoute =
            wasCrossing &&
            enemy.routeIndex < enemy.route.Count;

        enemy.crossing = false;
        enemy.dormant = true;
        enemy.enteredLoadedChunk = false;

        enemy.position = position;
        enemy.dormantSeconds = 0f;
        enemy.focusSeconds = 0f;
        enemy.pauseSeconds = 0f;
        enemy.retrySeconds = 0f;

        enemy.nextWakeAttempt =
            Time.time + minimumDormantSecondsBeforeWake;

        enemy.pursuingLastSeen = false;

        if (!preserveCrossingRoute)
        {
            enemy.route.Clear();
            enemy.routeIndex = 0;
            enemy.hasGoal = false;
        }
        else
        {
            enemy.hasGoal = true;
        }

        if (enemy.movement)
        {
            bool hasLastSeen =
                !enemy.movement.IsFollowingPack &&
                (
                    enemy.movement.CurrentMode ==
                        ZimboEnemyMovement.AwarenessMode.Chasing ||
                    enemy.movement.CurrentMode ==
                        ZimboEnemyMovement.AwarenessMode.Searching
                );

            Vector3 lastSeen =
                enemy.movement.LastSeenPosition;

            if (hasLastSeen &&
                Flat(lastSeen - position).sqrMagnitude > 0.25f)
            {
                enemy.goal = lastSeen;
                enemy.hasGoal = true;
                enemy.pursuingLastSeen = true;
                enemy.focusSeconds = lastKnownFocusSeconds;
            }
        }

        if (navigation.TryGetWorldNode(
            enemy.position,
            out int gx,
            out int gz))
        {
            if (navigation.TryGetNodePosition(
                gx,
                gz,
                out Vector3 groundPosition))
            {
                enemy.position.y = groundPosition.y;
            }
        }
        else
        {
            enemy.position.y =
                enemy.lastLoadedPosition.y;
        }

        DetachFromChunk(enemy);

        enemy.root.transform.position =
            enemy.position;

        // Hủy đòn Generic Attack và sóng chưa hoàn tất.
        // Không để OnDisable làm kẹt Movement.
        if (enemy.meleeAttack &&
            enemy.meleeAttack.IsAttacking)
        {
            enemy.meleeAttack.InterruptAttack();
        }

        // Axe cần giữ state khi GameObject tắt.
        // Rìu đã phóng cũng phải dừng riêng.
        enemy.pausedAxeAction = false;

        if (enemy.axeCombat)
        {
            enemy.pausedAxeAction =
                enemy.axeCombat.IsBusy;

            enemy.axeCombat.SuspendForChunkDormancy();
        }

        enemy.root.SetActive(false);

        if (wasCrossing)
        {
            if (enemy.agent)
            {
                enemy.agent.enabled =
                    enemy.agentWasEnabled;
            }

            if (enemy.movement &&
                !enemy.pausedAxeAction)
            {
                enemy.movement.enabled =
                    enemy.movementWasEnabled;
            }
        }

        if (logEvents)
        {
            Debug.Log(
                "[Zimbo Dormancy] Sleep: " +
                enemy.root.name +
                " | AxeBusy=" + enemy.pausedAxeAction,
                this
            );
        }
    }

    /// <summary>
    /// Tìm một vị trí đủ sâu bên trong Chunk
    /// để có thể đánh thức Zimbo ổn định.
    /// </summary>
    private bool ChooseLoadedInteriorGoal(Enemy enemy)
    {
        Vector2Int coordinate =
            chunkManager.WorldToChunkCoordinate(
                enemy.position
            );

        if (!chunkManager.TryGetLoadedChunk(
            coordinate,
            out GameObject chunk))
        {
            return false;
        }

        if (!navigation.TryGetGrid(
            coordinate,
            out ZimboChunkNavigationData data))
        {
            return false;
        }

        if (!navigation.TryGetWorldNode(
            enemy.position,
            out int gx,
            out int gz))
        {
            return false;
        }

        int localX =
            gx - coordinate.x * data.Columns;

        int localZ =
            gz - coordinate.y * data.Rows;

        int marginX =
            Mathf.CeilToInt(
                wakeInteriorDistance /
                Mathf.Max(0.01f, data.StepX)
            );

        int marginZ =
            Mathf.CeilToInt(
                wakeInteriorDistance /
                Mathf.Max(0.01f, data.StepZ)
            );

        int minimumX =
            Mathf.Clamp(marginX, 0, data.Columns - 1);

        int maximumX =
            Mathf.Clamp(
                data.Columns - 1 - marginX,
                minimumX,
                data.Columns - 1
            );

        int minimumZ =
            Mathf.Clamp(marginZ, 0, data.Rows - 1);

        int maximumZ =
            Mathf.Clamp(
                data.Rows - 1 - marginZ,
                minimumZ,
                data.Rows - 1
            );

        int centerX =
            Mathf.Clamp(localX, minimumX, maximumX);

        int centerZ =
            Mathf.Clamp(localZ, minimumZ, maximumZ);

        for (int radius = 0; radius <= 8; radius++)
        {
            for (int dz = -radius; dz <= radius; dz++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (Mathf.Max(
                        Mathf.Abs(dx),
                        Mathf.Abs(dz)
                    ) != radius)
                    {
                        continue;
                    }

                    int x = centerX + dx;
                    int z = centerZ + dz;

                    if (x < minimumX ||
                        x > maximumX ||
                        z < minimumZ ||
                        z > maximumZ)
                    {
                        continue;
                    }

                    int targetX =
                        coordinate.x * data.Columns + x;

                    int targetZ =
                        coordinate.y * data.Rows + z;

                    if (!navigation.IsWalkable(
                        targetX,
                        targetZ))
                    {
                        continue;
                    }

                    if (!navigation.TryGetNodePosition(
                        targetX,
                        targetZ,
                        out Vector3 candidate))
                    {
                        continue;
                    }

                    if (!CanWakeAtPosition(candidate))
                        continue;

                    enemy.goal = candidate;
                    enemy.hasGoal = true;

                    return true;
                }
            }
        }

        return false;
    }

    private void SimulateDormant(float deltaTime)
    {
        foreach (Enemy enemy in enemies.Values)
        {
            if (!enemy.dormant ||
                !enemy.root ||
                !enemy.health ||
                enemy.health.IsDead)
            {
                continue;
            }

            bool insideLoaded =
                IsChunkLoaded(enemy.position);

            // Đang ném, nhặt hoặc lùi:
            // không chạy mô phỏng lang thang
            // thay cho hành động Axe.
            //
            // Đợi Chunk thật được load để
            // tiếp tục hành động bằng NavMesh.
            if (enemy.pausedAxeAction && !insideLoaded)
            {
                continue;
            }

            if (insideLoaded &&
                !enemy.enteredLoadedChunk)
            {
                enemy.enteredLoadedChunk = true;

                enemy.route.Clear();
                enemy.routeIndex = 0;

                enemy.hasGoal = false;
                enemy.pursuingLastSeen = false;

                enemy.pauseSeconds = 0f;
                enemy.retrySeconds = 0f;
            }
            else if (!insideLoaded)
            {
                enemy.enteredLoadedChunk = false;
            }

            if (enemy.pursuingLastSeen)
            {
                enemy.focusSeconds -= deltaTime;

                if (enemy.focusSeconds <= 0f)
                {
                    enemy.pursuingLastSeen = false;
                    enemy.hasGoal = false;

                    enemy.route.Clear();
                    enemy.routeIndex = 0;
                }
            }

            if (enemy.pauseSeconds > 0f)
            {
                enemy.pauseSeconds -= deltaTime;
                continue;
            }

            if (enemy.retrySeconds > 0f)
            {
                enemy.retrySeconds -= deltaTime;
                continue;
            }

            if (enemy.routeIndex >= enemy.route.Count)
            {
                if (pathBudget <= 0)
                    continue;

                if (!enemy.hasGoal)
                {
                    if (insideLoaded &&
                        !CanWakeAtPosition(enemy.position))
                    {
                        ChooseLoadedInteriorGoal(enemy);
                    }

                    if (!enemy.hasGoal)
                        ChooseWanderGoal(enemy);
                }

                if (!enemy.hasGoal)
                    continue;

                pathBudget--;

                if (!CreateSimulationPath(enemy))
                {
                    enemy.retrySeconds =
                        retryPathSeconds;

                    if (!enemy.pursuingLastSeen)
                        enemy.hasGoal = false;

                    continue;
                }
            }

            // Tốc độ bình thường được đồng bộ
            // từ ZimboEnemyMovement.
            float remaining =
                Mathf.Max(0f, enemy.movementSpeed) *
                deltaTime;

            int safety = 0;

            while (remaining > 0.0001f &&
                   enemy.routeIndex < enemy.route.Count &&
                   safety++ < 16)
            {
                long key =
                    enemy.route[enemy.routeIndex];

                int gx =
                    ZimboWorldNavigation.UnpackX(key);

                int gz =
                    ZimboWorldNavigation.UnpackZ(key);

                if (!navigation.IsWalkable(gx, gz) ||
                    !navigation.TryGetNodePosition(
                        gx,
                        gz,
                        out Vector3 destination))
                {
                    enemy.route.Clear();
                    enemy.routeIndex = 0;
                    enemy.retrySeconds = retryPathSeconds;
                    break;
                }

                Vector3 delta =
                    Flat(destination - enemy.position);

                float distance = delta.magnitude;

                if (distance < 0.001f)
                {
                    enemy.position = destination;
                    enemy.routeIndex++;
                    continue;
                }

                float step =
                    Mathf.Min(distance, remaining);

                enemy.position +=
                    delta / distance * step;

                if (step >= distance - 0.001f)
                {
                    enemy.position.y = destination.y;
                    enemy.routeIndex++;
                }

                remaining -= step;

                if (IsChunkLoaded(enemy.position) &&
                    !insideLoaded)
                {
                    break;
                }
            }

            enemy.root.transform.position =
                enemy.position;

            if (enemy.routeIndex >= enemy.route.Count)
            {
                enemy.route.Clear();
                enemy.routeIndex = 0;

                if (!enemy.pursuingLastSeen)
                    enemy.hasGoal = false;

                if (IsChunkLoaded(enemy.position) &&
                    !CanWakeAtPosition(enemy.position))
                {
                    enemy.pauseSeconds = 0f;
                }
                else
                {
                    enemy.pauseSeconds =
                        RandomRange(
                            enemy,
                            wanderPauseMin,
                            wanderPauseMax
                        );
                }
            }
        }
    }

    private void ChooseWanderGoal(Enemy enemy)
    {
        if (!navigation.TryGetWorldNode(
            enemy.position,
            out int sx,
            out int sz))
        {
            return;
        }

        if (!navigation.IsWalkable(sx, sz))
            return;

        for (int i = 0; i < 16; i++)
        {
            float angle =
                RandomRange(
                    enemy,
                    0f,
                    Mathf.PI * 2f
                );

            float distance =
                RandomRange(
                    enemy,
                    wanderDistance * 0.25f,
                    wanderDistance
                );

            Vector3 target =
                enemy.position +
                new Vector3(
                    Mathf.Cos(angle) * distance,
                    0f,
                    Mathf.Sin(angle) * distance
                );

            if (!navigation.IsWalkable(target))
                continue;

            enemy.goal = target;
            enemy.hasGoal = true;
            return;
        }
    }

    private bool CreateSimulationPath(Enemy enemy)
    {
        enemy.route.Clear();
        enemy.routeIndex = 0;

        Vector3 destination = enemy.goal;

        Vector3 difference =
            Flat(destination - enemy.position);

        float distance = difference.magnitude;

        if (distance > planningSegmentDistance)
        {
            Vector3 projected =
                enemy.position +
                difference.normalized *
                planningSegmentDistance;

            if (navigation.IsWalkable(projected))
            {
                destination = projected;
            }
            else
            {
                bool found = false;

                for (int radius = 1;
                     radius <= 4 && !found;
                     radius++)
                {
                    for (int i = 0; i < 8; i++)
                    {
                        float angle =
                            i * Mathf.PI / 4f;

                        Vector3 candidate =
                            projected +
                            new Vector3(
                                Mathf.Cos(angle),
                                0f,
                                Mathf.Sin(angle)
                            ) * radius;

                        if (!navigation.IsWalkable(candidate))
                            continue;

                        destination = candidate;
                        found = true;
                        break;
                    }
                }

                if (!found)
                    return false;
            }
        }

        if (!navigation.FindPath(
            enemy.position,
            destination,
            enemy.route,
            maxPathSearchNodes))
        {
            return false;
        }

        return enemy.route.Count > 0;
    }

    private void TryWakeEnemies()
    {
        foreach (Enemy enemy in enemies.Values)
        {
            if (!enemy.dormant ||
                !enemy.root ||
                !enemy.health ||
                enemy.health.IsDead)
            {
                continue;
            }

            if (enemy.dormantSeconds <
                minimumDormantSecondsBeforeWake)
            {
                continue;
            }

            if (Time.time < enemy.nextWakeAttempt)
                continue;

            if (!CanWakeAtPosition(enemy.position) ||
                !navigation.IsWalkable(enemy.position))
            {
                continue;
            }

            int mask = enemy.agent
                ? enemy.agent.areaMask
                : NavMesh.AllAreas;

            if (!NavMesh.SamplePosition(
                enemy.position,
                out NavMeshHit hit,
                wakeNavMeshDistance,
                mask))
            {
                continue;
            }

            Vector2Int expectedChunk =
                chunkManager.WorldToChunkCoordinate(
                    enemy.position
                );

            if (chunkManager.WorldToChunkCoordinate(
                hit.position
            ) != expectedChunk)
            {
                continue;
            }

            Vector3 horizontal =
                Flat(hit.position - enemy.position);

            float maxCorrection =
                Mathf.Min(0.4f, wakeNavMeshDistance);

            if (horizontal.sqrMagnitude >
                maxCorrection * maxCorrection)
            {
                continue;
            }

            if (!CanWakeAtPosition(hit.position))
                continue;

            enemy.root.transform.position = hit.position;
            enemy.root.SetActive(true);

            // Chỉ tiếp tục Axe sau khi Agent
            // thực sự có thể đứng trên NavMesh.
            if (enemy.agent && enemy.agent.enabled)
            {
                if (!enemy.agent.Warp(hit.position))
                {
                    enemy.nextWakeAttempt =
                        Time.time + wakeFailureRetrySeconds;

                    enemy.root.SetActive(false);
                    continue;
                }
            }

            if (enemy.axeCombat)
                enemy.axeCombat.ResumeFromChunkDormancy();

            enemy.pausedAxeAction = false;
            enemy.position = hit.position;
            enemy.lastLoadedPosition = hit.position;

            enemy.dormant = false;
            enemy.dormantSeconds = 0f;

            enemy.enteredLoadedChunk = false;
            enemy.hasGoal = false;
            enemy.pursuingLastSeen = false;

            enemy.route.Clear();
            enemy.routeIndex = 0;

            enemy.retrySeconds = 0f;
            enemy.pauseSeconds = 0f;

            enemy.nextBoundaryCheck =
                Time.time + boundaryCooldownAfterWake;

            if (logEvents)
            {
                Debug.Log(
                    "[Zimbo Dormancy] Wake: " +
                    enemy.root.name +
                    " | AxeBusy=" +
                    (enemy.axeCombat &&
                     enemy.axeCombat.IsBusy),
                    this
                );
            }
        }
    }

    private void DisposeEnemy(Enemy enemy)
    {
        if (!enemy.root)
            return;

        // Projectile là GameObject độc lập:
        // phải dọn trước khi hủy chủ sở hữu.
        if (enemy.axeCombat)
            enemy.axeCombat.DisposeChunkDormancy();

        Destroy(enemy.root);
    }

    private void RemoveExpiredEnemies(float deltaTime)
    {
        removeIds.Clear();

        foreach (KeyValuePair<int, Enemy> pair
                 in enemies)
        {
            Enemy enemy = pair.Value;

            if (!enemy.root ||
                !enemy.health ||
                enemy.health.IsDead)
            {
                removeIds.Add(pair.Key);
                continue;
            }

            if (!enemy.dormant)
                continue;

            enemy.dormantSeconds +=
                Mathf.Max(0f, deltaTime);

            if (maxDormantSeconds <= 0f ||
                enemy.dormantSeconds < maxDormantSeconds)
            {
                continue;
            }

            if (logEvents)
            {
                Debug.Log(
                    "[Zimbo Dormancy] Timeout: " +
                    enemy.root.name,
                    this
                );
            }

            DisposeEnemy(enemy);
            removeIds.Add(pair.Key);
        }

        foreach (int id in removeIds)
            enemies.Remove(id);
    }

    private static Vector3 Flat(Vector3 value)
    {
        value.y = 0f;
        return value;
    }

    private static uint MakeRandomSeed(int id)
    {
        uint value =
            unchecked((uint)id) ^
            0x9E3779B9u;

        return value == 0u
            ? 0xA341316Cu
            : value;
    }

    private static float RandomRange(
        Enemy enemy,
        float minimum,
        float maximum)
    {
        if (maximum <= minimum)
            return minimum;

        uint value = enemy.randomState;

        value ^= value << 13;
        value ^= value >> 17;
        value ^= value << 5;

        if (value == 0u)
            value = 0xA341316Cu;

        enemy.randomState = value;

        return Mathf.Lerp(
            minimum,
            maximum,
            (value & 0x00FFFFFFu) /
            16777216f
        );
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos || !navigation)
            return;

        foreach (Enemy enemy in enemies.Values)
        {
            if (!enemy.dormant || !enemy.root)
                continue;

            Gizmos.color = Color.cyan;

            Gizmos.DrawWireSphere(
                enemy.position + Vector3.up * 0.25f,
                0.35f
            );

            Vector3 previous = enemy.position;

            for (int i = enemy.routeIndex;
                 i < enemy.route.Count;
                 i++)
            {
                long key = enemy.route[i];

                int gx =
                    ZimboWorldNavigation.UnpackX(key);

                int gz =
                    ZimboWorldNavigation.UnpackZ(key);

                if (!navigation.TryGetNodePosition(
                    gx,
                    gz,
                    out Vector3 target))
                {
                    break;
                }

                Gizmos.color = Color.yellow;

                Gizmos.DrawLine(
                    previous + Vector3.up * 0.25f,
                    target + Vector3.up * 0.25f
                );

                previous = target;
            }

            if (enemy.hasGoal)
            {
                Gizmos.color = Color.green;

                Gizmos.DrawWireSphere(
                    enemy.goal + Vector3.up * 0.25f,
                    0.2f
                );
            }
        }
    }

    private void OnValidate()
    {
        discoveryInterval =
            Mathf.Max(0.05f, discoveryInterval);

        simulationInterval =
            Mathf.Max(0.02f, simulationInterval);

        maxSimulationStepsPerFrame =
            Mathf.Max(1, maxSimulationStepsPerFrame);

        wanderDistance =
            Mathf.Max(0.5f, wanderDistance);

        wanderPauseMin =
            Mathf.Max(0f, wanderPauseMin);

        wanderPauseMax =
            Mathf.Max(wanderPauseMin, wanderPauseMax);

        lastKnownFocusSeconds =
            Mathf.Max(0f, lastKnownFocusSeconds);

        planningSegmentDistance =
            Mathf.Max(2f, planningSegmentDistance);

        maxNewPathsPerStep =
            Mathf.Max(1, maxNewPathsPerStep);

        maxPathSearchNodes =
            Mathf.Max(64, maxPathSearchNodes);

        retryPathSeconds =
            Mathf.Max(0.1f, retryPathSeconds);

        edgeActivationDistance =
            Mathf.Max(0.5f, edgeActivationDistance);

        roamingChancePerSecond =
            Mathf.Clamp01(roamingChancePerSecond);

        boundaryCheckInterval =
            Mathf.Max(0.1f, boundaryCheckInterval);

        maxBoundarySearchesPerFrame =
            Mathf.Max(1, maxBoundarySearchesPerFrame);

        maxTransitionsPerFrame =
            Mathf.Max(1, maxTransitionsPerFrame);

        maxTransitionPathCells =
            Mathf.Max(4, maxTransitionPathCells);

        maxCrossingSeconds =
            Mathf.Max(0.5f, maxCrossingSeconds);

        wakeInteriorDistance =
            Mathf.Max(0.1f, wakeInteriorDistance);

        minimumDormantSecondsBeforeWake =
            Mathf.Max(
                0f,
                minimumDormantSecondsBeforeWake
            );

        boundaryCooldownAfterWake =
            Mathf.Max(0f, boundaryCooldownAfterWake);

        wakeFailureRetrySeconds =
            Mathf.Max(0.1f, wakeFailureRetrySeconds);

        wakeNavMeshDistance =
            Mathf.Max(0.1f, wakeNavMeshDistance);

        maxDormantSeconds =
            Mathf.Max(0f, maxDormantSeconds);
    }
}
