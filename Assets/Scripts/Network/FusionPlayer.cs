using UnityEngine;
using Fusion;
using System.Collections.Generic;
using FusionGame;

namespace FusionGame
{
/// <summary>
/// Fusion 网络玩家控制器 - 同步玩家移动和角色
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FusionPlayer : NetworkBehaviour
{
    public enum PlayerRole
    {
        Runner = 0,
        StudentCouncil = 1
    }

    [Networked] public PlayerRole Role { get; set; } = PlayerRole.Runner;
    // StudentCouncil专属：当前控制的NPC索引（网络同步）
    [Networked]
    public int ControlledNPCIndex { get; set; } = -1; // -1表示未控制任何NPC
    
    // 缓存上一次的ControlledNPCIndex，用于检测变化
    private int lastControlledNPCIndex = -1;
    [Networked] public int CurrentLap { get; set; } = 0;

    [Header("移动设置")]
    public float walkSpeed = 5f;
    public float runSpeed = 8f;
    public float jumpSpeed = 8f;
    public float gravity = 20f;

    [Header("学生会NPC控制")]
    public KeyCode switchNPCKey = KeyCode.C;
    public float npcSpeedBonus = 1.5f;

    private CharacterController controller;
    private Vector3 moveDirection = Vector3.zero;
    private bool isRunning = false;
    private bool isGrounded = false;

    // 引用原有的 PlayerController（如果存在）
    private PlayerController playerController;
    
    // NPC列表缓存（避免重复查找）
    private List<FusionNPC> cachedNPCs = new List<FusionNPC>();
    private HashSet<string> lastCachedNPCs = new HashSet<string>(); // 跟踪已缓存的NPC名称，避免重复日志
    private float lastNPCRefreshTime = 0f;
    private const float NPCRefreshInterval = 2f; // 每2秒刷新一次NPC列表

    // 缓存本地玩家槽位（避免重复计算）
    private int localPlayerSlot = -1;
    
    // 防止OnInputAuthorityAssigned重复调用
    private bool isInitializing = false;
    
    public override void Spawned()
    {
        FileLogger.Log($"[关键] FusionPlayer: Spawned - 对象: {gameObject.name}, HasInputAuthority: {Object.HasInputAuthority}, InputAuthority: {Object.InputAuthority}");
        
        // 先获取组件，用于后续检查
        controller = GetComponent<CharacterController>();
        playerController = GetComponent<PlayerController>();
        
        // 核心修复：检查是否有NetworkRunner（联机模式）
        // 如果没有NetworkRunner（单人游戏），直接禁用FusionPlayer，让原有的PlayerController正常工作
        // 使用FusionNetworkManager.Instance来检查，更可靠
        if (Object == null || Object.Runner == null || !Object.Runner.IsRunning)
        {
            // 额外检查：如果FusionNetworkManager不存在或Runner未运行，说明是单人游戏
            FusionNetworkManager networkManager = FusionNetworkManager.Instance;
            if (networkManager == null || !networkManager.IsRunning)
            {
                FileLogger.Log($"[关键] FusionPlayer: 没有NetworkRunner或Runner未运行（单人游戏），禁用FusionPlayer，让PlayerController正常工作");
                this.enabled = false;
                // 确保PlayerController是启用的
                if (playerController != null && !playerController.enabled)
                {
                    playerController.enabled = true;
                }
                return;
            }
        }
        
        FileLogger.Log($"[关键] FusionPlayer: 组件获取 - Controller: {controller != null}, PlayerController: {playerController != null}");

        // 核心修复：检查是否是runner对象（真正的玩家对象）
        // runner对象即使InputAuthority未分配，也应该保持PlayerController启用
        bool isRunnerObject = gameObject.name.ToLower().Contains("runner") || 
                              gameObject.CompareTag("Player") || 
                              playerController != null;
        
        // 核心修复：角色分配必须在InputAuthority分配后进行
        // 在Spawned()时，InputAuthority可能还没有分配，所以延迟到OnInputAuthorityAssigned()
        // 但是：对于runner对象，即使InputAuthority未分配，也要保持PlayerController启用
        if (!Object.HasInputAuthority)
        {
            FileLogger.Log($"[关键] Spawned: InputAuthority未分配，等待OnInputAuthorityAssigned()进行角色分配");
            
            // 关键修复：如果是runner对象，即使InputAuthority未分配，也要保持PlayerController启用
            // 因为runner对象肯定是本地玩家的，InputAuthority稍后会分配
            if (isRunnerObject && playerController != null)
            {
                FileLogger.Log($"[关键] FusionPlayer: runner对象InputAuthority未分配，但保持PlayerController启用（等待InputAuthority分配）");
                // 确保PlayerController是启用的
                if (!playerController.enabled)
                {
                    playerController.enabled = true;
                }
                // 不return，继续执行后续逻辑
            }
            else
            {
                // 非runner对象且InputAuthority未分配，可能是远程玩家，先禁用PlayerController
                // 但会在OnInputAuthorityAssigned中重新启用（如果是本地玩家）
                FileLogger.Log($"[关键] FusionPlayer: 非runner对象且InputAuthority未分配 - 对象: {gameObject.name}");
                
                // 禁用其他玩家的输入组件（但如果是本地玩家，会在OnInputAuthorityAssigned中重新启用）
                if (playerController != null)
                {
                    playerController.enabled = false;
                    FileLogger.Log($"[关键] FusionPlayer: 非runner对象 - PlayerController已禁用（等待InputAuthority分配确认）");
                }
                
                // 重要：确保非本地玩家的渲染器是启用的（这样其他玩家才能看到这个角色）
                // 特别是runner角色，学生会玩家需要能看到它
                Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
                int enabledCount = 0;
                int disabledCount = 0;
                foreach (var renderer in renderers)
                {
                    if (renderer != null)
                    {
                        if (!renderer.enabled)
                        {
                            renderer.enabled = true;
                            disabledCount++;
                        }
                        enabledCount++;
                    }
                }
                if (disabledCount > 0 || enabledCount == 0)
                {
                    FileLogger.Log($"[关键] FusionPlayer: 非本地玩家 {gameObject.name} - 渲染器: 总数={enabledCount}, 新启用={disabledCount}");
                }
                
                // 确保GameObject是激活的
                if (!gameObject.activeSelf)
                {
                    gameObject.SetActive(true);
                    FileLogger.Log($"[关键] FusionPlayer: 非本地玩家 {gameObject.name} 被激活");
                }
                
                return;
            }
        }
        
        // 如果InputAuthority已分配，检查是否是远程玩家
        if (Object.HasInputAuthority)
        {
            FileLogger.Log($"[关键] FusionPlayer: 本地玩家 - 对象: {gameObject.name}, 当前Role: {Role}");
        }
        else
        {
            // InputAuthority未分配但是runner对象，已经处理过了，继续执行
            FileLogger.Log($"[关键] FusionPlayer: runner对象等待InputAuthority分配 - 对象: {gameObject.name}");
        }
        
        // 核心修改：联机模式下，让本地玩家完全由PlayerController控制，FusionPlayer不干扰
        // 这样就跟本地游戏一样，只有最后发消息时才用到网络
        // isRunnerObject已经在上面定义了，直接使用
        
        if (isRunnerObject && playerController != null)
        {
            // 这是runner对象，让PlayerController正常工作，FusionPlayer不干扰
            FileLogger.Log($"[关键] FusionPlayer: 本地runner玩家 - 保持PlayerController启用，FusionPlayer不干扰");
            // 不禁用PlayerController，让它正常工作
            // 但是需要确保FusionPlayer的FixedUpdateNetwork不会干扰
            // 通过检查Role来避免干扰
        }
        else
        {
            // 这是StudentCouncil对象，需要等待角色分配
            if (playerController != null)
            {
                playerController.enabled = false;
                FileLogger.Log($"[关键] FusionPlayer: 本地玩家 - 暂时禁用PlayerController，等待角色分配");
            }
            if (controller != null)
            {
                controller.enabled = false;
                FileLogger.Log($"[关键] FusionPlayer: 本地玩家 - 暂时禁用CharacterController，等待角色分配");
            }
            
            // 延迟初始化，等待Role从Server同步（使用协程）
            StartCoroutine(InitializePlayerWithRoleCheck());
        }
    }
    
    /// <summary>
    /// 等待Role从Server同步后初始化玩家
    /// </summary>
    private System.Collections.IEnumerator InitializePlayerWithRoleCheck()
    {
        // 核心修改：如果是runner对象，直接让PlayerController正常工作，不等待角色分配
        bool isRunnerObject = gameObject.name.ToLower().Contains("runner") || 
                              gameObject.CompareTag("Player") || 
                              playerController != null;
        
        if (isRunnerObject)
        {
            // runner对象：直接让PlayerController正常工作，不等待角色分配
            FileLogger.Log($"[关键] runner对象 - 直接启用PlayerController，不等待角色分配");
            if (playerController != null && !playerController.enabled)
            {
                playerController.enabled = true;
            }
            if (controller != null && !controller.enabled)
            {
                controller.enabled = true;
            }
            isInitializing = false;
            yield break;
        }
        
        // 等待几帧，确保Role从Server同步
        int maxWaitFrames = 30; // 最多等待30帧（约0.5秒）
        int waitCount = 0;
        
        // 如果是Server端，Role应该已经设置；如果是Client端，需要等待同步
        while (waitCount < maxWaitFrames && Role == PlayerRole.Runner && Object.InputAuthority.AsIndex != 0)
        {
            // 如果Role还是默认值（Runner），但PlayerRef不是0，说明还在等待同步
            yield return null;
            waitCount++;
        }
        
        FileLogger.Log($"[关键] 角色同步完成: Role={Role}, AsIndex={Object.InputAuthority.AsIndex}, 等待帧数={waitCount}");
        
        // 现在Role应该已经同步，初始化玩家
        InitializePlayerByRole();
        
    }
    
    /// <summary>
    /// 根据Role初始化玩家（在Role同步后调用）
    /// </summary>
    private void InitializePlayerByRole()
    {
        FileLogger.Log($"[关键] 初始化玩家: Role={Role}, AsIndex={Object.InputAuthority.AsIndex}, GameObject: {gameObject.name}");
        
        // 核心修改：如果是runner对象且是Runner角色，让PlayerController正常工作，FusionPlayer不干扰
        bool isRunnerObject = gameObject.name.ToLower().Contains("runner") || 
                              gameObject.CompareTag("Player") || 
                              playerController != null;
        
        if (isRunnerObject && Role == PlayerRole.Runner)
        {
            // Runner对象且是Runner角色：让PlayerController正常工作，FusionPlayer不干扰
            FileLogger.Log($"[关键] Runner对象且是Runner角色 - 保持PlayerController启用，FusionPlayer不干扰");
            if (playerController != null && !playerController.enabled)
            {
                playerController.enabled = true;
            }
            if (controller != null && !controller.enabled)
            {
                controller.enabled = true;
            }
            isInitializing = false;
            return;
        }
        
        // 直接调用ExecuteInitializationLogic，避免代码重复
        ExecuteInitializationLogic();
    }
    
    /// <summary>
    /// 等待InputAuthority同步后初始化
    /// </summary>
    private System.Collections.IEnumerator WaitForInputAuthorityAndInitialize()
    {
        int maxWaitFrames = 60; // 最多等待60帧（约1秒）
        int waitCount = 0;
        
        while (waitCount < maxWaitFrames && !Object.HasInputAuthority)
        {
            yield return null;
            waitCount++;
        }
        
        if (Object.HasInputAuthority)
        {
            FileLogger.Log($"[关键] InputAuthority同步完成，开始初始化 - 对象: {gameObject.name}, 等待帧数: {waitCount}");
            // 重新执行完整的初始化流程（但不调用OnInputAuthorityAssigned，避免循环）
            // 重新获取组件
            controller = GetComponent<CharacterController>();
            playerController = GetComponent<PlayerController>();
            
            // 计算槽位和角色（使用InputAuthority，不是LocalPlayer！）
            localPlayerSlot = GetPlayerSlotFromInputAuthority();
            if (localPlayerSlot < 0 && Object != null && Object.Runner != null)
            {
                int index = 0;
                PlayerRef targetPlayer = Object.InputAuthority;
                foreach (var player in Object.Runner.ActivePlayers)
                {
                    if (player == targetPlayer)
                    {
                        localPlayerSlot = index;
                        FileLogger.Log($"[关键] 通过ActivePlayers找到槽位: {localPlayerSlot}, InputAuthority={targetPlayer}");
                        break;
                    }
                    index++;
                }
            }
            
            string roleStr = "";
            if (localPlayerSlot == 0)
            {
                roleStr = PlayerPrefs.GetString("Player1Role", "Runner");
            }
            else if (localPlayerSlot == 1)
            {
                roleStr = PlayerPrefs.GetString("Player2Role", "Runner");
            }
            
            FileLogger.Log($"[关键] 等待InputAuthority后初始化 - 对象: {gameObject.name}, 槽位: {localPlayerSlot}, 角色: {roleStr}");
            
            // 只在Server端设置Role
            if (Object.Runner.IsServer)
            {
                if (roleStr == "StudentCouncil")
                {
                    Role = PlayerRole.StudentCouncil;
                }
                else
                {
                    Role = PlayerRole.Runner;
                }
            }
            
            // 等待Role同步
            yield return new WaitForSeconds(0.1f);
            
            // 执行初始化逻辑
            ExecuteInitializationLogic();
            
            // 重置标志
            isInitializing = false;
        }
        else
        {
            FileLogger.Log($"[警告] 等待InputAuthority超时 - 对象: {gameObject.name}, InputAuthority: {Object.InputAuthority}, HasInputAuthority: {Object.HasInputAuthority}");
            // 即使超时，如果InputAuthority不是None，也尝试初始化
            if (Object.InputAuthority != PlayerRef.None)
            {
                FileLogger.Log($"[关键] InputAuthority已分配但HasInputAuthority仍为false，强制初始化 - 对象: {gameObject.name}");
                // 强制执行初始化（不检查HasInputAuthority）
                StartCoroutine(ForceInitializeWithRole());
            }
        }
    }
    
    /// <summary>
    /// 强制初始化（即使HasInputAuthority为false）
    /// </summary>
    private System.Collections.IEnumerator ForceInitializeWithRole()
    {
        // 重新获取组件
        controller = GetComponent<CharacterController>();
        playerController = GetComponent<PlayerController>();
        
        // 计算槽位（使用InputAuthority，不是LocalPlayer！）
        localPlayerSlot = GetPlayerSlotFromInputAuthority();
        if (localPlayerSlot < 0 && Object != null && Object.Runner != null)
        {
            int index = 0;
            PlayerRef targetPlayer = Object.InputAuthority;
            foreach (var player in Object.Runner.ActivePlayers)
            {
                if (player == targetPlayer)
                {
                    localPlayerSlot = index;
                    FileLogger.Log($"[关键] 通过ActivePlayers找到槽位: {localPlayerSlot}, InputAuthority={targetPlayer}");
                    break;
                }
                index++;
            }
        }
        
        string roleStr = "";
        if (localPlayerSlot == 0)
        {
            roleStr = PlayerPrefs.GetString("Player1Role", "Runner");
        }
        else if (localPlayerSlot == 1)
        {
            roleStr = PlayerPrefs.GetString("Player2Role", "Runner");
        }
        else
        {
            if (Object.InputAuthority.AsIndex == 0 || Object.InputAuthority.RawEncoded == 1)
            {
                roleStr = PlayerPrefs.GetString("Player1Role", "Runner");
            }
            else
            {
                roleStr = PlayerPrefs.GetString("Player2Role", "Runner");
            }
        }
        
        FileLogger.Log($"[关键] 强制初始化 - 对象: {gameObject.name}, 槽位: {localPlayerSlot}, 角色: {roleStr}, InputAuthority: {Object.InputAuthority}");
        
        // 只在Server端设置Role
        if (Object.Runner.IsServer)
        {
            if (roleStr == "StudentCouncil")
            {
                Role = PlayerRole.StudentCouncil;
            }
            else
            {
                Role = PlayerRole.Runner;
            }
        }
        
        // 等待Role同步
        yield return new WaitForSeconds(0.1f);
        
        // 执行初始化逻辑
        ExecuteInitializationLogic();
        
        // 重置标志
        isInitializing = false;
    }
    
    // C键切换标志（本地检测，在FixedUpdateNetwork中处理）
    private bool localCSwitchPressed = false;
    
    // 核心修改：本地输入采集（每帧执行，用于C键切换NPC）
    private void Update()
    {
        // 检查Object是否有效（防止NullReferenceException）
        if (Object == null) return;
        
        // 只有本地StudentCouncil玩家才采集C键输入
        if (!Object.HasInputAuthority || Role != PlayerRole.StudentCouncil) return;
        
        // 采集C键输入（设置标志，在FixedUpdateNetwork中处理）
        if (Input.GetKeyDown(KeyCode.C))
        {
            localCSwitchPressed = true;
            FileLogger.Log("[关键] C键按下，准备切换NPC");
        }
    }
    
    /// <summary>
    /// 当InputAuthority被分配后，重新初始化（由FusionNetworkManager调用）
    /// </summary>
    public void OnInputAuthorityAssigned()
    {
        FileLogger.Log($"[关键] OnInputAuthorityAssigned - 对象: {gameObject.name}, HasInputAuthority: {Object.HasInputAuthority}, InputAuthority: {Object.InputAuthority}, AsIndex: {Object.InputAuthority.AsIndex}, isInitializing: {isInitializing}");
        
        // 防止重复初始化
        if (isInitializing)
        {
            FileLogger.Log($"[关键] OnInputAuthorityAssigned跳过 - 对象: {gameObject.name} 正在初始化中");
            return;
        }
        
        // 核心修复：即使HasInputAuthority为false，如果InputAuthority已被分配（不是None），也要处理
        // 因为AssignInputAuthority是网络同步的，可能需要时间
        if (Object.InputAuthority != PlayerRef.None)
        {
            // 如果HasInputAuthority为false，启动协程等待
            if (!Object.HasInputAuthority)
            {
                FileLogger.Log($"[关键] InputAuthority已分配但HasInputAuthority为false，启动协程等待 - 对象: {gameObject.name}");
                isInitializing = true;
                StartCoroutine(WaitForInputAuthorityAndInitialize());
                return;
            }
            
            isInitializing = true;
            FileLogger.Log($"[关键] InputAuthority已分配，开始角色分配和初始化 - 对象: {gameObject.name}");
            
            // 重新获取组件
            controller = GetComponent<CharacterController>();
            playerController = GetComponent<PlayerController>();
            
            // 核心修复：从PlayerPrefs读取角色（而不是基于AsIndex，因为AsIndex可能不准确）
            // 根据InputAuthority的PlayerRef找到对应的槽位（不是LocalPlayer！）
            localPlayerSlot = GetPlayerSlotFromInputAuthority();
            
            // 如果GetPlayerSlotFromInputAuthority返回-1或无效值，尝试通过遍历ActivePlayers来确定
            if (localPlayerSlot < 0 && Object != null && Object.Runner != null)
            {
                int index = 0;
                PlayerRef targetPlayer = Object.InputAuthority;
                foreach (var player in Object.Runner.ActivePlayers)
                {
                    if (player == targetPlayer)
                    {
                        localPlayerSlot = index;
                        FileLogger.Log($"[关键] 通过ActivePlayers找到槽位: {localPlayerSlot}, InputAuthority={targetPlayer}, AsIndex={targetPlayer.AsIndex}, RawEncoded={targetPlayer.RawEncoded}");
                        break;
                    }
                    index++;
                }
            }
            
            FileLogger.Log($"[关键] 槽位计算结果: localPlayerSlot={localPlayerSlot}, InputAuthority={Object.InputAuthority}, AsIndex={Object.InputAuthority.AsIndex}, RawEncoded={Object.InputAuthority.RawEncoded}, LocalPlayer={Object.Runner?.LocalPlayer}");
            
            string roleStr = "";
            
            // 根据槽位读取角色
            if (localPlayerSlot == 0)
            {
                roleStr = PlayerPrefs.GetString("Player1Role", "Runner");
                FileLogger.Log($"[关键] 槽位0，从PlayerPrefs读取Player1Role: {roleStr}");
            }
            else if (localPlayerSlot == 1)
            {
                roleStr = PlayerPrefs.GetString("Player2Role", "Runner");
                FileLogger.Log($"[关键] 槽位1，从PlayerPrefs读取Player2Role: {roleStr}");
            }
            else
            {
                // 如果槽位不确定，尝试根据PlayerRef的Raw值推断（后备方案）
                FileLogger.Log($"[警告] 无法确定玩家槽位 (localPlayerSlot={localPlayerSlot})，使用PlayerRef推断");
                // PlayerRef内部值：1=第一个玩家，2=第二个玩家
                // 但AsIndex = RawEncoded - 1，所以AsIndex=0是第一个，AsIndex=1是第二个
                if (Object.InputAuthority.AsIndex == 0 || Object.InputAuthority.RawEncoded == 1)
                {
                    roleStr = PlayerPrefs.GetString("Player1Role", "Runner");
                    FileLogger.Log($"[关键] 推断为第一个玩家，读取Player1Role: {roleStr}");
                }
                else
                {
                    roleStr = PlayerPrefs.GetString("Player2Role", "Runner");
                    FileLogger.Log($"[关键] 推断为第二个玩家，读取Player2Role: {roleStr}");
                }
            }
            
            // 只在Server端设置Role（Client端等待同步）
            if (Object.Runner.IsServer)
            {
                if (roleStr == "StudentCouncil")
                {
                    Role = PlayerRole.StudentCouncil;
                    FileLogger.Log($"[关键] 角色分配: StudentCouncil (槽位={localPlayerSlot}, AsIndex={Object.InputAuthority.AsIndex}, RawEncoded={Object.InputAuthority.RawEncoded}, PlayerPrefs={roleStr}) - 对象: {gameObject.name}");
                }
                else
                {
                    Role = PlayerRole.Runner;
                    FileLogger.Log($"[关键] 角色分配: Runner (槽位={localPlayerSlot}, AsIndex={Object.InputAuthority.AsIndex}, RawEncoded={Object.InputAuthority.RawEncoded}, PlayerPrefs={roleStr}) - 对象: {gameObject.name}");
                }
            }
            else
            {
                FileLogger.Log($"[关键] Client等待角色同步: 当前Role={Role}, PlayerPrefs={roleStr}, 槽位={localPlayerSlot}, AsIndex={Object.InputAuthority.AsIndex}, RawEncoded={Object.InputAuthority.RawEncoded}");
            }
            
            FileLogger.Log($"[关键] 角色分配完成: Role={Role}, AsIndex={Object.InputAuthority.AsIndex}, 对象: {gameObject.name}");
            
            // 执行初始化逻辑
            ExecuteInitializationLogic();
        }
        else
        {
            FileLogger.Log($"[关键] OnInputAuthorityAssigned跳过 - InputAuthority为None或HasInputAuthority为false且InputAuthority为None");
        }
    }
    
    /// <summary>
    /// 执行初始化逻辑（角色分配后的处理）
    /// </summary>
    private void ExecuteInitializationLogic()
    {
        // 根据角色重新处理
        if (Role == PlayerRole.StudentCouncil)
            {
                // 学生会角色：禁用玩家对象，只控制NPC
                FileLogger.Log($"[关键] 学生会角色处理 - 对象: {gameObject.name}");
                
                if (playerController != null)
                {
                    playerController.enabled = false;
                    FileLogger.Log($"[关键] 学生会: PlayerController已禁用");
                }
                if (controller != null)
                {
                    controller.enabled = false;
                    FileLogger.Log($"[关键] 学生会: CharacterController已禁用");
                }
                
                // 隐藏渲染器，但保持对象激活
                Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
                int hiddenCount = 0;
                foreach (var renderer in renderers)
                {
                    if (renderer != null && renderer.enabled)
                    {
                        renderer.enabled = false;
                        hiddenCount++;
                    }
                }
                FileLogger.Log($"[关键] 学生会: 已隐藏 {hiddenCount} 个渲染器，总数: {renderers.Length}");
                
                // 确保游戏对象是激活的（FusionPlayer需要保持激活才能工作）
                if (!gameObject.activeSelf)
                {
                    gameObject.SetActive(true);
                    FileLogger.Log($"[关键] 学生会: GameObject已激活");
                }
                
                // 初始化NPC控制
                InitializeNPCControl();
                
                // 默认控制第一个NPC
                if (ControlledNPCIndex < 0)
                {
                    RefreshNPCList();
                    if (cachedNPCs.Count > 0 && Object.HasStateAuthority)
                    {
                        ControlledNPCIndex = 0;
                        FileLogger.Log($"[关键] 学生会: 默认控制NPC索引=0");
                    }
                }
            }
            else
            {
                // Runner角色：启用玩家对象
                // 核心修改：联机模式下，Runner完全由PlayerController控制，FusionPlayer不干扰
                FileLogger.Log($"[关键] Runner角色初始化 - GameObject激活: {gameObject.activeSelf}, Controller: {controller != null}, PlayerController: {playerController != null}");
                
                if (!gameObject.activeSelf)
                {
                    gameObject.SetActive(true);
                    FileLogger.Log($"[关键] Runner: GameObject已激活");
                }
                
                if (controller != null)
                {
                    if (!controller.enabled)
                    {
                        controller.enabled = true;
                        FileLogger.Log($"[关键] Runner: CharacterController已启用");
                    }
                }
                else
                {
                    FileLogger.Log($"[警告] Runner: CharacterController为null！");
                    Debug.LogError("[警告] Runner: CharacterController为null！");
                }
                
                if (playerController != null)
                {
                    if (!playerController.enabled)
                    {
                        playerController.enabled = true;
                        FileLogger.Log($"[关键] Runner: PlayerController已启用");
                    }
                }
                else
                {
                    FileLogger.Log($"[警告] Runner: PlayerController为null！");
                    Debug.LogError("[警告] Runner: PlayerController为null！");
                }
                
                // 确保Runner的渲染器是启用的
                Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
                int enabledCount = 0;
                int disabledCount = 0;
                foreach (var renderer in renderers)
                {
                    if (renderer != null)
                    {
                        if (!renderer.enabled)
                        {
                            renderer.enabled = true;
                            disabledCount++;
                        }
                        enabledCount++;
                    }
                }
                if (disabledCount > 0)
                {
                    FileLogger.Log($"[关键] Runner: 启用了 {disabledCount} 个渲染器，总数: {enabledCount}");
                }
                
                FileLogger.Log($"[关键] Runner角色初始化完成 - GameObject: {gameObject.activeSelf}, Controller: {controller?.enabled}, PlayerController: {playerController?.enabled}, 渲染器: {enabledCount}");
                
                // 核心修改：Runner角色在联机模式下，FusionPlayer不干扰，完全由PlayerController控制
                // 不需要额外的网络同步逻辑，只有最后发消息时才用到网络
        }
        
        // 确保enabled为true
        enabled = true;
        
        // 最终验证：Runner角色必须确保PlayerController启用，StudentCouncil必须确保PlayerController禁用
        if (Object.HasInputAuthority)
        {
            if (Role == PlayerRole.Runner)
            {
                // Runner：必须启用PlayerController和CharacterController
                if (playerController != null && !playerController.enabled)
                {
                    playerController.enabled = true;
                    FileLogger.Log($"[关键] Runner最终验证: PlayerController已强制启用");
                }
                if (controller != null && !controller.enabled)
                {
                    controller.enabled = true;
                    FileLogger.Log($"[关键] Runner最终验证: CharacterController已强制启用");
                }
                
                // 确保Runner的渲染器是启用的
                Renderer[] finalRenderers = GetComponentsInChildren<Renderer>(true);
                int finalEnabledCount = 0;
                int finalDisabledCount = 0;
                foreach (var renderer in finalRenderers)
                {
                    if (renderer != null)
                    {
                        if (!renderer.enabled)
                        {
                            renderer.enabled = true;
                            finalDisabledCount++;
                        }
                        finalEnabledCount++;
                    }
                }
                if (finalDisabledCount > 0)
                {
                    FileLogger.Log($"[关键] Runner最终验证: 启用了 {finalDisabledCount} 个渲染器，总数: {finalEnabledCount}");
                }
                
                FileLogger.Log($"[关键] Runner最终验证完成 - PlayerController: {playerController?.enabled}, CharacterController: {controller?.enabled}, GameObject: {gameObject.activeSelf}, 渲染器: {finalEnabledCount}");
            }
            else if (Role == PlayerRole.StudentCouncil)
            {
                // StudentCouncil：必须禁用PlayerController和CharacterController
                if (playerController != null && playerController.enabled)
                {
                    playerController.enabled = false;
                    FileLogger.Log($"[关键] StudentCouncil最终验证: PlayerController已强制禁用");
                }
                if (controller != null && controller.enabled)
                {
                    controller.enabled = false;
                    FileLogger.Log($"[关键] StudentCouncil最终验证: CharacterController已强制禁用");
                }
                
                // 确保StudentCouncil的渲染器是隐藏的
                Renderer[] finalRenderers = GetComponentsInChildren<Renderer>(true);
                int hiddenCount = 0;
                foreach (var renderer in finalRenderers)
                {
                    if (renderer != null && renderer.enabled)
                    {
                        renderer.enabled = false;
                        hiddenCount++;
                    }
                }
                if (hiddenCount > 0)
                {
                    FileLogger.Log($"[关键] StudentCouncil最终验证: 隐藏了 {hiddenCount} 个渲染器");
                }
                
                FileLogger.Log($"[关键] StudentCouncil最终验证完成 - PlayerController: {playerController?.enabled}, CharacterController: {controller?.enabled}, GameObject: {gameObject.activeSelf}");
            }
        }
        
        // 初始化完成，重置标志
        isInitializing = false;
    }

    private int fixedUpdateCount = 0;
    private float lastRunnerCheckTime = 0f;
    private const float RunnerCheckInterval = 1f; // 每1秒检查一次Runner状态
    
    public override void FixedUpdateNetwork()
    {
        // 核心修复：只有有InputAuthority的玩家才能执行逻辑
        if (!Object.HasInputAuthority) return;
        
        // 核心修复：如果Role还没分配（默认是Runner，但可能还在初始化中），等待初始化完成
        // 注意：Role的默认值是Runner，所以不需要检查None（枚举中没有None值）
        // 但我们可以通过检查isInitializing来确保初始化完成
        if (isInitializing)
        {
            return;
        }

        // 核心修改：联机模式下，Runner角色完全由PlayerController处理，FusionPlayer完全不干预
        // 检查是否是runner对象（真正的玩家对象）
        bool isRunnerObject = gameObject.name.ToLower().Contains("runner") || 
                              gameObject.CompareTag("Player") || 
                              (playerController != null && playerController.enabled);
        
        if (isRunnerObject && Role == PlayerRole.Runner)
        {
            // Runner角色：完全由PlayerController处理移动，FusionPlayer完全不干预
            // 直接返回，不执行任何逻辑，避免与PlayerController冲突导致卡死
            // 核心修复：Runner绝对不能控制NPC
            
            // 定期检查Runner的PlayerController是否被意外禁用
            float currentTime = Time.time;
            if (currentTime - lastRunnerCheckTime > RunnerCheckInterval)
            {
                lastRunnerCheckTime = currentTime;
                
                if (playerController != null && !playerController.enabled)
                {
                    playerController.enabled = true;
                    FileLogger.Log($"[关键] Runner: PlayerController被意外禁用，已重新启用");
                }
                if (controller != null && !controller.enabled)
                {
                    controller.enabled = true;
                    FileLogger.Log($"[关键] Runner: CharacterController被意外禁用，已重新启用");
                }
                if (!gameObject.activeSelf)
                {
                    gameObject.SetActive(true);
                    FileLogger.Log($"[关键] Runner: GameObject被意外禁用，已重新激活");
                }
            }
            
            // 每1000帧记录一次，避免日志过多
            fixedUpdateCount++;
            if (fixedUpdateCount % 1000 == 0)
            {
                FileLogger.Log($"[关键] Runner FixedUpdateNetwork - 已执行 {fixedUpdateCount} 次，PlayerController: {playerController?.enabled}, CharacterController: {controller?.enabled}");
            }
            return; // 完全退出，让PlayerController处理所有移动
        }

        // 学生会玩家：处理C键切换NPC（网络同步）
        if (Role == PlayerRole.StudentCouncil)
        {
            // 核心修改：通过NetworkInput处理C键（符合Fusion网络同步规则）
            if (GetInput(out NetworkInputData input))
            {
                // 核心修复：检测C键输入（从本地标志或网络输入）
                // 同时检查IsCSwitched和buttons.SWITCH_NPC，确保兼容性
                bool cKeyPressed = localCSwitchPressed || input.IsCSwitched || input.buttons.IsSet(NetworkInputData.SWITCH_NPC);
                if (cKeyPressed)
                {
                    FileLogger.Log($"[关键] 学生会玩家按下C键切换NPC（网络同步）- localCSwitchPressed={localCSwitchPressed}, IsCSwitched={input.IsCSwitched}, SWITCH_NPC={input.buttons.IsSet(NetworkInputData.SWITCH_NPC)}");
                    SwitchControlledNPC();
                    localCSwitchPressed = false; // 重置标志
                }
                
                // 处理NPC控制（即使ControlledNPCIndex < 0也要尝试分配）
                HandleNPCControl();
            }
            
            // 检测ControlledNPCIndex变化（手动检测，因为OnChanged可能不可用）
            if (ControlledNPCIndex != lastControlledNPCIndex)
            {
                OnControlledNpcIndexChanged();
                lastControlledNPCIndex = ControlledNPCIndex;
            }
        }
    }

    void HandleRunnerMovement()
    {
        // 这个方法不应该被调用，因为Runner角色时FixedUpdateNetwork会直接返回
        // 但如果PlayerController不存在，使用Fusion的移动逻辑作为后备
        Debug.LogWarning("FusionPlayer: HandleRunnerMovement被调用，但Runner角色应该由PlayerController处理");
        
        // 如果PlayerController存在且启用，让它处理移动
        if (playerController != null && playerController.enabled)
        {
            return;
        }

        // 检查游戏阶段限制
        if (!CanMoveFreely())
        {
            return;
        }

        if (GetInput(out NetworkInputData input))
        {
            Vector2 moveInput = input.moveDirection;
            isRunning = input.buttons.IsSet(NetworkInputData.RUN);

            // 计算移动方向（添加空值检查）
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                Debug.LogWarning("FusionPlayer: Camera.main为null，无法计算移动方向");
                return;
            }

            Vector3 forward = mainCam.transform.forward;
            Vector3 right = mainCam.transform.right;
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();

            moveDirection = (forward * moveInput.y + right * moveInput.x).normalized;

            // 应用速度
            float speed = isRunning ? runSpeed : walkSpeed;
            moveDirection *= speed;

            // 跳跃
            if (input.buttons.IsSet(NetworkInputData.JUMP) && isGrounded)
            {
                moveDirection.y = jumpSpeed;
            }

            // 应用重力
            if (!isGrounded)
            {
                moveDirection.y -= gravity * Runner.DeltaTime;
            }

            // 移动
            controller.Move(moveDirection * Runner.DeltaTime);
        }
    }

    void HandleStudentCouncilMovement()
    {
        if (GetInput(out NetworkInputData input))
        {
            Vector2 moveInput = input.moveDirection;
            isRunning = input.buttons.IsSet(NetworkInputData.RUN);

            Vector3 forward = Camera.main.transform.forward;
            Vector3 right = Camera.main.transform.right;
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();

            moveDirection = (forward * moveInput.y + right * moveInput.x).normalized;

            float speed = isRunning ? runSpeed : walkSpeed;
            moveDirection *= speed;

            if (input.buttons.IsSet(NetworkInputData.JUMP) && isGrounded)
            {
                moveDirection.y = jumpSpeed;
            }

            if (!isGrounded)
            {
                moveDirection.y -= gravity * Runner.DeltaTime;
            }

            controller.Move(moveDirection * Runner.DeltaTime);
        }
    }

    void HandleNPCControl()
    {
        // 核心修复：只有StudentCouncil角色才能控制NPC
        if (Role != PlayerRole.StudentCouncil)
        {
            FileLogger.Log($"[严重错误] HandleNPCControl被非StudentCouncil角色调用！Role: {Role}, 对象: {gameObject.name}");
            return;
        }
        
        // 刷新NPC列表（如果需要）
        RefreshNPCList();
        
        // 如果没有控制的NPC，尝试控制第一个
        if (ControlledNPCIndex < 0)
        {
            if (cachedNPCs.Count > 0 && Object.HasStateAuthority)
            {
                ControlledNPCIndex = 0;
                FileLogger.Log($"[关键] 自动分配第一个NPC: {cachedNPCs[0].gameObject.name}");
            }
            else if (cachedNPCs.Count == 0)
            {
                // 每100帧记录一次，避免日志过多
                fixedUpdateCount++;
                if (fixedUpdateCount % 100 == 0)
                {
                    FileLogger.Log($"[关键] 没有可用的NPC，缓存列表为空");
                }
            }
        }
        
        // 获取输入（即使没有输入，也要保持控制状态）
        Vector2 moveInput = Vector2.zero;
        bool running = false;
        bool jump = false;
        
        if (GetInput(out NetworkInputData input))
        {
            moveInput = input.moveDirection;
            running = input.buttons.IsSet(NetworkInputData.RUN);
            jump = input.buttons.IsSet(NetworkInputData.JUMP);
        }
        
        // 发送控制命令给NPC（使用RPC确保网络同步）
        // 即使没有输入，也发送命令以保持控制状态
        if (ControlledNPCIndex >= 0)
        {
            // 确保NPC索引有效
            if (ControlledNPCIndex < cachedNPCs.Count)
            {
                RPC_ControlNPC(ControlledNPCIndex, moveInput.x, moveInput.y, running, jump);
            }
            else
            {
                // NPC索引无效，重置为第一个NPC
                if (cachedNPCs.Count > 0)
                {
                    ControlledNPCIndex = 0;
                    FileLogger.Log($"FusionPlayer: NPC索引无效，重置为0");
                }
                else
                {
                    ControlledNPCIndex = -1;
                    FileLogger.Log($"FusionPlayer: 没有可用的NPC");
                }
            }
        }
    }

    /// <summary>
    /// 控制NPC（RPC，确保网络同步）
    /// </summary>
    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    void RPC_ControlNPC(int npcIndex, float horizontal, float vertical, bool running, bool jump)
    {
        ControlNPC(npcIndex, horizontal, vertical, running, jump);
    }

    void InitializeNPCControl()
    {
        FileLogger.Log($"[关键] InitializeNPCControl 开始 - 对象: {gameObject.name}");
        // 查找所有NPC并缓存
        RefreshNPCList();
        FileLogger.Log($"[关键] InitializeNPCControl 完成 - 缓存了 {cachedNPCs.Count} 个NPC");
        
        // 如果找到NPC且当前没有控制的NPC，自动控制第一个（优先选择 Student Union）
        if (cachedNPCs.Count > 0 && ControlledNPCIndex < 0 && Object.HasStateAuthority)
        {
            // 优先选择名称包含 "Student Union" 的 NPC
            int selectedIndex = 0;
            for (int i = 0; i < cachedNPCs.Count; i++)
            {
                if (cachedNPCs[i] != null && cachedNPCs[i].gameObject != null)
                {
                    string npcName = cachedNPCs[i].gameObject.name;
                    if (npcName.Contains("Student Union") || npcName.Contains("StudentUnion"))
                    {
                        selectedIndex = i;
                        break;
                    }
                }
            }
            
            ControlledNPCIndex = selectedIndex;
            FileLogger.Log($"[关键] 自动分配NPC: {cachedNPCs[selectedIndex].gameObject.name} (索引: {selectedIndex})");
        }
    }
    
    void RefreshNPCList()
    {
        float currentTime = Time.time;
        // 如果距离上次刷新时间超过间隔，或者列表为空，则刷新
        if (cachedNPCs.Count == 0 || (currentTime - lastNPCRefreshTime) > NPCRefreshInterval)
        {
            try
            {
                FusionNPC[] npcs = FindObjectsOfType<FusionNPC>();
                cachedNPCs.Clear();
                
                // 只添加激活的、有效的NPC
                foreach (var npc in npcs)
                {
                    if (npc != null && npc.gameObject != null && npc.gameObject.activeSelf)
                    {
                        string objName = npc.gameObject.name;
                        
                        // 过滤掉 NPCManager（这是管理器对象，不是可控制的NPC）
                        if (objName.Contains("NPCManager") || objName == "NPCManager")
                        {
                            continue;
                        }
                        
                        // 确保NPC不是玩家对象
                        if (!npc.gameObject.CompareTag("Player") && npc.GetComponent<PlayerController>() == null)
                        {
                            // 核心修复：优先缓存Student Union NPC，无论Object是否已注册
                            // 因为Object可能在场景重新注册后才初始化
                            if (objName.Contains("Student Union") || objName.Contains("StudentUnion"))
                            {
                                cachedNPCs.Add(npc);
                                // 只在首次缓存时记录日志，避免每帧打印
                                if (!lastCachedNPCs.Contains(objName))
                                {
                                    FileLogger.Log($"[关键] FusionPlayer: 首次缓存NPC: {objName}, 激活: {npc.gameObject.activeSelf}, Object.IsValid: {npc.Object != null && npc.Object.IsValid}, 位置: {npc.transform.position}");
                                    lastCachedNPCs.Add(objName);
                                }
                            }
                            else if (npc.Object != null && npc.Object.IsValid)
                            {
                                // 其他NPC需要Object已注册
                                cachedNPCs.Add(npc);
                                if (!lastCachedNPCs.Contains(objName))
                                {
                                    FileLogger.Log($"[关键] FusionPlayer: 首次缓存NPC: {objName}, 激活: {npc.gameObject.activeSelf}, 位置: {npc.transform.position}");
                                    lastCachedNPCs.Add(objName);
                                }
                            }
                        }
                    }
                }
                
                // 核心修复：如果还是找不到，尝试按名称直接查找（后备方案）
                // 即使FindObjectsOfType找到了，也可能因为Object未注册而被过滤掉
                if (cachedNPCs.Count == 0)
                {
                    string[] knownNPCNames = { "Student Union 1", "Student Union 2", "Student Union 3", "Student Union 4" };
                    foreach (string npcName in knownNPCNames)
                    {
                        GameObject npcObj = GameObject.Find(npcName);
                        if (npcObj != null)
                        {
                            FusionNPC npc = npcObj.GetComponent<FusionNPC>();
                            if (npc != null && npc.gameObject.activeSelf)
                            {
                                // 检查是否已经在列表中（避免重复）
                                if (!cachedNPCs.Contains(npc))
                                {
                                    cachedNPCs.Add(npc);
                                    FileLogger.Log($"[关键] FusionPlayer: 通过名称找到NPC: {npcName}, Object.IsValid: {npc.Object != null && npc.Object.IsValid}");
                                }
                            }
                        }
                    }
                }
                
                lastNPCRefreshTime = currentTime;
                // 只在列表变化时记录日志，避免每2秒打印一次
                if (cachedNPCs.Count != lastCachedNPCs.Count)
                {
                    FileLogger.Log($"[关键] NPC列表刷新: 找到 {npcs.Length} 个NPC，缓存 {cachedNPCs.Count} 个有效NPC");
                }
            }
            catch (System.Exception e)
            {
                FileLogger.Log($"FusionPlayer: RefreshNPCList 出错: {e.Message}");
                Debug.LogError($"FusionPlayer: RefreshNPCList 出错: {e.Message}");
            }
        }
    }

    // 处理ControlledNPCIndex变化（本地玩家）
    // 注意：由于Fusion版本可能不支持OnChanged属性，改为在FixedUpdateNetwork中手动检测变化
    private void OnControlledNpcIndexChanged()
    {
        // 只有本地StudentCouncil玩家才需要更新摄像头跟随
        if (!Object.HasInputAuthority || Role != PlayerRole.StudentCouncil) 
        {
            FileLogger.Log($"[关键] OnControlledNpcIndexChanged跳过: HasInputAuthority={Object.HasInputAuthority}, Role={Role}");
            return;
        }
        
        FileLogger.Log($"[关键] ControlledNPCIndex变化: {ControlledNPCIndex}");
        
        // 通知LocalNPCCameraController更新跟随目标
        LocalNPCCameraController cameraController = FindObjectOfType<LocalNPCCameraController>();
        if (cameraController != null)
        {
            FileLogger.Log($"[关键] 通知LocalNPCCameraController更新: 索引={ControlledNPCIndex}");
            cameraController.OnControlledNPCChanged(ControlledNPCIndex);
        }
        else
        {
            FileLogger.Log($"[警告] 未找到LocalNPCCameraController");
        }
    }
    
    void SwitchControlledNPC()
    {
        // 核心修复：只有StudentCouncil角色才能切换NPC
        if (Role != PlayerRole.StudentCouncil)
        {
            FileLogger.Log($"[严重错误] SwitchControlledNPC被非StudentCouncil角色调用！Role: {Role}, 对象: {gameObject.name}");
            return;
        }
        
        if (!Object.HasInputAuthority)
        {
            FileLogger.Log($"[严重错误] SwitchControlledNPC被非本地玩家调用！HasInputAuthority: {Object.HasInputAuthority}, 对象: {gameObject.name}");
            return;
        }
        
        // 注意：不需要HasStateAuthority检查，因为ControlledNPCIndex是Networked属性，会自动同步
        
        // 刷新NPC列表
        RefreshNPCList();
        
        if (cachedNPCs.Count == 0)
        {
            ControlledNPCIndex = -1;
            FileLogger.Log($"[关键] 切换NPC: 未找到NPC");
            return;
        }

        // 先把当前被控制的NPC恢复为AI逻辑
        if (ControlledNPCIndex >= 0 && ControlledNPCIndex < cachedNPCs.Count)
        {
            FusionNPC oldNpc = cachedNPCs[ControlledNPCIndex];
            if (oldNpc != null && oldNpc.gameObject != null)
            {
                oldNpc.ResetControl();
                FileLogger.Log($"[关键] 已释放NPC {ControlledNPCIndex}: {oldNpc.gameObject.name}");
            }
        }

        // 计算下一个索引
        int nextIndex;
        if (ControlledNPCIndex < 0)
        {
            nextIndex = 0;
        }
        else
        {
            nextIndex = ControlledNPCIndex + 1;
            if (nextIndex >= cachedNPCs.Count)
            {
                nextIndex = 0; // 循环回到第一个NPC，而不是取消控制
            }
        }

        ControlledNPCIndex = nextIndex;
        
        if (nextIndex >= 0 && nextIndex < cachedNPCs.Count)
        {
            FileLogger.Log($"[关键] NPC切换: 索引={ControlledNPCIndex}, NPC={cachedNPCs[nextIndex].gameObject.name}");
        }
        else
        {
            FileLogger.Log($"[关键] NPC切换: 取消控制 (索引={ControlledNPCIndex})");
        }
    }

    void ControlNPC(int npcIndex, float horizontal, float vertical, bool running, bool jump)
    {
        // 核心修复：只有StudentCouncil角色才能控制NPC
        if (Role != PlayerRole.StudentCouncil)
        {
            FileLogger.Log($"[严重错误] ControlNPC被非StudentCouncil角色调用！Role: {Role}, 对象: {gameObject.name}");
            return;
        }
        
        if (!Object.HasStateAuthority) return;

        // 使用缓存的NPC列表
        if (npcIndex >= 0 && npcIndex < cachedNPCs.Count)
        {
            FusionNPC npc = cachedNPCs[npcIndex];
            if (npc != null && npc.gameObject != null && npc.gameObject.activeSelf)
            {
                npc.SetControlled(true, horizontal, vertical, running, jump, npcSpeedBonus);
            }
            else
            {
                FileLogger.Log($"[关键] NPC {npcIndex} 不存在或未激活，刷新列表...");
                // NPC可能被禁用了，刷新列表
                RefreshNPCList();
            }
        }
        else
        {
            FileLogger.Log($"[关键] NPC索引 {npcIndex} 无效，NPC总数: {cachedNPCs.Count}");
            // 刷新列表
            RefreshNPCList();
        }
    }

    bool CanMoveFreely()
    {
        // 第一二圈不能自由移动
        return CurrentLap >= 2;
    }

    public void SetCurrentLap(int lap)
    {
        if (Object.HasStateAuthority)
        {
            CurrentLap = lap;
        }
    }

    /// <summary>
    /// 获取本地玩家的槽位（0=第一个玩家，1=第二个玩家）
    /// 注意：这个方法返回的是本地玩家（LocalPlayer）的槽位，不是InputAuthority的槽位
    /// </summary>
    int GetLocalPlayerSlot()
    {
        try
        {
            if (Object == null || Object.Runner == null)
            {
                FileLogger.Log("FusionPlayer: GetLocalPlayerSlot - Object或Runner为null，返回默认值0");
                return 0;
            }
            
            if (Object.Runner.LocalPlayer == null)
            {
                FileLogger.Log("FusionPlayer: GetLocalPlayerSlot - LocalPlayer为null，返回默认值0");
                return 0;
            }
            
            int index = 0;
            int playerCount = 0;
            foreach (var player in Object.Runner.ActivePlayers)
            {
                playerCount++;
                if (player == Object.Runner.LocalPlayer)
                {
                    FileLogger.Log($"FusionPlayer: GetLocalPlayerSlot - 找到本地玩家，槽位: {index}, 总玩家数: {playerCount}");
                    return index;
                }
                index++;
            }
            
            FileLogger.Log($"FusionPlayer: GetLocalPlayerSlot - 未找到本地玩家，总玩家数: {playerCount}，返回默认值0");
            return 0;
        }
        catch (System.Exception e)
        {
            FileLogger.Log($"FusionPlayer: GetLocalPlayerSlot 出错: {e.Message}\n{e.StackTrace}");
            return 0;
        }
    }
    
    /// <summary>
    /// 根据InputAuthority获取玩家槽位（0=第一个玩家，1=第二个玩家）
    /// 核心修复：这个方法使用InputAuthority而不是LocalPlayer来计算槽位
    /// </summary>
    int GetPlayerSlotFromInputAuthority()
    {
        try
        {
            if (Object == null || Object.Runner == null)
            {
                FileLogger.Log($"[关键] GetPlayerSlotFromInputAuthority - Object或Runner为null，返回-1");
                return -1;
            }
            
            if (Object.InputAuthority == PlayerRef.None)
            {
                FileLogger.Log($"[关键] GetPlayerSlotFromInputAuthority - InputAuthority为None，返回-1");
                return -1;
            }
            
            int index = 0;
            int playerCount = 0;
            PlayerRef targetPlayer = Object.InputAuthority;
            foreach (var player in Object.Runner.ActivePlayers)
            {
                playerCount++;
                if (player == targetPlayer)
                {
                    FileLogger.Log($"[关键] GetPlayerSlotFromInputAuthority - 找到InputAuthority对应的槽位: {index}, InputAuthority={targetPlayer}, AsIndex={targetPlayer.AsIndex}, RawEncoded={targetPlayer.RawEncoded}, 总玩家数: {playerCount}");
                    return index;
                }
                index++;
            }
            
            FileLogger.Log($"[关键] GetPlayerSlotFromInputAuthority - 未找到InputAuthority对应的玩家，InputAuthority={targetPlayer}, AsIndex={targetPlayer.AsIndex}, RawEncoded={targetPlayer.RawEncoded}, 总玩家数: {playerCount}，返回-1");
            return -1;
        }
        catch (System.Exception e)
        {
            FileLogger.Log($"[关键] GetPlayerSlotFromInputAuthority 出错: {e.Message}\n{e.StackTrace}");
            return -1;
        }
    }
}
}

