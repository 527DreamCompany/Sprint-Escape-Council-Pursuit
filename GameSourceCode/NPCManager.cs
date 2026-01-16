using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// NPC管理器 - 管理所有NPC的行为
/// </summary>
public class NPCManager : MonoBehaviour
{
    [Header("NPC设置")]
    public List<GameObject> npcObjects = new List<GameObject>(); // NPC对象列表
    
    private GameUIController gameUIController;
    private List<NPCController> npcControllers = new List<NPCController>();
    private bool gameCompleted = false;
    
    void Start()
    {
        gameUIController = FindObjectOfType<GameUIController>();
        
        // 自动查找所有NPC（如果列表为空）
        if (npcObjects.Count == 0)
        {
            FindAllNPCs();
        }
        
        // 初始化所有NPC控制器
        InitializeNPCs();
        
        Debug.Log($"NPCManager初始化完成 - 找到 {npcControllers.Count} 个NPC");
    }
    
    void Update()
    {
        if (gameUIController == null)
        {
            gameUIController = FindObjectOfType<GameUIController>();
        }
        
        // 如果游戏已完成，不需要更新
        if (gameCompleted)
        {
            return;
        }
        
        // 检查游戏是否完成
        if (gameUIController != null && gameUIController.IsGameCompleted())
        {
            if (!gameCompleted)
            {
                OnGameCompleted();
            }
        }
    }
    
    /// <summary>
    /// 检查对象是否是NPC的根对象（不是子对象，也不是NPCManager或玩家）
    /// </summary>
    bool IsValidNPCRoot(GameObject obj)
    {
        if (obj == null) return false;
        
        // 排除NPCManager本身（通过组件和名称双重检查）
        if (obj.GetComponent<NPCManager>() != null || obj.name == "NPCManager" || obj.name.Contains("NPCManager"))
        {
            return false;
        }
        
        // 检查是否是玩家（多种方式检查，更严格）
        // 方式1：检查PlayerController组件
        if (obj.GetComponent<PlayerController>() != null)
        {
            return false;
        }
        
        // 方式2：检查Player标签
        if (obj.CompareTag("Player"))
        {
            return false;
        }
        
        // 方式3：检查是否是已知的玩家对象名称
        string objName = obj.name;
        if (objName == "npc_csl_00_character_01m_01" || objName.Contains("character_01m_01"))
        {
            // 如果名称匹配玩家对象，但还没有PlayerController，也排除（可能是玩家对象）
            if (obj.GetComponent<PlayerController>() == null && !obj.CompareTag("Player"))
            {
                // 如果对象名称是玩家对象，即使没有PlayerController，也排除
                // 因为玩家对象不应该有NPCController
                return false;
            }
        }
        
        // 只处理根对象（没有父对象，或者父对象是场景根）
        // 如果对象有父对象，且父对象不是场景根，则它是子对象，不应该被处理
        if (obj.transform.parent != null && obj.transform.parent != obj.transform.root)
        {
            // 检查父对象是否有NPCController，如果有，说明这是子对象
            if (obj.transform.parent.GetComponentInParent<NPCController>() != null)
            {
                return false;
            }
        }
        
        return true;
    }
    
    /// <summary>
    /// 自动查找所有NPC对象（只查找根对象）
    /// </summary>
    void FindAllNPCs()
    {
        // 查找所有带有NPCController组件的对象，但只保留根对象
        NPCController[] foundNPCs = FindObjectsOfType<NPCController>();
        foreach (NPCController npc in foundNPCs)
        {
            if (npc == null || npc.gameObject == null) continue;
            
            // 获取根对象（NPC的根GameObject）
            GameObject rootObj = npc.transform.root.gameObject;
            
            // 如果对象是玩家，移除NPCController（玩家不应该有NPCController）
            if (!IsValidNPCRoot(rootObj))
            {
                // 这是玩家或其他无效对象，移除NPCController
                if (rootObj.GetComponent<PlayerController>() != null || rootObj.CompareTag("Player"))
                {
                    Debug.LogWarning($"发现玩家对象 {rootObj.name} 上有NPCController组件，正在移除...");
                    Destroy(npc);
                }
                continue; // 跳过玩家对象
            }
            
            // 只处理有效的NPC根对象
            if (!npcObjects.Contains(rootObj))
            {
                // 如果NPCController在子对象上，需要移动到根对象
                if (npc.gameObject != rootObj)
                {
                    // 移除子对象上的NPCController（运行时使用Destroy）
                    Destroy(npc);
                    // 在根对象上添加NPCController（如果还没有）
                    if (rootObj.GetComponent<NPCController>() == null)
                    {
                        rootObj.AddComponent<NPCController>();
                    }
                }
                npcObjects.Add(rootObj);
            }
        }
        
        // 如果还是找不到，尝试查找标签为"NPC"的对象（只查找根对象）
        if (npcObjects.Count == 0)
        {
            GameObject[] taggedNPCs = GameObject.FindGameObjectsWithTag("NPC");
            foreach (GameObject npc in taggedNPCs)
            {
                GameObject rootObj = npc.transform.root.gameObject;
                if (IsValidNPCRoot(rootObj) && !npcObjects.Contains(rootObj))
                {
                    npcObjects.Add(rootObj);
                }
            }
        }
        
        Debug.Log($"自动查找到 {npcObjects.Count} 个NPC根对象");
    }
    
    /// <summary>
    /// 初始化所有NPC（确保只处理根对象）
    /// </summary>
    void InitializeNPCs()
    {
        npcControllers.Clear();
        
        // 清理列表，移除无效对象（包括玩家）
        for (int i = npcObjects.Count - 1; i >= 0; i--)
        {
            if (npcObjects[i] == null || !IsValidNPCRoot(npcObjects[i]))
            {
                // 如果是玩家对象，移除其上的NPCController
                if (npcObjects[i] != null)
                {
                    PlayerController playerController = npcObjects[i].GetComponent<PlayerController>();
                    if (playerController != null || npcObjects[i].CompareTag("Player"))
                    {
                        Debug.LogWarning($"发现玩家对象 {npcObjects[i].name} 在NPC列表中，正在移除NPCController...");
                        NPCController npcController = npcObjects[i].GetComponent<NPCController>();
                        if (npcController != null)
                        {
                            Destroy(npcController);
                        }
                    }
                }
                npcObjects.RemoveAt(i);
            }
        }
        
        // 先更新列表，确保所有对象都是根对象
        for (int i = 0; i < npcObjects.Count; i++)
        {
            if (npcObjects[i] == null) continue;
            GameObject rootObj = npcObjects[i].transform.root.gameObject;
            if (rootObj != npcObjects[i])
            {
                npcObjects[i] = rootObj;
            }
        }
        
        // 去重
        HashSet<GameObject> uniqueNPCs = new HashSet<GameObject>(npcObjects);
        npcObjects = new List<GameObject>(uniqueNPCs);
        
        foreach (GameObject npcObj in npcObjects)
        {
            if (npcObj == null) continue;
            
            // 确保是根对象
            GameObject rootObj = npcObj.transform.root.gameObject;
            
            // 移除所有子对象上的NPCController（运行时使用Destroy）
            NPCController[] childControllers = rootObj.GetComponentsInChildren<NPCController>();
            foreach (NPCController childController in childControllers)
            {
                if (childController.gameObject != rootObj)
                {
                    Destroy(childController);
                }
            }
            
            // 在根对象上添加或获取NPCController
            NPCController npcController = rootObj.GetComponent<NPCController>();
            if (npcController == null)
            {
                npcController = rootObj.AddComponent<NPCController>();
            }
            
            if (!npcControllers.Contains(npcController))
            {
                npcControllers.Add(npcController);
            }
        }
    }
    
    /// <summary>
    /// 游戏完成时的处理
    /// </summary>
    public void OnGameCompleted()
    {
        gameCompleted = true;
        
        // 暂停所有NPC
        foreach (NPCController npc in npcControllers)
        {
            if (npc != null)
            {
                npc.SetState(NPCController.NPCState.Paused);
            }
        }
        
        Debug.Log("NPCManager: 游戏完成，所有NPC已暂停");
    }
    
    /// <summary>
    /// 添加NPC到管理器（只接受根对象）
    /// </summary>
    public void AddNPC(GameObject npcObject)
    {
        if (npcObject == null) return;
        
        // 获取根对象
        GameObject rootObj = npcObject.transform.root.gameObject;
        
        // 验证是否是有效的NPC根对象
        if (!IsValidNPCRoot(rootObj))
        {
            return;
        }
        
        if (!npcObjects.Contains(rootObj))
        {
            npcObjects.Add(rootObj);
            
            // 移除所有子对象上的NPCController（运行时使用Destroy）
            NPCController[] childControllers = rootObj.GetComponentsInChildren<NPCController>();
            foreach (NPCController childController in childControllers)
            {
                if (childController.gameObject != rootObj)
                {
                    Destroy(childController);
                }
            }
            
            // 在根对象上添加或获取NPCController
            NPCController npcController = rootObj.GetComponent<NPCController>();
            if (npcController == null)
            {
                npcController = rootObj.AddComponent<NPCController>();
            }
            
            if (!npcControllers.Contains(npcController))
            {
                npcControllers.Add(npcController);
            }
        }
    }
    
    /// <summary>
    /// 移除NPC
    /// </summary>
    public void RemoveNPC(GameObject npcObject)
    {
        if (npcObjects.Contains(npcObject))
        {
            npcObjects.Remove(npcObject);
            
            NPCController npcController = npcObject.GetComponent<NPCController>();
            if (npcController != null && npcControllers.Contains(npcController))
            {
                npcControllers.Remove(npcController);
            }
        }
    }
    
    /// <summary>
    /// 获取所有NPC控制器
    /// </summary>
    public List<NPCController> GetNPCControllers()
    {
        return npcControllers;
    }
}

