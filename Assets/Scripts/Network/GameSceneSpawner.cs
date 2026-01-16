using UnityEngine;
using Fusion;
using FusionGame;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 确保游戏场景中的 NetworkObject（玩家、NPC）被正确注册到网络中
/// </summary>
public class GameSceneSpawner : MonoBehaviour
{
    void Awake()
    {
        FileLogger.Log("GameSceneSpawner: Awake 被调用");
    }
    
    void Start()
    {
        FileLogger.Log("GameSceneSpawner: Start 被调用");
        // 延迟执行，确保 NetworkRunner 已经准备好
        StartCoroutine(WaitAndRegisterObjects());
    }

    IEnumerator WaitAndRegisterObjects()
    {
        FileLogger.Log("GameSceneSpawner: Start 被调用");
        
        // 等待 NetworkRunner 准备好
        yield return new WaitForSeconds(0.5f);
        
        var runner = FusionNetworkManager.Instance?.Runner;
        if (runner == null || !runner.IsRunning)
        {
            FileLogger.Log("GameSceneSpawner: NetworkRunner 未运行，重试中...");
            yield return new WaitForSeconds(0.5f);
            runner = FusionNetworkManager.Instance?.Runner;
            if (runner == null || !runner.IsRunning)
            {
                FileLogger.Log("GameSceneSpawner: NetworkRunner 仍未运行，无法注册场景对象");
                yield break;
            }
        }

        FileLogger.Log("GameSceneSpawner: 开始注册场景对象");

        // 核心修复：确保NetworkGameStateManager存在并已注册（Host和Client都需要）
        // 使用RegisterSceneObjects注册，这样客户端也能访问
        NetworkGameStateManager stateManager = FindObjectOfType<NetworkGameStateManager>();
        NetworkObject stateManagerNetObj = null;
        
        if (stateManager == null)
        {
            GameObject stateManagerObj = new GameObject("NetworkGameStateManager");
            stateManagerNetObj = stateManagerObj.AddComponent<NetworkObject>();
            stateManager = stateManagerObj.AddComponent<NetworkGameStateManager>();
            
            FileLogger.Log("GameSceneSpawner: 创建了新的NetworkGameStateManager");
            Debug.Log("GameSceneSpawner: 创建了新的NetworkGameStateManager");
        }
        else
        {
            stateManagerNetObj = stateManager.GetComponent<NetworkObject>();
        }
        
        // 确保NetworkGameStateManager已注册（Host负责注册，Client等待同步）
        if (stateManagerNetObj != null && !stateManagerNetObj.Id.IsValid)
        {
            // 只有Host才能注册场景对象
            if (runner.IsServer)
            {
                FileLogger.Log("GameSceneSpawner: Host 开始注册NetworkGameStateManager");
                var currentScene = SceneManager.GetActiveScene();
                var sceneManager = runner.GetComponent<NetworkSceneManagerDefault>();
                if (sceneManager != null)
                {
                    var sceneRef = sceneManager.GetSceneRef(currentScene.path);
                    if (!sceneRef.IsValid && currentScene.buildIndex >= 0)
                    {
                        sceneRef = SceneRef.FromIndex(currentScene.buildIndex);
                    }
                    
                    if (sceneRef.IsValid)
                    {
                        runner.RegisterSceneObjects(sceneRef, new NetworkObject[] { stateManagerNetObj });
                        FileLogger.Log("GameSceneSpawner: NetworkGameStateManager 已注册到场景（使用RegisterSceneObjects）");
                        Debug.Log("GameSceneSpawner: NetworkGameStateManager 已注册到场景");
                    }
                    else
                    {
                        FileLogger.Log("GameSceneSpawner: 无法获取有效的SceneRef，NetworkGameStateManager注册失败");
                        Debug.LogError("GameSceneSpawner: 无法获取有效的SceneRef，NetworkGameStateManager注册失败");
                    }
                }
                else
                {
                    FileLogger.Log("GameSceneSpawner: 未找到NetworkSceneManagerDefault，NetworkGameStateManager注册失败");
                    Debug.LogError("GameSceneSpawner: 未找到NetworkSceneManagerDefault，NetworkGameStateManager注册失败");
                }
            }
            else
            {
                FileLogger.Log("GameSceneSpawner: 客户端等待Host注册NetworkGameStateManager");
                Debug.Log("GameSceneSpawner: 客户端等待Host注册NetworkGameStateManager");
            }
        }
        else if (stateManagerNetObj != null && stateManagerNetObj.Id.IsValid)
        {
            FileLogger.Log("GameSceneSpawner: NetworkGameStateManager 已注册（ID有效）");
            Debug.Log("GameSceneSpawner: NetworkGameStateManager 已注册（ID有效）");
        }

        // 只有 Host 才能注册其他场景对象
        if (runner.IsServer)
        {
            FileLogger.Log("GameSceneSpawner: Host 开始注册场景对象");
            
            try
            {
                var currentScene = SceneManager.GetActiveScene();
                FileLogger.Log($"GameSceneSpawner: 当前场景: {currentScene.name}, BuildIndex: {currentScene.buildIndex}");
                
                // 查找所有 NetworkObject（包括未激活的），但过滤掉子部件
                var allNetworkObjects = FindObjectsOfType<NetworkObject>(true);
                var validNetworkObjects = new System.Collections.Generic.List<NetworkObject>();
                
                foreach (var netObj in allNetworkObjects)
                {
                    if (netObj == null) continue;
                    
                    var go = netObj.gameObject;
                    string objName = go.name;
                    
                    // 关键过滤1：排除所有深层子对象（无论是否有FusionNPC组件）
                    // 深层子对象 = 有父对象，且父对象也有父对象
                    if (go.transform.parent != null && go.transform.parent.parent != null)
                    {
                        FileLogger.Log($"GameSceneSpawner: 跳过深层子对象: {objName}");
                        continue; // 跳过深层子对象（NPC身体部件）
                    }
                    
                    // 关键过滤2：排除名称包含常见NPC身体部件关键词的对象
                    // 但是：如果对象有NPCController和CharacterController，说明是完整的NPC，不应该被过滤
                    // 因为普通NPC的名称可能包含_lod等关键词，但它们仍然是完整的NPC
                    bool hasNPCController = go.GetComponent<NPCController>() != null;
                    bool hasCharacterController = go.GetComponent<CharacterController>() != null;
                    bool hasFusionNPC = go.GetComponent<FusionNPC>() != null;
                    
                    // 如果是完整的NPC（有NPCController和CharacterController），跳过身体部件过滤
                    // 这样普通NPC（如b_npc_hmn_01m_arms6_lod1）就不会被过滤掉
                    if (!(hasNPCController && hasCharacterController))
                    {
                        string[] bodyPartKeywords = { "_arms", "_torso", "_head", "_lowerbody", "_upperbody", 
                                                      "_haircut", "_hairfacial", "_shoe", "_pants", "_sleeves", 
                                                      "_frontal", "_fingers", "_parts" };
                        // 注意：不再过滤_lod，因为普通NPC的名称可能包含_lod（如b_npc_hmn_01m_arms6_lod1）
                        bool isBodyPart = false;
                        foreach (var keyword in bodyPartKeywords)
                        {
                            if (objName.Contains(keyword))
                            {
                                isBodyPart = true;
                                break;
                            }
                        }
                        if (isBodyPart)
                        {
                            FileLogger.Log($"GameSceneSpawner: 跳过NPC身体部件: {objName}");
                            continue; // 跳过身体部件
                        }
                    }
                    else
                    {
                        // 有NPCController和CharacterController，是完整的NPC，应该注册
                        FileLogger.Log($"GameSceneSpawner: 检测到完整NPC（有NPCController和CharacterController）: {objName}，不会被过滤");
                    }
                    
                    // 关键过滤3：必须有CharacterController（真正的NPC/玩家才有）
                    if (go.GetComponent<CharacterController>() == null)
                    {
                        // 如果没有CharacterController，检查是否是FusionPlayer（玩家对象可能没有CharacterController）
                        if (go.GetComponent<FusionPlayer>() == null)
                        {
                            FileLogger.Log($"GameSceneSpawner: 跳过无CharacterController且非FusionPlayer的对象: {objName}");
                            continue; // 跳过没有CharacterController且不是FusionPlayer的对象
                        }
                    }
                    
                    // 关键过滤4：过滤 FusionPlayer：只允许真正的玩家对象
                    var fusionPlayer = go.GetComponent<FusionPlayer>();
                    if (fusionPlayer != null)
                    {
                        // 排除NPC对象（名称以npc_开头或包含NPC）
                        if (objName.StartsWith("npc_") || objName.Contains("NPC") || objName.Contains("npc_"))
                        {
                            FileLogger.Log($"GameSceneSpawner: 跳过NPC对象（即使有FusionPlayer组件）: {objName}");
                            continue; // 明确跳过NPC对象
                        }
                        
                        // 必须有PlayerController或Player标签（真正的玩家对象）
                        if (go.GetComponent<PlayerController>() == null && !go.CompareTag("Player"))
                        {
                            // 例外：StudentCouncil_Hidden对象可能没有PlayerController
                            if (!objName.Contains("StudentCouncil_Hidden") && !objName.Contains("StudentCouncil"))
                            {
                                FileLogger.Log($"GameSceneSpawner: 跳过无PlayerController且非Player标签的FusionPlayer对象: {objName}");
                                continue; // 跳过既没有PlayerController也不是Player标签的对象
                            }
                        }
                    }
                    
                    // 核心修改：NPC不需要网络同步，它们应该像单人游戏一样工作
                    // 只传输胜利/失败信息，不需要传输NPC位置或状态
                    // 所以跳过所有NPC的NetworkObject注册
                    var fusionNPC = go.GetComponent<FusionNPC>();
                    if (fusionNPC != null || hasNPCController)
                    {
                        // 不能是玩家对象
                        if (go.CompareTag("Player") || go.GetComponent<PlayerController>() != null)
                        {
                            FileLogger.Log($"GameSceneSpawner: 跳过玩家对象（有FusionNPC/NPCController组件）: {objName}");
                            continue; // 跳过玩家对象
                        }
                        
                        // 核心修改：所有NPC都不注册到网络中，让它们像单人游戏一样工作
                        FileLogger.Log($"GameSceneSpawner: 跳过NPC对象（NPC不需要网络同步，像单人游戏一样工作）: {objName}");
                        continue; // 跳过所有NPC
                    }
                    
                    // 通过所有过滤，添加到有效列表
                    validNetworkObjects.Add(netObj);
                    FileLogger.Log($"GameSceneSpawner: 接受有效NetworkObject: {objName}");
                }
                
                // 核心修改：NPC不需要网络同步，它们应该像单人游戏一样工作
                // 不需要为NPC添加NetworkObject或FusionNPC组件
                // 只传输胜利/失败信息，不需要传输NPC位置或状态
                FileLogger.Log("GameSceneSpawner: NPC不需要网络同步，让它们像单人游戏一样工作");
                
                FileLogger.Log($"GameSceneSpawner: 找到 {allNetworkObjects.Length} 个 NetworkObject，过滤后 {validNetworkObjects.Count} 个有效对象");
                
                if (validNetworkObjects.Count > 0)
                {
                    var sceneManager = runner.GetComponent<NetworkSceneManagerDefault>();
                    if (sceneManager != null)
                    {
                        var sceneRef = sceneManager.GetSceneRef(currentScene.path);
                        if (!sceneRef.IsValid && currentScene.buildIndex >= 0)
                        {
                            sceneRef = SceneRef.FromIndex(currentScene.buildIndex);
                        }
                        
                        if (sceneRef.IsValid)
                        {
                            runner.RegisterSceneObjects(sceneRef, validNetworkObjects.ToArray());
                            FileLogger.Log($"GameSceneSpawner: 已注册 {validNetworkObjects.Count} 个有效场景对象到网络中 (SceneRef: {sceneRef})");
                        }
                        else
                        {
                            FileLogger.Log($"GameSceneSpawner: 无法获取有效的 SceneRef");
                        }
                    }
                    else
                    {
                        FileLogger.Log($"GameSceneSpawner: 未找到 NetworkSceneManagerDefault 组件");
                    }
                }
                else
                {
                    FileLogger.Log($"GameSceneSpawner: 场景中没有找到 NetworkObject");
                }
            }
            catch (System.Exception e)
            {
                FileLogger.Log($"GameSceneSpawner: 注册场景对象失败: {e.Message}\n{e.StackTrace}");
            }
        }
        else
        {
            FileLogger.Log("GameSceneSpawner: 客户端等待 Host 注册场景对象");
        }
    }
}
