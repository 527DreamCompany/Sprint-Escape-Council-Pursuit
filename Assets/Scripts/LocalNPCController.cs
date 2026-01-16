using UnityEngine;
using FusionGame;

/// <summary>
/// 本地NPC控制器 - 不依赖网络，直接控制本地NPC
/// 只通过网络同步位置和状态数据
/// </summary>
public class LocalNPCController : MonoBehaviour
{
    [Header("控制设置")]
    public KeyCode switchNPCKey = KeyCode.C;
    public float npcSpeedBonus = 1.5f;
    
    [Header("移动设置")]
    public float walkSpeed = 5f;
    public float runSpeed = 8f;
    public float jumpSpeed = 8f;
    public float gravity = 20f;
    
    private GameObject[] availableNPCs;
    private int currentNPCIndex = 0;
    private GameObject currentNPC;
    private CharacterController currentNPCController;
    private Vector3 moveDirection = Vector3.zero;
    private bool isGrounded = false;
    private bool isStudentCouncil = false;
    
    // 网络同步数据（只同步这些关键数据）
    private Vector3 lastSyncedPosition;
    private float lastSyncedTime;
    private const float syncInterval = 0.1f; // 每0.1秒同步一次位置
    
    // 碰撞检测
    private float lastCollisionTime = -1f;
    private const float collisionCooldown = 1f; // 碰撞冷却时间（秒）
    
    void Start()
    {
        // 延迟检查角色，确保 PlayerPrefs 已经保存
        StartCoroutine(InitializeWithDelay());
    }
    
    System.Collections.IEnumerator InitializeWithDelay()
    {
        // 等待几帧，确保 PlayerPrefs 已经保存（从 FusionLobbyManager 或 FusionNetworkManager）
        yield return new WaitForSeconds(0.5f);
        
        // 多次尝试读取角色（因为 PlayerPrefs 可能在不同时机保存）
        int maxAttempts = 10;
        int attempt = 0;
        string roleStr = "";
        
        while (attempt < maxAttempts && string.IsNullOrEmpty(roleStr))
        {
            roleStr = PlayerPrefs.GetString("PlayerRole", "");
            if (string.IsNullOrEmpty(roleStr))
            {
                roleStr = PlayerPrefs.GetString("Player1Role", "");
                if (string.IsNullOrEmpty(roleStr))
                {
                    roleStr = PlayerPrefs.GetString("Player2Role", "");
                }
            }
            
            if (string.IsNullOrEmpty(roleStr))
            {
                attempt++;
                yield return new WaitForSeconds(0.1f);
            }
        }
        
        // 如果还是找不到，尝试从 FusionPlayer 读取
        if (string.IsNullOrEmpty(roleStr))
        {
            FusionPlayer localPlayer = FindObjectOfType<FusionPlayer>();
            if (localPlayer != null && localPlayer.Object != null && localPlayer.Object.HasInputAuthority)
            {
                if (localPlayer.Role == FusionPlayer.PlayerRole.StudentCouncil)
                {
                    roleStr = "StudentCouncil";
                    Debug.Log("LocalNPCController: 从 FusionPlayer 读取角色: StudentCouncil");
                }
                else
                {
                    roleStr = "Runner";
                    Debug.Log("LocalNPCController: 从 FusionPlayer 读取角色: Runner");
                }
            }
        }
        
        isStudentCouncil = (roleStr == "StudentCouncil");
        
        Debug.Log($"LocalNPCController: 角色检查完成 - roleStr: {roleStr}, isStudentCouncil: {isStudentCouncil}");
        
        if (!isStudentCouncil)
        {
            enabled = false;
            yield break;
        }
        
        // 延迟初始化NPC列表（确保场景对象都已加载）
        yield return new WaitForSeconds(0.2f);
        
        // 初始化NPC列表（多次尝试）
        int npcAttempts = 0;
        while ((availableNPCs == null || availableNPCs.Length == 0) && npcAttempts < 10)
        {
            RefreshNPCList();
            if (availableNPCs == null || availableNPCs.Length == 0)
            {
                npcAttempts++;
                yield return new WaitForSeconds(0.2f);
            }
        }
        
        // 切换到第一个NPC
        if (availableNPCs != null && availableNPCs.Length > 0)
        {
            SwitchToNPC(0);
            Debug.Log($"LocalNPCController: 初始化完成，控制NPC: {availableNPCs[0].name}");
        }
        else
        {
            Debug.LogError("LocalNPCController: 初始化失败，未找到任何可用的NPC！");
        }
    }
    
    void Update()
    {
        if (!isStudentCouncil) return;
        
        // 按C键切换NPC
        if (Input.GetKeyDown(switchNPCKey))
        {
            SwitchToNextNPC();
        }
        
        // 处理输入和控制
        if (currentNPC != null && currentNPCController != null)
        {
            HandleNPCInput();
        }
    }
    
    void FixedUpdate()
    {
        if (!isStudentCouncil || currentNPC == null || currentNPCController == null) return;
        
        // 更新移动
        UpdateNPCMovement();
        
        // 检测碰撞玩家（本地逻辑）
        CheckPlayerCollision();
        
        // 同步位置到网络（如果需要）
        SyncPositionToNetwork();
    }
    
    void CheckPlayerCollision()
    {
        if (currentNPC == null) return;
        
        // 查找玩家对象
        GameObject playerObj = GameObject.Find("npc_csl_00_character_01m_01");
        if (playerObj == null) return;
        
        // 检查距离（简单的碰撞检测）
        float distance = Vector3.Distance(currentNPC.transform.position, playerObj.transform.position);
        float collisionRadius = 2f; // 碰撞半径
        
        if (distance < collisionRadius)
        {
            // 碰撞冷却检查
            float currentTime = Time.time;
            if (lastCollisionTime >= 0f && (currentTime - lastCollisionTime) < collisionCooldown)
            {
                return; // 还在冷却时间内
            }
            
            // 获取玩家的PlayerPhoneSystem
            PlayerPhoneSystem phoneSystem = playerObj.GetComponent<PlayerPhoneSystem>();
            if (phoneSystem != null && !phoneSystem.IsInvincible())
            {
                // 本地扣手机
                // 注意：由于是本地逻辑，两边都会执行，但通过碰撞冷却可以避免重复扣除
                phoneSystem.OnNPCCollision();
                lastCollisionTime = currentTime;
                Debug.Log($"LocalNPCController: NPC {currentNPC.name} 碰撞玩家，扣手机。剩余手机: {phoneSystem.GetPhoneCount()}");
            }
        }
    }
    
    public void RefreshNPCList()
    {
        // 查找所有Student Union NPC（使用多种方法）
        string[] npcNames = { "Student Union 1", "Student Union 2", "Student Union 3", "Student Union 4" };
        System.Collections.Generic.List<GameObject> npcList = new System.Collections.Generic.List<GameObject>();
        
        // 方法1：直接通过名称查找
        foreach (string npcName in npcNames)
        {
            GameObject npc = GameObject.Find(npcName);
            if (npc != null && npc.activeSelf)
            {
                // 检查是否有CharacterController
                CharacterController cc = npc.GetComponent<CharacterController>();
                if (cc != null)
                {
                    npcList.Add(npc);
                    Debug.Log($"LocalNPCController: 通过名称找到NPC: {npcName}");
                }
            }
        }
        
        // 方法2：如果没找到，尝试通过根对象查找
        if (npcList.Count == 0)
        {
            GameObject[] allObjects = FindObjectsOfType<GameObject>();
            foreach (GameObject obj in allObjects)
            {
                if (obj != null && obj.activeSelf)
                {
                    foreach (string npcName in npcNames)
                    {
                        if (obj.name.Contains(npcName) || obj.name == npcName)
                        {
                            CharacterController cc = obj.GetComponent<CharacterController>();
                            if (cc != null && !npcList.Contains(obj))
                            {
                                npcList.Add(obj);
                                Debug.Log($"LocalNPCController: 通过搜索找到NPC: {obj.name}");
                            }
                        }
                    }
                }
            }
        }
        
        // 方法3：通过 FusionNPC 组件查找
        if (npcList.Count == 0)
        {
            FusionNPC[] fusionNPCs = FindObjectsOfType<FusionNPC>();
            foreach (FusionNPC fnpc in fusionNPCs)
            {
                if (fnpc != null && fnpc.gameObject != null && fnpc.gameObject.activeSelf)
                {
                    string objName = fnpc.gameObject.name;
                    foreach (string npcName in npcNames)
                    {
                        if (objName.Contains(npcName) || objName == npcName)
                        {
                            CharacterController cc = fnpc.GetComponent<CharacterController>();
                            if (cc != null && !npcList.Contains(fnpc.gameObject))
                            {
                                npcList.Add(fnpc.gameObject);
                                Debug.Log($"LocalNPCController: 通过FusionNPC找到NPC: {objName}");
                            }
                        }
                    }
                }
            }
        }
        
        availableNPCs = npcList.ToArray();
        Debug.Log($"LocalNPCController: 总共找到 {availableNPCs.Length} 个可用的NPC");
        
        // 如果还是没找到，输出调试信息
        if (availableNPCs.Length == 0)
        {
            Debug.LogWarning("LocalNPCController: 未找到任何NPC，场景中可能还没有加载NPC对象");
        }
    }
    
    void SwitchToNextNPC()
    {
        if (availableNPCs == null || availableNPCs.Length == 0)
        {
            RefreshNPCList();
        }
        
        if (availableNPCs == null || availableNPCs.Length == 0)
        {
            Debug.LogWarning("LocalNPCController: 没有可用的NPC");
            return;
        }
        
        currentNPCIndex = (currentNPCIndex + 1) % availableNPCs.Length;
        SwitchToNPC(currentNPCIndex);
    }
    
    void SwitchToNPC(int index)
    {
        if (availableNPCs == null || index < 0 || index >= availableNPCs.Length)
        {
            return;
        }
        
        currentNPC = availableNPCs[index];
        currentNPCIndex = index;
        currentNPCController = currentNPC.GetComponent<CharacterController>();
        
        if (currentNPCController != null)
        {
            isGrounded = currentNPCController.isGrounded;
            moveDirection = Vector3.zero;
            Debug.Log($"LocalNPCController: 切换到NPC: {currentNPC.name}");
        }
    }
    
    void HandleNPCInput()
    {
        // 获取输入
        Vector2 moveInput = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
        bool running = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        bool jump = Input.GetButtonDown("Jump");
        
        // 计算移动方向（相对于摄像头）
        Camera mainCam = Camera.main;
        if (mainCam == null) return;
        
        Vector3 forward = mainCam.transform.forward;
        Vector3 right = mainCam.transform.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();
        
        moveDirection = (forward * moveInput.y + right * moveInput.x).normalized;
        
        // 应用速度（带加成）
        float speed = running ? runSpeed : walkSpeed;
        speed *= npcSpeedBonus;
        moveDirection *= speed;
        
        // 跳跃
        if (jump && isGrounded)
        {
            moveDirection.y = jumpSpeed;
        }
    }
    
    void UpdateNPCMovement()
    {
        if (currentNPCController == null) return;
        
        // 更新isGrounded状态
        isGrounded = currentNPCController.isGrounded;
        
        // 检查游戏阶段限制（第一二圈不能自由移动）
        if (!CanMoveFreely())
        {
            // 限制在初始位置附近
            Vector3 initialPos = currentNPC.transform.position;
            Vector3 toCenter = currentNPC.transform.position - initialPos;
            toCenter.y = 0f;
            float distanceToCenter = toCenter.magnitude;
            
            if (distanceToCenter > 50f) // 游荡范围
            {
                // 超出范围，强制返回
                Vector3 returnDirection = (initialPos - currentNPC.transform.position).normalized;
                returnDirection.y = 0f;
                moveDirection = returnDirection * walkSpeed;
            }
        }
        
        // 核心修复：应用重力（确保跳跃功能正常）
        if (!isGrounded)
        {
            moveDirection.y -= gravity * Time.fixedDeltaTime;
        }
        else if (moveDirection.y < 0)
        {
            // 在地面上时，重置Y方向速度（防止持续下降）
            moveDirection.y = -0.1f; // 小的负值确保贴地
        }
        
        // 核心修复：确保CharacterController已激活且启用
        if (currentNPCController == null || !currentNPCController.enabled || !currentNPCController.gameObject.activeInHierarchy)
        {
            return; // CharacterController未激活，不执行移动
        }
        
        // 移动
        currentNPCController.Move(moveDirection * Time.fixedDeltaTime);
        
        // 更新isGrounded（移动后）
        isGrounded = currentNPCController.isGrounded;
        
        // 旋转朝向移动方向
        if (moveDirection.magnitude > 0.1f)
        {
            Vector3 lookDirection = moveDirection;
            lookDirection.y = 0f;
            if (lookDirection.magnitude > 0.1f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
                currentNPC.transform.rotation = Quaternion.Slerp(
                    currentNPC.transform.rotation, 
                    targetRotation, 
                    Time.fixedDeltaTime * 10f
                );
            }
        }
    }
    
    bool CanMoveFreely()
    {
        // 从 GameUIController 获取当前圈数
        GameUIController uiController = FindObjectOfType<GameUIController>();
        if (uiController != null)
        {
            int currentLap = uiController.GetCurrentLap();
            return currentLap >= 2; // 第三圈及以后可以自由移动
        }
        return true; // 如果找不到，默认允许移动
    }
    
    void SyncPositionToNetwork()
    {
        // 只同步位置到网络（如果需要网络同步）
        // 这里可以调用FusionNPC的RPC来同步位置
        if (currentNPC != null && Time.time - lastSyncedTime > syncInterval)
        {
            Vector3 currentPos = currentNPC.transform.position;
            
            // 如果位置变化超过阈值，同步到网络
            if (Vector3.Distance(currentPos, lastSyncedPosition) > 0.1f)
            {
                // 查找对应的FusionNPC组件并同步位置
                FusionNPC fusionNPC = currentNPC.GetComponent<FusionNPC>();
                if (fusionNPC != null && fusionNPC.Object != null && fusionNPC.Object.HasStateAuthority)
                {
                    // 直接设置位置（如果有权限）
                    // 或者通过RPC同步
                }
                
                lastSyncedPosition = currentPos;
                lastSyncedTime = Time.time;
            }
        }
    }
    
    /// <summary>
    /// 获取当前控制的NPC
    /// </summary>
    public GameObject GetCurrentNPC()
    {
        return currentNPC;
    }
    
    /// <summary>
    /// 获取当前控制的NPC索引
    /// </summary>
    public int GetCurrentNPCIndex()
    {
        return currentNPCIndex;
    }
}
