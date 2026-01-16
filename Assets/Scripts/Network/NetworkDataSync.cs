using UnityEngine;
using Fusion;
using FusionGame;

namespace FusionGame
{
/// <summary>
/// 网络数据同步 - 只同步关键数据（位置、状态、属性等）
/// 不依赖网络的控制逻辑，只同步结果数据
/// </summary>
public class NetworkDataSync : NetworkBehaviour
{
    [Header("同步设置")]
    public float positionSyncInterval = 0.1f; // 位置同步间隔（秒）
    public float stateSyncInterval = 0.5f; // 状态同步间隔（秒）
    
    // 网络同步的数据（只同步这些关键数据）
    [Networked] public Vector3 SyncedPlayerPosition { get; set; }
    [Networked] public Vector3 SyncedPlayerVelocity { get; set; }
    [Networked] public int SyncedPhoneCount { get; set; }
    [Networked] public int SyncedCurrentLap { get; set; }
    [Networked] public bool SyncedIsRunning { get; set; }
    
    // NPC同步数据
    [Networked] public Vector3 SyncedNPC1Position { get; set; }
    [Networked] public Vector3 SyncedNPC2Position { get; set; }
    [Networked] public Vector3 SyncedNPC3Position { get; set; }
    [Networked] public Vector3 SyncedNPC4Position { get; set; }
    [Networked] public int SyncedControlledNPCIndex { get; set; } = -1;
    
    private float lastPositionSyncTime = 0f;
    private float lastStateSyncTime = 0f;
    
    // 本地引用
    private GameObject localPlayer;
    private LocalNPCController localNPCController;
    private PlayerPhoneSystem phoneSystem;
    private GameUIController uiController;
    
    public override void Spawned()
    {
        // 初始化本地引用
        InitializeLocalReferences();
    }
    
    void InitializeLocalReferences()
    {
        // 延迟初始化，确保 PlayerPrefs 已保存
        StartCoroutine(InitializeWithDelay());
    }
    
    System.Collections.IEnumerator InitializeWithDelay()
    {
        // 等待几帧，确保 PlayerPrefs 已经保存
        yield return new WaitForSeconds(0.5f);
        
        // 多次尝试读取角色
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
        
        if (roleStr == "Runner")
        {
            // Runner玩家
            localPlayer = GameObject.Find("npc_csl_00_character_01m_01");
            if (localPlayer != null)
            {
                phoneSystem = localPlayer.GetComponent<PlayerPhoneSystem>();
                Debug.Log($"NetworkDataSync: 初始化完成 - Runner玩家，找到玩家对象: {localPlayer.name}");
            }
            else
            {
                Debug.LogWarning("NetworkDataSync: Runner玩家但未找到玩家对象");
            }
        }
        else if (roleStr == "StudentCouncil")
        {
            // 学生会玩家
            localNPCController = FindObjectOfType<LocalNPCController>();
            if (localNPCController != null)
            {
                Debug.Log($"NetworkDataSync: 初始化完成 - StudentCouncil玩家，找到LocalNPCController");
            }
            else
            {
                Debug.LogWarning("NetworkDataSync: StudentCouncil玩家但未找到LocalNPCController");
            }
        }
        else
        {
            Debug.LogWarning($"NetworkDataSync: 角色未确定: {roleStr}，尝试查找所有对象");
            // 尝试查找所有可能的对象
            localPlayer = GameObject.Find("npc_csl_00_character_01m_01");
            if (localPlayer != null)
            {
                phoneSystem = localPlayer.GetComponent<PlayerPhoneSystem>();
            }
            localNPCController = FindObjectOfType<LocalNPCController>();
        }
        
        uiController = FindObjectOfType<GameUIController>();
        
        Debug.Log($"NetworkDataSync: 初始化完成 - 角色: {roleStr}, HasStateAuthority: {Object.HasStateAuthority}");
    }
    
    public override void FixedUpdateNetwork()
    {
        // 重要：只有有StateAuthority的客户端才能修改Networked属性
        // 但每个客户端都应该能读取Networked属性
        // 这里只让有StateAuthority的客户端写入数据
        if (!Object.HasStateAuthority) 
        {
            // 没有StateAuthority的客户端可以在这里读取同步的数据（如果需要）
            // 目前不需要，因为数据已经在Networked属性中自动同步
            return;
        }
        
        float currentTime = Time.time;
        
        // 同步位置数据
        if (currentTime - lastPositionSyncTime >= positionSyncInterval)
        {
            SyncPositions();
            lastPositionSyncTime = currentTime;
        }
        
        // 同步状态数据
        if (currentTime - lastStateSyncTime >= stateSyncInterval)
        {
            SyncStates();
            lastStateSyncTime = currentTime;
        }
    }
    
    void SyncPositions()
    {
        string roleStr = PlayerPrefs.GetString("PlayerRole", "");
        if (string.IsNullOrEmpty(roleStr))
        {
            roleStr = PlayerPrefs.GetString("Player1Role", "");
            if (string.IsNullOrEmpty(roleStr))
            {
                roleStr = PlayerPrefs.GetString("Player2Role", "");
            }
        }
        
        if (roleStr == "Runner" && localPlayer != null)
        {
            // 同步Runner玩家位置
            SyncedPlayerPosition = localPlayer.transform.position;
            
            // 同步速度（如果有Rigidbody或CharacterController）
            CharacterController cc = localPlayer.GetComponent<CharacterController>();
            if (cc != null)
            {
                // CharacterController没有velocity，使用位置变化计算
                SyncedPlayerVelocity = Vector3.zero; // 可以后续优化
            }
        }
        else if (roleStr == "StudentCouncil" && localNPCController != null)
        {
            // 同步NPC位置
            GameObject[] npcs = {
                GameObject.Find("Student Union 1"),
                GameObject.Find("Student Union 2"),
                GameObject.Find("Student Union 3"),
                GameObject.Find("Student Union 4")
            };
            
            if (npcs[0] != null) SyncedNPC1Position = npcs[0].transform.position;
            if (npcs[1] != null) SyncedNPC2Position = npcs[1].transform.position;
            if (npcs[2] != null) SyncedNPC3Position = npcs[2].transform.position;
            if (npcs[3] != null) SyncedNPC4Position = npcs[3].transform.position;
            
            // 同步当前控制的NPC索引
            SyncedControlledNPCIndex = localNPCController.GetCurrentNPCIndex();
        }
    }
    
    void SyncStates()
    {
        // 同步手机数量
        if (phoneSystem != null)
        {
            SyncedPhoneCount = Mathf.RoundToInt(phoneSystem.GetPhoneCount());
        }
        
        // 同步当前圈数
        if (uiController != null)
        {
            SyncedCurrentLap = uiController.GetCurrentLap();
        }
        
        // 同步是否在跑步（Runner玩家）
        string roleStr = PlayerPrefs.GetString("PlayerRole", "");
        if (roleStr == "Runner" && localPlayer != null)
        {
            PlayerController pc = localPlayer.GetComponent<PlayerController>();
            if (pc != null)
            {
                // 可以通过反射或添加公共属性来获取isRunning状态
                SyncedIsRunning = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            }
        }
    }
    
    /// <summary>
    /// 获取同步的玩家位置（其他客户端调用）
    /// </summary>
    public Vector3 GetSyncedPlayerPosition()
    {
        return SyncedPlayerPosition;
    }
    
    /// <summary>
    /// 获取同步的手机数量
    /// </summary>
    public int GetSyncedPhoneCount()
    {
        return SyncedPhoneCount;
    }
    
    /// <summary>
    /// 获取同步的当前圈数
    /// </summary>
    public int GetSyncedCurrentLap()
    {
        return SyncedCurrentLap;
    }
    
    /// <summary>
    /// 获取同步的NPC位置
    /// </summary>
    public Vector3 GetSyncedNPCPosition(int npcIndex)
    {
        switch (npcIndex)
        {
            case 0: return SyncedNPC1Position;
            case 1: return SyncedNPC2Position;
            case 2: return SyncedNPC3Position;
            case 3: return SyncedNPC4Position;
            default: return Vector3.zero;
        }
    }
}
}
