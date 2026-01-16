using UnityEngine;

/// <summary>
/// 节点触发器 - 检测玩家经过节点
/// </summary>
public class NodeTrigger : MonoBehaviour
{
    [Header("节点设置")]
    public int nodeIndex = 0; // 节点索引（0-3）
    
    private GameUIController uiController;
    private bool isUnlocked = false;
    
    void Start()
    {
        uiController = FindObjectOfType<GameUIController>();
    }
    
    void OnTriggerEnter(Collider other)
    {
        Debug.Log($"NodeTrigger: OnTriggerEnter被调用 - 节点索引: {nodeIndex}, 碰撞对象: {other.name}, 根对象: {other.transform.root.name}");
        
        // 性能优化：只检测根对象，避免NPC的子对象（身体部位、LOD层级）触发
        GameObject rootObj = other.transform.root.gameObject;
        
        // 检测玩家（优先检查PlayerController组件，因为这是最可靠的判断方式）
        bool isPlayer = false;
        GameObject playerObj = null;
        
        // 方式1：优先检查PlayerController组件（最可靠，即使Tag错误也能检测到）
        PlayerController pc = rootObj.GetComponent<PlayerController>();
        if (pc != null)
        {
            isPlayer = true;
            playerObj = rootObj;
            Debug.Log($"NodeTrigger: 通过PlayerController检测到玩家: {rootObj.name} (Tag: {rootObj.tag})");
        }
        // 方式2：检查Tag（只检查根对象）
        else if (rootObj.CompareTag("Player"))
        {
            isPlayer = true;
            playerObj = rootObj;
            Debug.Log($"NodeTrigger: 通过Tag检测到玩家: {rootObj.name}");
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
                    Debug.Log($"NodeTrigger: 通过CharacterController+PlayerController检测到玩家: {rootObj.name}");
                }
            }
        }
        
        // 如果不是玩家，且是NPC tag，则忽略
        if (!isPlayer && rootObj.CompareTag("NPC"))
        {
            Debug.Log($"NodeTrigger: 忽略NPC对象 {rootObj.name}");
            return; // 直接返回，不处理NPC
        }
        
        if (isPlayer)
        {
            if (uiController == null)
            {
                uiController = FindObjectOfType<GameUIController>();
                if (uiController == null)
                {
                    Debug.LogError("NodeTrigger: 找不到GameUIController！");
                    return;
                }
            }
            
            Debug.Log($"NodeTrigger: 玩家触发节点 {nodeIndex}，调用GameUIController.OnNodeTriggered");
            
            // 不管是否已解锁，都尝试触发（让GameUIController判断）
            uiController.OnNodeTriggered(nodeIndex);
            
            // 如果还没解锁，播放解锁效果
            if (!isUnlocked)
            {
                isUnlocked = true;
                PlayUnlockEffect();
            }
        }
        else
        {
            Debug.LogWarning($"NodeTrigger: 未检测到玩家 - 碰撞对象: {other.name}, 根对象: {rootObj.name}, Tag: {rootObj.tag}");
        }
    }
    
    void PlayUnlockEffect()
    {
        // 可以在这里添加视觉效果，如粒子、音效等
        // Debug.Log($"节点 {nodeIndex + 1} 被触发！");
    }
}

