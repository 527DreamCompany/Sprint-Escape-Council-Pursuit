using UnityEngine;

/// <summary>
/// 玩家控制器 - 处理移动、视角、跳跃和体力系统
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("移动设置")]
    public float walkSpeed = 5f; // 行走速度
    public float runSpeed = 8f; // 跑步速度
    public float jumpHeight = 2f; // 跳跃高度
    public float gravity = -9.81f; // 重力加速度
    
    [Header("视角设置")]
    public Transform cameraTransform; // 摄像头Transform
    public float mouseSensitivity = 2f; // 鼠标灵敏度
    public float verticalRotationLimit = 80f; // 垂直视角限制（度）
    [Tooltip("奔跑时摄像机前移距离（米），用于避免角色穿模")]
    public float runCameraOffset = 0.3f; // 奔跑时摄像机前移距离
    [Tooltip("摄像机位置过渡速度")]
    public float cameraOffsetSmooth = 10f; // 摄像机位置过渡速度
    
    [Header("体力设置")]
    public float maxStamina = 100f; // 最大体力值（默认1点耐力 = 100体力）
    public float staminaRecoveryRate = 10f; // 体力回复速度（默认1点回复速度 = 每秒10体力）
    
    [Header("脚步声设置")]
    [Tooltip("玩家脚步声音源，不指定则自动从当前物体获取或添加 AudioSource")]
    public AudioSource footstepAudioSource;
    [Tooltip("玩家脚步声音量倍数（默认2.0，让脚步声更清晰）")]
    public float footstepVolumeMultiplier = 2.0f; // 玩家脚步声音量倍数
    [Tooltip("塑胶跑道（默认地面）上的走路脚步声剪辑列表")]
    public AudioClip[] trackWalkClips;
    [Tooltip("塑胶跑道（默认地面）上的跑步脚步声剪辑列表")]
    public AudioClip[] trackRunClips;
    [Tooltip("塑胶跑道（默认地面）上的跳跃落地声剪辑列表")]
    public AudioClip[] trackJumpClips;
    [Tooltip("草地上的走路脚步声剪辑列表")]
    public AudioClip[] grassWalkClips;
    [Tooltip("草地上的跑步脚步声剪辑列表")]
    public AudioClip[] grassRunClips;
    [Tooltip("草地上的跳跃落地声剪辑列表")]
    public AudioClip[] grassJumpClips;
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
    private Vector3 velocity;
    private float verticalRotation = 0f;
    private bool isGrounded;
    
    // 摄像机位置相关
    private Vector3 defaultCameraLocalPosition; // 默认摄像机本地位置
    private Vector3 targetCameraLocalPosition; // 目标摄像机本地位置
    private Vector3 currentCameraLocalPosition; // 当前摄像机本地位置
    
    // 脚步声计时
    private float footstepTimer = 0f;
    // 跳跃检测：记录上一帧的Y轴速度，用于检测落地
    private float previousVelocityY = 0f;
    private bool wasInAir = false;
    // 跑道中心位置（缓存）
    private Vector3 cachedTrackCenter = Vector3.zero;
    
    // 动画系统
    private Animator animator;
    
    // 体力系统
    private float currentStamina;
    private bool isRunning = false;
    private float staminaDrainRate = 10f; // 每秒消耗10体力（固定值，不随耐力变化）
    
    // 从商店系统读取的速度倍数
    private float speedMultiplier = 1f;
    // 从商店系统读取的跳跃高度倍数
    private float jumpHeightMultiplier = 1f;
    
    // 从商店系统读取的属性值
    private float staminaMultiplier = 1f; // 耐力倍数（从商店读取）
    private float recoveryMultiplier = 1f; // 回复速度倍数（从商店读取）
    
    void Start()
    {
        // 确保游戏时间正常
        Time.timeScale = 1f;
        
        controller = GetComponent<CharacterController>();
        
        // 如果没有CharacterController，添加一个
        if (controller == null)
        {
            controller = gameObject.AddComponent<CharacterController>();
            Debug.Log("PlayerController: 自动添加了CharacterController组件");
        }
        
        // 设置CharacterController的基本参数
        controller.height = 2f;
        controller.radius = 0.5f;
        controller.center = new Vector3(0, 1f, 0);
        
        // 确保有用于脚步声的音源（检查所有AudioSource，避免被其他组件覆盖）
        AudioSource[] allAudioSources = GetComponents<AudioSource>();
        if (footstepAudioSource == null)
        {
            // 如果Inspector中未指定，尝试查找现有的AudioSource
            if (allAudioSources.Length > 0)
            {
                // 使用第一个AudioSource（通常是脚步声的）
                footstepAudioSource = allAudioSources[0];
            }
            else
            {
                // 如果没有，创建一个新的
                footstepAudioSource = gameObject.AddComponent<AudioSource>();
                footstepAudioSource.playOnAwake = false;
                footstepAudioSource.loop = false;
                footstepAudioSource.spatialBlend = 1f; // 3D 声音
            }
        }
        
        // 设置玩家脚步声音量（使用音量倍数）
        if (footstepAudioSource != null)
        {
            footstepAudioSource.volume = Mathf.Clamp01(footstepVolumeMultiplier);
        }
        else
        {
            // 如果Inspector中已指定，确保它存在
            bool found = false;
            foreach (AudioSource source in allAudioSources)
            {
                if (source == footstepAudioSource)
                {
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                // 如果指定的AudioSource不存在，创建一个新的
                footstepAudioSource = gameObject.AddComponent<AudioSource>();
                footstepAudioSource.playOnAwake = false;
                footstepAudioSource.loop = false;
                footstepAudioSource.spatialBlend = 1f;
            }
        }
        
        // 初始化跑道中心位置
        if (trackCenter == Vector3.zero)
        {
            // 尝试查找名为"ground"的对象
            GameObject groundObj = GameObject.Find("ground");
            if (groundObj != null)
            {
                cachedTrackCenter = groundObj.transform.position;
                Debug.Log($"PlayerController: 自动找到ground对象，跑道中心位置: {cachedTrackCenter}");
            }
            else
            {
                // 如果找不到，使用原点作为默认中心
                cachedTrackCenter = Vector3.zero;
                Debug.LogWarning("PlayerController: 未找到ground对象，使用原点(0,0,0)作为跑道中心。如果跑道中心不在原点，请在Inspector中手动设置Track Center。");
            }
        }
        else
        {
            cachedTrackCenter = trackCenter;
        }
        
        // 确保有Trigger Collider用于节点检测（CharacterController不会触发OnTriggerEnter）
        Collider[] colliders = GetComponents<Collider>();
        bool hasTriggerCollider = false;
        foreach (Collider col in colliders)
        {
            if (!(col is CharacterController) && col.isTrigger)
            {
                hasTriggerCollider = true;
                break;
            }
        }
        
        if (!hasTriggerCollider)
        {
            // 添加一个CapsuleCollider作为Trigger，用于节点检测
            CapsuleCollider triggerCollider = GetComponent<CapsuleCollider>();
            if (triggerCollider == null)
            {
                triggerCollider = gameObject.AddComponent<CapsuleCollider>();
            }
            
            // 设置Trigger Collider的参数（稍微大一点，确保能触发）
            triggerCollider.height = controller.height * 1.2f;
            triggerCollider.radius = controller.radius * 1.2f;
            triggerCollider.center = controller.center;
            triggerCollider.isTrigger = true;
            
            Debug.Log($"PlayerController: 已添加Trigger Collider用于节点检测");
        }
        
        // 确保玩家对象有Player标签（而不是NPC标签）
        if (!gameObject.CompareTag("Player"))
        {
            try
            {
                gameObject.tag = "Player";
                Debug.Log($"PlayerController: 已设置Player标签");
            }
            catch
            {
                Debug.LogWarning($"PlayerController: 无法设置Player标签，请手动在Inspector中设置");
            }
        }
        
        // 如果被错误地标记为NPC，移除NPC标签
        if (gameObject.CompareTag("NPC"))
        {
            try
            {
                gameObject.tag = "Player";
                Debug.LogWarning($"PlayerController: 检测到玩家对象被错误标记为NPC，已更正为Player标签");
            }
            catch
            {
                Debug.LogError($"PlayerController: 玩家对象被错误标记为NPC，且无法自动更正！请手动在Inspector中将Tag改为Player");
            }
        }
        
        Debug.Log($"PlayerController: CharacterController已初始化 - 位置: {transform.position}, Tag: {gameObject.tag}");
        
        // 锁定鼠标光标
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        
        // 初始化体力
        LoadPlayerStats();
        // 开始游戏时体力回满（不加载保存的体力值）
        currentStamina = maxStamina;
        
        Debug.Log($"体力系统初始化 - 最大体力: {maxStamina:F1}, 当前体力: {currentStamina:F1} (已回满), 消耗速度: {staminaDrainRate:F1}/秒, 回复速度: {staminaRecoveryRate:F1}/秒");
        
        // 如果没有指定摄像头，尝试查找主摄像头或子对象中的摄像头
        if (cameraTransform == null)
        {
            // 优先查找子对象中的Camera（因为你的摄像头是角色的子对象）
            Camera childCam = GetComponentInChildren<Camera>();
            if (childCam != null)
            {
                cameraTransform = childCam.transform;
                Debug.Log($"PlayerController: 找到子对象Camera: {childCam.name}");
            }
            else
            {
                // 如果没有子对象Camera，查找Main Camera
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    cameraTransform = mainCam.transform;
                    Debug.Log($"PlayerController: 找到Main Camera: {mainCam.name}");
                }
                else
                {
                    Debug.LogWarning("PlayerController: 未找到Camera！视角控制将不可用，但移动应该正常。");
                }
            }
        }
        else
        {
            Debug.Log($"PlayerController: 使用指定的Camera: {cameraTransform.name}");
        }
        
        // 初始化摄像机位置
        if (cameraTransform != null)
        {
            defaultCameraLocalPosition = cameraTransform.localPosition;
            currentCameraLocalPosition = defaultCameraLocalPosition;
            targetCameraLocalPosition = defaultCameraLocalPosition;
        }
        
        // 获取Animator组件（如果存在）
        animator = GetComponent<Animator>();
        if (animator == null)
        {
            Debug.LogWarning("PlayerController: 未找到Animator组件。如果需要动画，请添加Animator组件并设置Animator Controller。");
        }
        
        // 确保有PlayerPhoneSystem组件（用于管理手机数量和碰撞检测）
        PlayerPhoneSystem phoneSystem = GetComponent<PlayerPhoneSystem>();
        if (phoneSystem == null)
        {
            phoneSystem = gameObject.AddComponent<PlayerPhoneSystem>();
            Debug.Log("PlayerController: 已自动添加PlayerPhoneSystem组件");
        }
        
        Debug.Log($"PlayerController: 初始化完成 - Time.timeScale = {Time.timeScale}");
    }
    
    void Update()
    {
        // 如果游戏暂停，不处理输入
        if (Time.timeScale == 0f)
        {
            return;
        }
        
        // 确保CharacterController存在
        if (controller == null)
        {
            controller = GetComponent<CharacterController>();
            if (controller == null)
            {
                controller = gameObject.AddComponent<CharacterController>();
                Debug.LogWarning("PlayerController: Update中重新添加了CharacterController");
            }
        }
        
        // 检查是否在地面上
        isGrounded = controller.isGrounded;
        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f; // 轻微向下力，确保贴地
        }
        
        // 处理鼠标视角（即使摄像头为空也不影响移动）
        HandleMouseLook();
        
        // 处理移动
        HandleMovement();
        
        // 处理跳跃
        HandleJump();
        
        // 处理跑步和体力
        HandleRunning();
        
        // 处理摄像机位置（奔跑时前移）
        HandleCameraPosition();
        
        // 应用重力
        velocity.y += gravity * Time.deltaTime;
        
        // 应用移动
        Vector3 moveDelta = velocity * Time.deltaTime;
        controller.Move(moveDelta);
        
        // 更新动画参数
        UpdateAnimationParameters();
        
        // 处理脚步声（在移动后处理，以便检测落地）
        HandleFootsteps();
        
        // 更新上一帧的速度（用于检测落地）
        previousVelocityY = velocity.y;
        wasInAir = !isGrounded;
    }
    
    /// <summary>
    /// 处理玩家脚步声
    /// </summary>
    void HandleFootsteps()
    {
        if (footstepAudioSource == null)
        {
            return;
        }
        
        // 检测是否刚落地（从空中落到地面）
        bool justLanded = wasInAir && isGrounded && previousVelocityY < -1f;
        if (justLanded)
        {
            // 播放跳跃落地声（使用音量倍数）
            AudioClip jumpClip = GetJumpFootstepClip();
            if (jumpClip != null)
            {
                footstepAudioSource.PlayOneShot(jumpClip, footstepVolumeMultiplier);
            }
            footstepTimer = 0f; // 重置计时器
            return;
        }
        
        // 只有在地面上才播放脚步声
        if (!isGrounded)
        {
            footstepTimer = 0f;
            return;
        }
        
        // 水平速度太小则不播放
        Vector3 horizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);
        float horizontalSpeed = horizontalVelocity.magnitude;
        if (horizontalSpeed < 0.1f)
        {
            footstepTimer = 0f;
            return;
        }
        
        // 根据是否在跑步选择不同间隔
        float interval = isRunning ? runFootstepInterval : walkFootstepInterval;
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
        
        // 根据走路/跑步状态获取脚步声（使用音量倍数）
        AudioClip clip = GetWalkRunFootstepClip();
        if (clip != null)
        {
            footstepAudioSource.PlayOneShot(clip, footstepVolumeMultiplier);
        }
    }
    
    /// <summary>
    /// 根据脚下地形和移动状态获取走路/跑步脚步声剪辑
    /// </summary>
    AudioClip GetWalkRunFootstepClip()
    {
        bool onGrass = false;
        
        // 方法1：通过位置判断（标准400米跑道规格）
        // 计算玩家位置到跑道中心的水平距离
        Vector3 playerPos = transform.position;
        Vector3 centerPos = cachedTrackCenter;
        Vector3 horizontalOffset = new Vector3(playerPos.x - centerPos.x, 0f, playerPos.z - centerPos.z);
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
    /// 根据脚下地形获取跳跃落地声剪辑
    /// </summary>
    AudioClip GetJumpFootstepClip()
    {
        bool onGrass = false;
        
        // 方法1：通过位置判断（标准400米跑道规格）
        // 计算玩家位置到跑道中心的水平距离
        Vector3 playerPos = transform.position;
        Vector3 centerPos = cachedTrackCenter;
        Vector3 horizontalOffset = new Vector3(playerPos.x - centerPos.x, 0f, playerPos.z - centerPos.z);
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
        
        AudioClip[] sourceArray = onGrass ? grassJumpClips : trackJumpClips;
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
    /// 更新动画参数
    /// </summary>
    void UpdateAnimationParameters()
    {
        if (animator == null) return;
        
        // 计算水平速度（用于Speed参数）
        float horizontalSpeed = new Vector3(velocity.x, 0f, velocity.z).magnitude;
        animator.SetFloat("Speed", horizontalSpeed);
        
        // 设置跑步状态
        animator.SetBool("IsRunning", isRunning);
        
        // 设置是否在地面
        animator.SetBool("IsGrounded", isGrounded);
        
        // 跳跃触发（在HandleJump中设置）
    }
    
    /// <summary>
    /// 处理摄像机位置（奔跑时前移，避免穿模）
    /// </summary>
    void HandleCameraPosition()
    {
        if (cameraTransform == null) return;
        
        // 根据是否在奔跑设置目标位置
        if (isRunning)
        {
            // 奔跑时，摄像机往前移动
            targetCameraLocalPosition = defaultCameraLocalPosition + Vector3.forward * runCameraOffset;
        }
        else
        {
            // 非奔跑时，恢复到默认位置
            targetCameraLocalPosition = defaultCameraLocalPosition;
        }
        
        // 平滑过渡到目标位置
        currentCameraLocalPosition = Vector3.Lerp(
            currentCameraLocalPosition,
            targetCameraLocalPosition,
            cameraOffsetSmooth * Time.deltaTime
        );
        
        // 应用位置
        cameraTransform.localPosition = currentCameraLocalPosition;
    }
    
    /// <summary>
    /// 处理鼠标视角
    /// </summary>
    void HandleMouseLook()
    {
        // 核心修复：如果摄像头为空，尝试再次查找（确保Runner摄像机能正常工作）
        if (cameraTransform == null)
        {
            // 优先查找子对象中的Camera（因为你的摄像头是角色的子对象）
            Camera childCam = GetComponentInChildren<Camera>();
            if (childCam != null)
            {
                cameraTransform = childCam.transform;
                Debug.Log($"[关键] PlayerController: 找到子对象Camera: {childCam.name}");
            }
            else
            {
                // 如果没有子对象Camera，查找Main Camera
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    cameraTransform = mainCam.transform;
                    Debug.Log($"[关键] PlayerController: 找到Main Camera: {mainCam.name}");
                }
            }
            
            // 如果还是找不到，直接返回（不影响移动）
            if (cameraTransform == null)
            {
                Debug.LogWarning("[关键] PlayerController: 未找到Camera，视角控制将不可用");
                return;
            }
        }
        
        // 核心修复：确保Camera是激活和启用的
        Camera cam = cameraTransform.GetComponent<Camera>();
        if (cam != null)
        {
            if (!cam.enabled)
            {
                cam.enabled = true;
                Debug.Log("[关键] PlayerController: 已启用Camera");
            }
            if (!cam.gameObject.activeSelf)
            {
                cam.gameObject.SetActive(true);
                Debug.Log("[关键] PlayerController: 已激活Camera GameObject");
            }
        }
        
        // 获取鼠标输入
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;
        
        // 水平旋转（玩家身体）
        transform.Rotate(Vector3.up * mouseX);
        
        // 垂直旋转（摄像头）- 使用localRotation确保相对于父对象旋转
        verticalRotation -= mouseY;
        verticalRotation = Mathf.Clamp(verticalRotation, -verticalRotationLimit, verticalRotationLimit);
        cameraTransform.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);
    }
    
    /// <summary>
    /// 处理移动
    /// </summary>
    void HandleMovement()
    {
        // 获取输入
        float horizontal = Input.GetAxis("Horizontal"); // A/D
        float vertical = Input.GetAxis("Vertical"); // W/S
        
        // 计算移动方向（相对于玩家朝向）
        Vector3 move = transform.right * horizontal + transform.forward * vertical;
        move.Normalize();
        
        // 速度倍数只应用到走路速度，奔跑速度固定为走路速度的2倍
        float finalWalkSpeed = walkSpeed * speedMultiplier;
        float finalRunSpeed = finalWalkSpeed * 2f; // 奔跑速度 = 走路速度 * 2
        float speed = isRunning ? finalRunSpeed : finalWalkSpeed;
        
        // 应用移动（保持Y轴速度用于重力和跳跃）
        Vector3 horizontalVelocity = move * speed;
        velocity.x = horizontalVelocity.x;
        velocity.z = horizontalVelocity.z;
        
        // 如果没有任何输入，停止水平移动
        if (Mathf.Abs(horizontal) < 0.01f && Mathf.Abs(vertical) < 0.01f)
        {
            velocity.x = 0f;
            velocity.z = 0f;
        }
    }
    
    /// <summary>
    /// 处理跳跃
    /// </summary>
    void HandleJump()
    {
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            // 应用跳跃高度倍数
            float finalJumpHeight = jumpHeight * jumpHeightMultiplier;
            velocity.y = Mathf.Sqrt(finalJumpHeight * -2f * gravity);
            
            // 触发跳跃动画
            if (animator != null)
            {
                animator.SetTrigger("Jump");
            }
        }
    }
    
    /// <summary>
    /// 处理跑步和体力系统
    /// </summary>
    void HandleRunning()
    {
        // 检测是否按下Shift键
        bool wantsToRun = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        
        // 如果按下Shift且有体力，可以跑步
        if (wantsToRun && currentStamina > 0f)
        {
            if (!isRunning)
            {
                isRunning = true;
            }
            
            // 消耗体力
            currentStamina -= staminaDrainRate * Time.deltaTime;
            currentStamina = Mathf.Max(0f, currentStamina);
            
            // 如果体力耗尽，停止跑步
            if (currentStamina <= 0f)
            {
                isRunning = false;
            }
        }
        else
        {
            // 松开Shift键，停止跑步
            if (isRunning)
            {
                isRunning = false;
            }
            
            // 只有在非跑步状态且松开Shift键时才恢复体力
            // 重要：必须同时满足 !isRunning 和 !wantsToRun（松开Shift）
            if (!isRunning && !wantsToRun && currentStamina < maxStamina)
            {
                currentStamina += staminaRecoveryRate * Time.deltaTime;
                currentStamina = Mathf.Min(maxStamina, currentStamina);
            }
        }
    }
    
    /// <summary>
    /// 从商店系统加载玩家属性
    /// </summary>
    void LoadPlayerStats()
    {
        // 优先从PlayerPrefs加载（因为游戏场景中可能没有ShopController）
        LoadStaminaFromPlayerPrefs();
        
        // 如果游戏场景中有ShopController，也可以从它读取（实时更新）
        ShopController shopController = FindObjectOfType<ShopController>();
        if (shopController != null && shopController.shopItems != null && shopController.shopItems.Count >= 3)
        {
            // 第一个物品是速度（索引0）
            if (shopController.shopItems.Count > 0)
            {
                float speedValue = shopController.shopItems[0].currentValue;
                speedMultiplier = speedValue;
            }
            
            // 第二个物品是耐力（索引1）
            if (shopController.shopItems.Count > 1)
            {
                float staminaValue = shopController.shopItems[1].currentValue;
                maxStamina = staminaValue * 100f; // 1点耐力 = 100体力值
                staminaMultiplier = staminaValue;
            }
            
            // 第三个物品是回复速度（索引2）
            if (shopController.shopItems.Count > 2)
            {
                float recoveryValue = shopController.shopItems[2].currentValue;
                staminaRecoveryRate = recoveryValue * 10f; // 1点回复速度 = 每秒10体力值，每+0.2就+2
                recoveryMultiplier = recoveryValue;
            }
        }
    }
    
    /// <summary>
    /// 从PlayerPrefs加载耐力数据
    /// </summary>
    void LoadStaminaFromPlayerPrefs()
    {
        // 从PlayerPrefs读取速度值（第一个商店物品，索引0）
        float speedValue = PlayerPrefs.GetFloat("ShopItem_0_Value", 1.0f);
        speedMultiplier = speedValue;
        
        // 从PlayerPrefs读取耐力值（第二个商店物品，索引1）
        float staminaValue = PlayerPrefs.GetFloat("ShopItem_1_Value", 1.0f);
        maxStamina = staminaValue * 100f; // 1点耐力 = 100体力值，默认100体力
        staminaMultiplier = staminaValue;
        
        // 从PlayerPrefs读取回复速度值（第三个商店物品，索引2）
        float recoveryValue = PlayerPrefs.GetFloat("ShopItem_2_Value", 1.0f);
        staminaRecoveryRate = recoveryValue * 10f; // 1点回复速度 = 每秒10体力值，每+0.2就+2
        recoveryMultiplier = recoveryValue;
        
        // 从PlayerPrefs读取跳跃高度值（第五个商店物品，索引4）
        float jumpValue = PlayerPrefs.GetFloat("ShopItem_4_Value", 1.0f);
        jumpHeightMultiplier = jumpValue;
        
        Debug.Log($"从PlayerPrefs加载 - 速度倍数: {speedValue:F1}, 耐力值: {staminaValue:F1}, 最大体力: {maxStamina:F1}, 回复速度: {staminaRecoveryRate:F1}/秒, 消耗速度: {staminaDrainRate:F1}/秒, 跳跃高度倍数: {jumpValue:F1}");
    }
    
    /// <summary>
    /// 获取当前体力百分比（0-1）
    /// </summary>
    public float GetStaminaPercentage()
    {
        return maxStamina > 0 ? currentStamina / maxStamina : 0f;
    }
    
    /// <summary>
    /// 获取当前体力值
    /// </summary>
    public float GetCurrentStamina()
    {
        return currentStamina;
    }
    
    /// <summary>
    /// 获取最大体力值
    /// </summary>
    public float GetMaxStamina()
    {
        return maxStamina;
    }
    
    /// <summary>
    /// 是否正在跑步
    /// </summary>
    public bool IsRunning()
    {
        return isRunning;
    }
    
    /// <summary>
    /// 刷新玩家属性（当商店升级后调用）
    /// </summary>
    public void RefreshPlayerStats()
    {
        float oldMaxStamina = maxStamina;
        LoadPlayerStats();
        
        // 如果最大体力值增加了，按比例增加当前体力值
        if (maxStamina > oldMaxStamina && oldMaxStamina > 0)
        {
            float staminaRatio = currentStamina / oldMaxStamina;
            currentStamina = maxStamina * staminaRatio;
        }
        // 如果最大体力值减少了，确保当前体力值不超过新的最大值
        else if (maxStamina < oldMaxStamina)
        {
            currentStamina = Mathf.Min(currentStamina, maxStamina);
        }
    }
    
    /// <summary>
    /// 刷新跳跃高度（当商店升级后调用）
    /// </summary>
    public void RefreshJumpHeight()
    {
        float jumpValue = PlayerPrefs.GetFloat("ShopItem_4_Value", 1.0f);
        jumpHeightMultiplier = jumpValue;
        Debug.Log($"刷新跳跃高度倍数: {jumpValue:F1}");
    }
    
    void OnApplicationFocus(bool hasFocus)
    {
        // 如果游戏暂停，不处理鼠标锁定
        if (Time.timeScale == 0f)
        {
            return;
        }
        
        // 当窗口失去焦点时，解锁鼠标
        if (!hasFocus)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            // 只有在游戏运行时才锁定鼠标
            if (Time.timeScale > 0f)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }
    
    void OnApplicationPause(bool pauseStatus)
    {
        // 保存当前体力值
        if (pauseStatus)
        {
            PlayerPrefs.SetFloat("PlayerCurrentStamina", currentStamina);
            PlayerPrefs.Save();
        }
    }
    
    void OnDestroy()
    {
        // 保存当前体力值
        PlayerPrefs.SetFloat("PlayerCurrentStamina", currentStamina);
        PlayerPrefs.Save();
    }
}

