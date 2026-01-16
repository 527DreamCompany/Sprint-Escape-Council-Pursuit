using UnityEngine;
using System.Collections;

/// <summary>
/// NPC控制器 - 使用CharacterController实现NPC行为（游荡、追逐、避障）
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class NPCController : MonoBehaviour
{
    [Header("NPC设置")]
    public float wanderRadius = 50f; // 游荡范围（米）
    public float wanderCenterOffset = 0f; // 游荡中心偏移（相对于初始位置）
    
    [Header("检测设置")]
    public float detectionRange = 50f; // 检测玩家范围（米）
    public float chaseStopDistance = 2f; // 追逐停止距离（米）
    
    [Header("避障设置")]
    public float obstacleCheckDistance = 2f; // 障碍检测距离
    public float obstacleAvoidanceAngle = 45f; // 避障角度（度）
    public LayerMask obstacleLayer = -1; // 障碍物图层
    
    [Header("物理设置")]
    public float gravity = -9.81f; // 重力加速度
    public float groundCheckDistance = 0.1f; // 地面检测距离
    [Tooltip("游荡时的旋转速度（度/秒）")]
    public float wanderRotationSpeed = 5f; // 游荡时旋转速度
    [Tooltip("追逐时的旋转速度（度/秒），值越大转身越快，建议20-30")]
    public float chaseRotationSpeed = 25f; // 追逐时快速旋转速度
    
    [Header("音效设置")]
    [Tooltip("NPC脚步声音源，不指定则自动从当前物体获取或添加 AudioSource")]
    public AudioSource footstepAudioSource;
    [Tooltip("NPC脚步声音量倍数（默认6.0，比玩家脚步声更大）")]
    public float footstepVolumeMultiplier = 6.0f; // 默认比玩家脚步声大6倍
    [Tooltip("塑胶跑道（默认地面）上的走路脚步声剪辑列表")]
    public AudioClip[] trackWalkClips;
    [Tooltip("塑胶跑道（默认地面）上的跑步脚步声剪辑列表")]
    public AudioClip[] trackRunClips;
    [Tooltip("草地上的走路脚步声剪辑列表")]
    public AudioClip[] grassWalkClips;
    [Tooltip("草地上的跑步脚步声剪辑列表")]
    public AudioClip[] grassRunClips;
    [Tooltip("走路时两次脚步声之间的时间间隔（秒）")]
    public float walkFootstepInterval = 0.5f;
    [Tooltip("跑步时两次脚步声之间的时间间隔（秒）")]
    public float runFootstepInterval = 0.3f;
    [Tooltip("用于检测脚下地面的射线长度")]
    public float footstepGroundCheckDistance = 2f;
    [Tooltip("用于检测脚下地面的图层掩码")]
    public LayerMask footstepGroundLayerMask = ~0;
    [Tooltip("跑道中心位置（X, Z坐标），如果不指定则自动查找名为'ground'的对象")]
    public Vector3 trackCenter = Vector3.zero;
    [Tooltip("跑道内圈半径（米），标准400米跑道内圈半径约36.5米。小于此半径的区域为草地")]
    public float trackInnerRadius = 36.5f;
    
    private CharacterController controller;
    private Vector3 initialPosition; // 初始位置（游荡中心）
    private Transform playerTransform;
    private GameUIController gameUIController;
    
    // 动画系统
    private Animator animator;
    
    // NPC状态
    private NPCState currentState = NPCState.Wander;
    private int currentLap = 0; // 当前圈数（0-3）
    private float baseWalkSpeed = 5f; // 基础走路速度（与主角初始速度相等）
    private float gameDifficulty = 0f; // 游戏难度
    private float currentSpeed = 0f; // 当前速度
    
    // 移动相关
    private Vector3 velocity = Vector3.zero; // 移动速度
    private Vector3 moveDirection = Vector3.zero; // 移动方向
    private bool isGrounded = false; // 是否在地面上
    
    // 游荡相关
    private Vector3 wanderTarget;
    private float wanderTimer = 0f;
    private float wanderInterval = 3f; // 游荡间隔（秒）
    
    // 追逐相关
    private bool isChasing = false;
    
    // 脚步声计时
    private float footstepTimer = 0f;
    
    // 碰撞检测相关（防抖）
    private float lastCollisionTime = -1f; // 上次碰撞时间
    private float collisionCooldown = 1.5f; // 碰撞冷却时间（秒），确保每次碰撞只扣一次手机
    
    // 性能优化：更新频率控制
    [Header("性能设置")]
    [Tooltip("AI逻辑更新间隔（秒）。值越大性能越好，但响应越慢。建议：0.2-0.3秒（4个NPC时）")]
    public float updateInterval = 0.3f; // 每0.3秒更新一次AI逻辑（不是每帧）- 4个NPC时可以更频繁
    private float lastUpdateTime = 0f;
    private int npcIndex = 0; // NPC索引（用于错开更新）
    
    // 性能优化：降低动画更新频率
    private float animUpdateInterval = 0.1f; // 动画每0.1秒更新一次（4个NPC时可以更频繁）
    private float lastAnimUpdateTime = 0f;
    
    [Tooltip("是否启用此NPC（可以禁用部分NPC以提高性能）")]
    public bool isEnabled = true; // 可以禁用NPC以提高性能
    
    // 性能优化：缓存距离计算
    private float detectionRangeSqr; // 检测范围平方（避免开方）
    private float wanderRadiusSqr; // 游荡范围平方
    private float chaseStopDistanceSqr; // 追逐停止距离平方
    
    public enum NPCState
    {
        Wander,    // 游荡
        Chase,     // 追逐
        Return,    // 返回范围
        Paused     // 暂停（游戏完成后）
    }
    
    void Start()
    {
        // 安全检查1：如果这个对象是玩家，立即移除NPCController
        if (GetComponent<PlayerController>() != null || CompareTag("Player"))
        {
            Debug.LogWarning($"检测到玩家对象 {gameObject.name} 上有NPCController组件，正在自动移除...");
            Destroy(this);
            return;
        }
        
        // 安全检查2：如果这个对象是NPCManager，立即移除NPCController
        if (GetComponent<NPCManager>() != null || gameObject.name == "NPCManager" || gameObject.name.Contains("NPCManager"))
        {
            Debug.LogWarning($"检测到NPCManager对象 {gameObject.name} 上有NPCController组件，正在自动移除...");
            Destroy(this);
            return;
        }
        
        // 额外检查：如果对象名称是已知的玩家对象，也移除
        string objName = gameObject.name;
        if (objName == "npc_csl_00_character_01m_01" || objName.Contains("character_01m_01"))
        {
            // 如果名称匹配玩家对象，检查是否有PlayerController
            if (GetComponent<PlayerController>() != null || CompareTag("Player"))
            {
                Debug.LogWarning($"检测到玩家对象 {gameObject.name} 上有NPCController组件，正在自动移除...");
                Destroy(this);
                return;
            }
        }
        
        // 获取CharacterController组件
        controller = GetComponent<CharacterController>();
        if (controller == null)
        {
            controller = gameObject.AddComponent<CharacterController>();
        }
        
        // 设置CharacterController参数
        controller.height = 2f;
        controller.radius = 0.5f;
        controller.center = new Vector3(0, 1f, 0);
        
        // 确保有用于脚步声的音源
        if (footstepAudioSource == null)
        {
            footstepAudioSource = GetComponent<AudioSource>();
            if (footstepAudioSource == null)
            {
                footstepAudioSource = gameObject.AddComponent<AudioSource>();
                footstepAudioSource.playOnAwake = false;
                footstepAudioSource.loop = false;
                footstepAudioSource.spatialBlend = 1f;
            }
        }
        
        // 设置NPC脚步声音量（比玩家更大，让玩家能听到NPC的脚步声）
        if (footstepAudioSource != null)
        {
            footstepAudioSource.volume = Mathf.Clamp01(footstepVolumeMultiplier);
        }
        
        // 初始化跑道中心位置（如果未指定）
        if (trackCenter == Vector3.zero)
        {
            // 尝试查找名为"ground"的对象
            GameObject groundObj = GameObject.Find("ground");
            if (groundObj != null)
            {
                trackCenter = groundObj.transform.position;
            }
            // 如果找不到，使用原点作为默认中心（NPC不需要输出警告，因为玩家已经输出了）
        }
        
        // 获取Animator组件
        animator = GetComponent<Animator>();
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
            if (animator == null)
            {
                Debug.LogWarning($"NPCController: {gameObject.name} 未找到Animator组件，动画将不可用");
            }
        }
        
        // 记录初始位置
        initialPosition = transform.position;
        
        // 查找玩家
        PlayerController player = FindObjectOfType<PlayerController>();
        if (player != null)
        {
            playerTransform = player.transform;
            // 获取玩家初始速度作为NPC基础速度
            baseWalkSpeed = player.walkSpeed;
            
            // 自动从玩家复制脚步声设置（如果NPC的脚步声数组为空）
            CopyFootstepSettingsFromPlayer(player);
        }
        
        // 查找GameUIController
        gameUIController = FindObjectOfType<GameUIController>();
        
        // 性能优化：预计算距离平方（避免每帧开方）
        detectionRangeSqr = detectionRange * detectionRange;
        wanderRadiusSqr = wanderRadius * wanderRadius;
        chaseStopDistanceSqr = chaseStopDistance * chaseStopDistance;
        
        // 性能优化：错开NPC更新时间（避免所有NPC在同一帧更新）
        npcIndex = GetInstanceID() % 4; // 现在只有4个NPC，调整为4
        lastUpdateTime = Time.time + (npcIndex * updateInterval * 0.25f); // 错开更新时间（4个NPC平均分布）
        lastAnimUpdateTime = Time.time + (npcIndex * animUpdateInterval * 0.25f); // 错开动画更新时间
        
        // 开始游荡
        SetWanderTarget();
        
        Debug.Log($"NPCController初始化完成 - NPC: {gameObject.name}, 初始位置: {initialPosition}, 游荡范围: {wanderRadius}m, 基础速度: {baseWalkSpeed}, 玩家: {(playerTransform != null ? "找到" : "未找到")}, GameUIController: {(gameUIController != null ? "找到" : "未找到")}");
    }
    
    /// <summary>
    /// 从玩家复制脚步声设置（如果NPC的脚步声数组为空）
    /// </summary>
    void CopyFootstepSettingsFromPlayer(PlayerController player)
    {
        if (player == null) return;
        
        // 复制脚步声剪辑数组（只有当NPC的数组为空时才复制）
        if ((trackWalkClips == null || trackWalkClips.Length == 0) && 
            player.trackWalkClips != null && player.trackWalkClips.Length > 0)
        {
            trackWalkClips = new AudioClip[player.trackWalkClips.Length];
            System.Array.Copy(player.trackWalkClips, trackWalkClips, player.trackWalkClips.Length);
        }
        
        if ((trackRunClips == null || trackRunClips.Length == 0) && 
            player.trackRunClips != null && player.trackRunClips.Length > 0)
        {
            trackRunClips = new AudioClip[player.trackRunClips.Length];
            System.Array.Copy(player.trackRunClips, trackRunClips, player.trackRunClips.Length);
        }
        
        if ((grassWalkClips == null || grassWalkClips.Length == 0) && 
            player.grassWalkClips != null && player.grassWalkClips.Length > 0)
        {
            grassWalkClips = new AudioClip[player.grassWalkClips.Length];
            System.Array.Copy(player.grassWalkClips, grassWalkClips, player.grassWalkClips.Length);
        }
        
        if ((grassRunClips == null || grassRunClips.Length == 0) && 
            player.grassRunClips != null && player.grassRunClips.Length > 0)
        {
            grassRunClips = new AudioClip[player.grassRunClips.Length];
            System.Array.Copy(player.grassRunClips, grassRunClips, player.grassRunClips.Length);
        }
        
        // 复制时间间隔（使用玩家的默认值）
        if (walkFootstepInterval <= 0f)
        {
            walkFootstepInterval = player.walkFootstepInterval;
        }
        
        if (runFootstepInterval <= 0f)
        {
            runFootstepInterval = player.runFootstepInterval;
        }
        
        // 复制跑道设置（如果NPC未设置）
        if (trackCenter == Vector3.zero && player.trackCenter != Vector3.zero)
        {
            trackCenter = player.trackCenter;
        }
        
        if (trackInnerRadius <= 0f && player.trackInnerRadius > 0f)
        {
            trackInnerRadius = player.trackInnerRadius;
        }
        
        // 复制其他脚步声相关设置
        if (footstepGroundCheckDistance <= 0f && player.footstepGroundCheckDistance > 0f)
        {
            footstepGroundCheckDistance = player.footstepGroundCheckDistance;
        }
        
        if (footstepGroundLayerMask.value == ~0 && player.footstepGroundLayerMask.value != ~0)
        {
            footstepGroundLayerMask = player.footstepGroundLayerMask;
        }
        
        Debug.Log($"NPCController: {gameObject.name} 已从玩家复制脚步声设置，音量倍数: {footstepVolumeMultiplier}");
    }
    
    void Update()
    {
        // 性能优化：如果NPC被禁用，直接返回
        if (!isEnabled)
        {
            return;
        }
        
        // 性能优化：每帧都执行移动和动画（流畅），但AI逻辑降低频率
        float currentTime = Time.time;
        
        // 检查是否在地面上（每帧都需要，用于重力）
        CheckGrounded();
        
        // 应用移动（每帧都需要，保证流畅）
        ApplyMovement();
        
        // 处理脚步声
        HandleFootsteps();
        
        // 性能优化：降低动画更新频率（不是每帧都更新）
        if (currentTime - lastAnimUpdateTime >= animUpdateInterval)
        {
            UpdateAnimationParameters();
            lastAnimUpdateTime = currentTime;
        }
        
        // 性能优化：AI逻辑降低更新频率（不是每帧都更新）
        if (currentTime - lastUpdateTime < updateInterval)
        {
            return; // 还没到更新时间，跳过AI逻辑
        }
        lastUpdateTime = currentTime;
        
        // 缓存GameUIController（避免每帧查找）
        if (gameUIController == null)
        {
            gameUIController = FindObjectOfType<GameUIController>();
            if (gameUIController == null) return; // 如果找不到，直接返回
        }
        
        // 更新圈数和难度
        currentLap = gameUIController.GetCurrentLap();
        gameDifficulty = gameUIController.GetDifficulty();
        
        // 如果游戏已完成，暂停NPC
        if (gameUIController.IsGameCompleted())
        {
            if (currentState != NPCState.Paused)
            {
                SetState(NPCState.Paused);
            }
            return;
        }
        
        // 更新NPC速度（根据难度和圈数）
        UpdateNPCSpeed();
        
        // 根据当前圈数和状态更新行为
        switch (currentState)
        {
            case NPCState.Wander:
                HandleWander();
                break;
            case NPCState.Chase:
                HandleChase();
                break;
            case NPCState.Return:
                HandleReturn();
                break;
            case NPCState.Paused:
                // 暂停状态，不执行任何操作
                velocity = Vector3.zero;
                moveDirection = Vector3.zero;
                break;
        }
    }
    
    /// <summary>
    /// 检查是否在地面上
    /// </summary>
    void CheckGrounded()
    {
        // 使用CharacterController的isGrounded属性
        isGrounded = controller.isGrounded;
        
        // 如果在地面上，重置Y轴速度
        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f; // 轻微向下力，确保贴地
        }
    }
    
    /// <summary>
    /// 更新NPC速度（根据难度和圈数）
    /// </summary>
    void UpdateNPCSpeed()
    {
        float speedMultiplier = Mathf.Pow(2f, gameDifficulty); // 难度每+1，速度翻倍
        
        // 根据圈数决定速度
        if (currentLap == 0)
        {
            // 第一圈：走路速度
            currentSpeed = baseWalkSpeed * speedMultiplier;
        }
        else if (currentLap == 1)
        {
            // 第二圈：跑步速度（走路速度的2倍）
            currentSpeed = baseWalkSpeed * 2f * speedMultiplier;
        }
        else if (currentLap == 2)
        {
            // 第三圈：跑步速度（走路速度的2倍）
            currentSpeed = baseWalkSpeed * 2f * speedMultiplier;
        }
        else if (currentLap == 3)
        {
            // 第四圈：加速速度（走路速度的4倍，即跑步速度的2倍）
            currentSpeed = baseWalkSpeed * 4f * speedMultiplier;
        }
        else
        {
            // 默认：走路速度
            currentSpeed = baseWalkSpeed * speedMultiplier;
        }
    }
    
    /// <summary>
    /// 更新动画参数
    /// </summary>
    void UpdateAnimationParameters()
    {
        if (animator == null) return;
        
        // 计算水平速度（用于Speed参数）
        float horizontalSpeed = new Vector3(velocity.x, 0f, velocity.z).magnitude;
        animator.SetFloat("Speed", horizontalSpeed);
        
        // 根据圈数和状态设置跑步状态
        // 第一圈：走路（IsRunning = false）
        // 第二圈及以上：跑步（IsRunning = true）
        bool shouldRun = currentLap >= 1 && currentState != NPCState.Paused;
        animator.SetBool("IsRunning", shouldRun);
        
        // 设置是否在地面
        animator.SetBool("IsGrounded", isGrounded);
    }
    
    /// <summary>
    /// 处理游荡行为
    /// </summary>
    void HandleWander()
    {
        // 第一圈和第二圈：在范围内游荡
        if (currentLap < 2)
        {
            // 检查玩家是否在范围内（使用距离平方，避免开方）
            if (playerTransform != null)
            {
                Vector3 toPlayer = playerTransform.position - transform.position;
                toPlayer.y = 0f; // 忽略Y轴
                float distanceToPlayerSqr = toPlayer.sqrMagnitude;
                
                Vector3 playerToCenter = playerTransform.position - initialPosition;
                playerToCenter.y = 0f;
                float playerDistanceToCenterSqr = playerToCenter.sqrMagnitude;
                
                // 如果玩家在检测范围内，开始追逐
                if (distanceToPlayerSqr <= detectionRangeSqr && playerDistanceToCenterSqr <= detectionRangeSqr)
                {
                    // 玩家进入范围，开始追逐
                    SetState(NPCState.Chase);
                    return;
                }
            }
            
            // 检查是否超出范围（使用距离平方，避免开方）
            Vector3 toCenter = transform.position - initialPosition;
            toCenter.y = 0f;
            float distanceToCenterSqr = toCenter.sqrMagnitude;
            if (distanceToCenterSqr > wanderRadiusSqr)
            {
                // 超出范围，返回
                SetState(NPCState.Return);
                return;
            }
            
            // 游荡逻辑：在范围内随机游荡
            wanderTimer += updateInterval; // 使用updateInterval而不是Time.deltaTime
            Vector3 toTarget = wanderTarget - transform.position;
            toTarget.y = 0f;
            float distanceToTargetSqr = toTarget.sqrMagnitude;
            if (wanderTimer >= wanderInterval || distanceToTargetSqr < 1f)
            {
                SetWanderTarget();
                wanderTimer = 0f;
            }
            
            // 朝向游荡目标移动
            MoveTowards(wanderTarget);
        }
        else
        {
            // 第三圈和第四圈：全图追逐（不限制范围）
            if (playerTransform != null)
            {
                SetState(NPCState.Chase);
            }
        }
    }
    
    /// <summary>
    /// 处理追逐行为
    /// </summary>
    void HandleChase()
    {
        if (playerTransform == null)
        {
            SetState(NPCState.Wander);
            return;
        }
        
        // 使用距离平方，避免开方
        Vector3 toPlayer = playerTransform.position - transform.position;
        toPlayer.y = 0f;
        float distanceToPlayerSqr = toPlayer.sqrMagnitude;
        
        // 第一圈和第二圈：限制在范围内追逐
        if (currentLap < 2)
        {
            // 检查NPC是否超出范围（使用距离平方）
            Vector3 toCenter = transform.position - initialPosition;
            toCenter.y = 0f;
            float distanceToCenterSqr = toCenter.sqrMagnitude;
            if (distanceToCenterSqr > wanderRadiusSqr)
            {
                // NPC超出范围，返回
                SetState(NPCState.Return);
                return;
            }
            
            // 检查玩家是否在范围内（使用距离平方）
            Vector3 playerToCenter = playerTransform.position - initialPosition;
            playerToCenter.y = 0f;
            float playerDistanceToCenterSqr = playerToCenter.sqrMagnitude;
            if (playerDistanceToCenterSqr > detectionRangeSqr)
            {
                // 玩家跑出范围，停止追逐，返回游荡
                SetState(NPCState.Wander);
                return;
            }
        }
        
        // 追逐时始终面向玩家（快速转身）
        Vector3 lookDirection = toPlayer.normalized;
        if (lookDirection.magnitude > 0.1f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
            // 使用追逐时的快速旋转速度
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * chaseRotationSpeed);
        }
        
        // 如果距离玩家很近，停止移动（使用距离平方）
        if (distanceToPlayerSqr <= chaseStopDistanceSqr)
        {
            // 到达玩家位置，触发碰撞检测（扣手机）
            CheckPlayerCollision();
            moveDirection = Vector3.zero;
        }
        else
        {
            // 追逐玩家（但旋转已经在上面处理了）
            MoveTowards(playerTransform.position, false); // false表示不旋转，因为已经在上面旋转了
        }
    }
    
    /// <summary>
    /// 处理返回行为（返回游荡范围）
    /// </summary>
    void HandleReturn()
    {
        // 只在第一圈和第二圈需要返回范围
        if (currentLap >= 2)
        {
            // 第三圈和第四圈不需要返回，直接追逐
            SetState(NPCState.Chase);
            return;
        }
        
        // 计算返回目标（游荡中心）
        Vector3 returnTarget = initialPosition;
        
        // 朝向返回目标移动
        MoveTowards(returnTarget);
        
        // 检查是否已返回范围（使用距离平方）
        Vector3 toCenter = transform.position - initialPosition;
        toCenter.y = 0f;
        float distanceToCenterSqr = toCenter.sqrMagnitude;
        float returnRadiusSqr = wanderRadiusSqr * 0.64f; // 0.8 * 0.8 = 0.64
        if (distanceToCenterSqr <= returnRadiusSqr) // 返回80%范围时切换为游荡
        {
            SetState(NPCState.Wander);
        }
        
        // 如果玩家在范围内，可以开始追逐（使用距离平方）
        if (playerTransform != null)
        {
            Vector3 toPlayer = playerTransform.position - transform.position;
            toPlayer.y = 0f;
            float distanceToPlayerSqr = toPlayer.sqrMagnitude;
            
            Vector3 playerToCenter = playerTransform.position - initialPosition;
            playerToCenter.y = 0f;
            float playerDistanceToCenterSqr = playerToCenter.sqrMagnitude;
            
            if (distanceToPlayerSqr <= detectionRangeSqr && playerDistanceToCenterSqr <= detectionRangeSqr)
            {
                SetState(NPCState.Chase);
            }
        }
    }
    
    /// <summary>
    /// 朝向目标移动（带避障）
    /// </summary>
    /// <param name="target">目标位置</param>
    /// <param name="shouldRotate">是否旋转朝向移动方向（追逐时设为false，因为已经在HandleChase中旋转了）</param>
    void MoveTowards(Vector3 target, bool shouldRotate = true)
    {
        // 计算方向
        Vector3 direction = (target - transform.position);
        direction.y = 0f; // 忽略Y轴
        float distance = direction.magnitude;
        
        if (distance < 0.1f)
        {
            moveDirection = Vector3.zero;
            return;
        }
        
        direction.Normalize();
        
        // 避障检测
        Vector3 avoidDirection = AvoidObstacles(direction);
        
        // 使用避障后的方向
        moveDirection = avoidDirection * currentSpeed;
        
        // 旋转朝向移动方向（如果允许）- 游荡时使用较慢的旋转速度
        if (shouldRotate && moveDirection.magnitude > 0.1f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * wanderRotationSpeed);
        }
    }
    
    // 性能优化：避障检测缓存
    private float lastObstacleCheckTime = 0f;
    private float obstacleCheckInterval = 0.2f; // 每0.2秒检测一次障碍（4个NPC时可以更频繁）
    private Vector3 cachedAvoidDirection = Vector3.zero;
    private bool hasCachedDirection = false;
    
    /// <summary>
    /// 避障检测（性能优化：降低检测频率）
    /// </summary>
    Vector3 AvoidObstacles(Vector3 direction)
    {
        // 性能优化：只在移动时才检测障碍
        if (direction.magnitude < 0.1f) return direction;
        
        // 性能优化：降低避障检测频率（不是每次移动都检测）
        float currentTime = Time.time;
        if (currentTime - lastObstacleCheckTime < obstacleCheckInterval && hasCachedDirection)
        {
            return cachedAvoidDirection; // 使用缓存的避障方向
        }
        lastObstacleCheckTime = currentTime;
        
        // 前方检测（使用SphereCast提高检测准确性）
        RaycastHit hit;
        Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;
        
        // 使用SphereCast而不是Raycast，可以检测到更小的障碍物
        float sphereRadius = controller != null ? controller.radius : 0.5f;
        if (Physics.SphereCast(rayOrigin, sphereRadius * 0.8f, direction, out hit, obstacleCheckDistance, obstacleLayer))
        {
            // 排除玩家（玩家不应该被当作障碍物）
            if (hit.collider != null && (hit.collider.CompareTag("Player") || hit.collider.GetComponent<PlayerController>() != null))
            {
                // 玩家不是障碍物，继续原方向
                cachedAvoidDirection = direction;
                hasCachedDirection = true;
                return cachedAvoidDirection;
            }
            // 检测到障碍物，尝试左右避让
            Vector3 rightDirection = Quaternion.Euler(0, obstacleAvoidanceAngle, 0) * direction;
            Vector3 leftDirection = Quaternion.Euler(0, -obstacleAvoidanceAngle, 0) * direction;
            
            // 检查右侧
            RaycastHit rightHit;
            if (!Physics.SphereCast(rayOrigin, sphereRadius * 0.8f, rightDirection, out rightHit, obstacleCheckDistance, obstacleLayer))
            {
                cachedAvoidDirection = rightDirection.normalized;
                hasCachedDirection = true;
                return cachedAvoidDirection;
            }
            
            // 检查左侧
            RaycastHit leftHit;
            if (!Physics.SphereCast(rayOrigin, sphereRadius * 0.8f, leftDirection, out leftHit, obstacleCheckDistance, obstacleLayer))
            {
                cachedAvoidDirection = leftDirection.normalized;
                hasCachedDirection = true;
                return cachedAvoidDirection;
            }
            
            // 如果左右都有障碍，尝试后退
            Vector3 backDirection = -direction;
            RaycastHit backHit;
            if (!Physics.SphereCast(rayOrigin, sphereRadius * 0.8f, backDirection, out backHit, obstacleCheckDistance * 0.5f, obstacleLayer))
            {
                cachedAvoidDirection = backDirection.normalized;
                hasCachedDirection = true;
                return cachedAvoidDirection;
            }
            
            // 如果所有方向都有障碍，停止移动
            cachedAvoidDirection = Vector3.zero;
            hasCachedDirection = true;
            return cachedAvoidDirection;
        }
        
        // 没有障碍物，使用原方向
        cachedAvoidDirection = direction;
        hasCachedDirection = true;
        return cachedAvoidDirection;
    }
    
    /// <summary>
    /// 应用移动
    /// </summary>
    void ApplyMovement()
    {
        if (currentState == NPCState.Paused)
        {
            velocity = Vector3.zero;
            return;
        }
        
        // 应用水平移动
        velocity.x = moveDirection.x;
        velocity.z = moveDirection.z;
        
        // 应用重力
        velocity.y += gravity * Time.deltaTime;
        
        // 使用CharacterController移动
        controller.Move(velocity * Time.deltaTime);
    }
    
    /// <summary>
    /// 处理NPC脚步声
    /// </summary>
    void HandleFootsteps()
    {
        if (footstepAudioSource == null)
        {
            return;
        }
        
        // 暂停或未接地不播放脚步声
        if (currentState == NPCState.Paused || !isGrounded)
        {
            footstepTimer = 0f;
            return;
        }
        
        // 根据当前水平速度判断是否在移动
        Vector3 horizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);
        float horizontalSpeed = horizontalVelocity.magnitude;
        if (horizontalSpeed < 0.1f)
        {
            footstepTimer = 0f;
            return;
        }
        
        // 根据圈数判断是走路还是跑步：第一圈走路，第二圈及以上跑步
        bool isNPCRunning = currentLap >= 1;
        float interval = isNPCRunning ? runFootstepInterval : walkFootstepInterval;
        if (interval <= 0f)
        {
            interval = 0.3f;
        }
        
        footstepTimer += Time.deltaTime;
        if (footstepTimer < interval)
        {
            return;
        }
        footstepTimer = 0f;
        
        // 根据地形和移动状态获取脚步声
        AudioClip clip = GetCurrentFootstepClip(isNPCRunning);
        if (clip != null)
        {
            // 使用音量倍数播放脚步声（让NPC脚步声更明显）
            footstepAudioSource.PlayOneShot(clip, footstepVolumeMultiplier);
        }
    }
    
    /// <summary>
    /// 根据脚下地形和移动状态获取NPC脚步声剪辑
    /// </summary>
    AudioClip GetCurrentFootstepClip(bool isRunning)
    {
        bool onGrass = false;
        
        // 方法1：通过位置判断（标准400米跑道规格）
        // 计算NPC位置到跑道中心的水平距离
        Vector3 npcPos = transform.position;
        Vector3 centerPos = trackCenter;
        Vector3 horizontalOffset = new Vector3(npcPos.x - centerPos.x, 0f, npcPos.z - centerPos.z);
        float distanceToCenter = horizontalOffset.magnitude;
        
        // 如果距离小于跑道内圈半径，说明在中间草坪区域
        if (distanceToCenter < trackInnerRadius)
        {
            onGrass = true;
        }
        else
        {
            // 方法2：如果位置判断失败，尝试通过射线检测碰撞体名称（备用方案）
            RaycastHit hit;
            Vector3 origin = transform.position + Vector3.up * 0.3f;
            if (Physics.Raycast(origin, Vector3.down, out hit, footstepGroundCheckDistance, footstepGroundLayerMask))
            {
                if (hit.collider != null)
                {
                    // 检查碰撞体名称或GameObject名称是否包含"grass"（不区分大小写）
                    string colliderName = hit.collider.name.ToLower();
                    string gameObjectName = hit.collider.gameObject.name.ToLower();
                    if (colliderName.Contains("grass") || gameObjectName.Contains("grass") || 
                        colliderName.Contains("草坪") || gameObjectName.Contains("草坪") ||
                        colliderName.Contains("草地") || gameObjectName.Contains("草地"))
                    {
                        onGrass = true;
                    }
                }
            }
        }
        
        // 根据地形和移动状态选择对应的数组
        AudioClip[] sourceArray = null;
        if (onGrass)
        {
            sourceArray = isRunning ? grassRunClips : grassWalkClips;
        }
        else
        {
            sourceArray = isRunning ? trackRunClips : trackWalkClips;
        }
        
        if (sourceArray == null || sourceArray.Length == 0)
        {
            return null;
        }
        
        int index = Random.Range(0, sourceArray.Length);
        if (index < 0 || index >= sourceArray.Length)
        {
            return null;
        }
        
        return sourceArray[index];
    }
    
    /// <summary>
    /// 设置游荡目标
    /// </summary>
    void SetWanderTarget()
    {
        // 在游荡范围内随机选择一个点（确保在范围内）
        Vector2 randomCircle = Random.insideUnitCircle * wanderRadius;
        Vector3 randomPoint = initialPosition + new Vector3(randomCircle.x, 0f, randomCircle.y);
        
        // 使用射线检测找到地面位置
        RaycastHit hit;
        if (Physics.Raycast(randomPoint + Vector3.up * 10f, Vector3.down, out hit, 20f))
        {
            wanderTarget = hit.point;
        }
        else
        {
            // 如果找不到地面，使用随机点的Y坐标（保持当前高度）
            wanderTarget = randomPoint;
            wanderTarget.y = transform.position.y;
        }
    }
    
    /// <summary>
    /// 设置NPC状态
    /// </summary>
    public void SetState(NPCState newState)
    {
        if (currentState == newState) return;
        
        NPCState oldState = currentState;
        currentState = newState;
        
        switch (newState)
        {
            case NPCState.Wander:
                moveDirection = Vector3.zero;
                SetWanderTarget();
                isChasing = false;
                break;
            case NPCState.Chase:
                moveDirection = Vector3.zero;
                isChasing = true;
                break;
            case NPCState.Return:
                moveDirection = Vector3.zero;
                isChasing = false;
                break;
            case NPCState.Paused:
                velocity = Vector3.zero;
                moveDirection = Vector3.zero;
                isChasing = false;
                // 更新动画：停止移动
                if (animator != null)
                {
                    animator.SetFloat("Speed", 0f);
                    animator.SetBool("IsRunning", false);
                }
                break;
        }
    }
    
    /// <summary>
    /// 设置游荡中心（用于动态调整）
    /// </summary>
    public void SetWanderCenter(Vector3 center)
    {
        initialPosition = center;
    }
    
    /// <summary>
    /// 设置游荡范围
    /// </summary>
    public void SetWanderRadius(float radius)
    {
        wanderRadius = radius;
    }
    
    /// <summary>
    /// 获取当前状态
    /// </summary>
    public NPCState GetCurrentState()
    {
        return currentState;
    }
    
    /// <summary>
    /// 检查玩家碰撞（当NPC追到玩家时调用）
    /// </summary>
    void CheckPlayerCollision()
    {
        if (playerTransform == null) return;
        
        // 碰撞冷却时间检查（防止同一NPC多次触发）
        float currentTime = Time.time;
        if (lastCollisionTime >= 0f && (currentTime - lastCollisionTime) < collisionCooldown)
        {
            return; // 还在冷却时间内，不触发碰撞
        }
        
        // 获取玩家的PlayerPhoneSystem组件
        PlayerPhoneSystem phoneSystem = playerTransform.GetComponent<PlayerPhoneSystem>();
        if (phoneSystem == null)
        {
            // 如果玩家没有PlayerPhoneSystem，输出警告（应该由PlayerController自动添加）
            Debug.LogWarning($"NPC {gameObject.name}: 玩家对象 {playerTransform.name} 没有PlayerPhoneSystem组件！无法扣手机。");
            return;
        }
        
        // 如果玩家无敌，不扣手机
        if (phoneSystem != null && !phoneSystem.IsInvincible())
        {
            phoneSystem.OnNPCCollision();
            lastCollisionTime = currentTime; // 记录碰撞时间
            Debug.Log($"NPC {gameObject.name} 碰撞玩家，扣手机。剩余手机: {phoneSystem.GetPhoneCount()}");
        }
    }
    
#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        // 完全禁用运行时的Gizmos绘制以避免性能问题
        if (Application.isPlaying) return;
        
        // 绘制游荡范围
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(initialPosition, wanderRadius);
        
        // 绘制检测范围
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        
        // 绘制当前目标
        if (wanderTarget != Vector3.zero)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(wanderTarget, 0.5f);
            Gizmos.DrawLine(transform.position, wanderTarget);
        }
        
        // 绘制避障检测线
        if (moveDirection.magnitude > 0.1f)
        {
            Gizmos.color = Color.blue;
            Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;
            Gizmos.DrawRay(rayOrigin, moveDirection.normalized * obstacleCheckDistance);
        }
    }
#endif
}
