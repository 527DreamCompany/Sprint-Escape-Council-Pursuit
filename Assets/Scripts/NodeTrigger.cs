using UnityEngine;
using FusionGame;

/// <summary>
/// 节点触发器 - 检测玩家经过节点
/// 核心修复：只允许Runner玩家触发检查点
/// </summary>
public class NodeTrigger : MonoBehaviour
{
    [Header("节点设置")]
    public int nodeIndex = 0; // 节点索引（0-3）
    
    [Header("性能优化")]
    [Tooltip("触发冷却时间（秒），防止同一节点在短时间内多次触发")]
    public float triggerCooldown = 1.0f;
    
    private GameUIController uiController;
    private bool isUnlocked = false;
    private float lastTriggerTime = -999f; // 上次触发时间
    private GameObject lastTriggeredPlayer = null; // 上次触发的玩家对象
    
    void Start()
    {
        uiController = FindObjectOfType<GameUIController>();
    }
    
    void OnTriggerEnter(Collider other)
    {
        // 性能优化：只检测根对象，避免NPC的子对象（身体部位、LOD层级）触发
        GameObject rootObj = other.transform.root.gameObject;
        
        // 关键优化：如果碰撞对象不是根对象本身，直接忽略（避免子部件触发）
        // 只检测根对象上的 Collider，或者根对象直接进入触发器
        if (other.gameObject != rootObj)
        {
            // 检查是否是根对象的直接子对象（CharacterController 的 Trigger Collider）
            // 如果不是，说明是子部件的 Collider，直接忽略
            if (other.transform.parent != rootObj.transform && other.transform != rootObj.transform)
            {
                return; // 直接返回，不处理子部件的 Collider
            }
        }
        
        // 检测玩家（优先检查PlayerController组件，因为这是最可靠的判断方式）
        bool isPlayer = false;
        GameObject playerObj = null;
        
        // 方式1：优先检查PlayerController组件（最可靠，即使Tag错误也能检测到）
        PlayerController pc = rootObj.GetComponent<PlayerController>();
        if (pc != null)
        {
            isPlayer = true;
            playerObj = rootObj;
        }
        // 方式2：检查Tag（只检查根对象）
        else if (rootObj.CompareTag("Player"))
        {
            isPlayer = true;
            playerObj = rootObj;
        }
        // 方式3：检查CharacterController+PlayerController（如果上面都没检测到）
        else
        {
            CharacterController cc = rootObj.GetComponent<CharacterController>();
            if (cc != null)
            {
                // 如果找到CharacterController，再次检查是否有PlayerController（可能之前没找到）
                pc = rootObj.GetComponent<PlayerController>();
                if (pc != null)
                {
                    isPlayer = true;
                    playerObj = rootObj;
                }
            }
        }
        
        // 如果不是玩家，且是NPC tag，则忽略
        if (!isPlayer && rootObj.CompareTag("NPC"))
        {
            return; // 直接返回，不处理NPC
        }
        
        if (isPlayer)
        {
            // 核心修复：只允许Runner玩家触发检查点
            FusionPlayer fusionPlayer = playerObj.GetComponent<FusionPlayer>();
            if (fusionPlayer != null)
            {
                // 核心修复：检查NetworkObject是否已Spawned，否则无法访问Networked属性
                if (fusionPlayer.Object != null && fusionPlayer.Object.IsValid)
                {
                    if (fusionPlayer.Role != FusionPlayer.PlayerRole.Runner)
                    {
                        // 不是Runner玩家，不允许触发检查点
                        return;
                    }
                }
                else
                {
                    // NetworkObject还未Spawned，使用PlayerPrefs作为后备
                    string playerRole = PlayerPrefs.GetString("PlayerRole", "");
                    if (string.IsNullOrEmpty(playerRole))
                    {
                        playerRole = PlayerPrefs.GetString("Player1Role", "");
                        if (string.IsNullOrEmpty(playerRole))
                        {
                            playerRole = PlayerPrefs.GetString("Player2Role", "");
                        }
                    }
                    if (playerRole != "Runner")
                    {
                        // 不是Runner，不允许触发
                        return;
                    }
                }
            }
            
            // 如果没有FusionPlayer组件，检查PlayerPrefs（后备方案）
            if (fusionPlayer == null)
            {
                string playerRole = PlayerPrefs.GetString("PlayerRole", "");
                if (string.IsNullOrEmpty(playerRole))
                {
                    // 尝试从Player1Role/Player2Role推断
                    // 这里需要判断这个playerObj对应哪个玩家
                    // 暂时允许，但记录警告
                    Debug.LogWarning($"NodeTrigger: 无法确定玩家角色，允许触发（可能不安全）");
                }
                else if (playerRole != "Runner")
                {
                    // 不是Runner，不允许触发
                    return;
                }
            }
            
            // 冷却时间检查：如果是同一个玩家，且距离上次触发时间太短，则忽略
            float currentTime = Time.time;
            if (lastTriggeredPlayer == playerObj && (currentTime - lastTriggerTime) < triggerCooldown)
            {
                return; // 冷却时间内，忽略触发
            }
            
            // 更新触发时间和玩家对象
            lastTriggerTime = currentTime;
            lastTriggeredPlayer = playerObj;
            
            if (uiController == null)
            {
                uiController = FindObjectOfType<GameUIController>();
                if (uiController == null)
                {
                    return;
                }
            }
            
            // 不管是否已解锁，都尝试触发（让GameUIController判断）
            uiController.OnNodeTriggered(nodeIndex);
            
            // 如果还没解锁，播放解锁效果
            if (!isUnlocked)
            {
                isUnlocked = true;
                PlayUnlockEffect();
            }
        }
    }
    
    void PlayUnlockEffect()
    {
        // 可以在这里添加视觉效果，如粒子、音效等
        // Debug.Log($"节点 {nodeIndex + 1} 被触发！");
    }
}

