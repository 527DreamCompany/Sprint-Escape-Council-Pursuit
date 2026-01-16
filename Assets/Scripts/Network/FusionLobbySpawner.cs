using UnityEngine;
using Fusion;
using FusionGame;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// 确保场景中的 FusionLobbyManager 被正确 Spawn 到网络中
/// 由于我们使用 SceneManager.LoadScene 手动加载场景，需要手动 Spawn NetworkObject
/// </summary>
public class FusionLobbySpawner : MonoBehaviour
{
    void Start()
    {
        // 延迟一帧，确保 NetworkRunner 已经准备好
        StartCoroutine(WaitAndSpawnLobbyManager());
    }

    IEnumerator WaitAndSpawnLobbyManager()
    {
        // 等待 NetworkRunner 准备好
        yield return new WaitForSeconds(0.3f);
        
        var runner = FusionNetworkManager.Instance?.Runner;
        if (runner == null || !runner.IsRunning)
        {
            Debug.LogWarning("FusionLobbySpawner: NetworkRunner 未运行，重试中...");
            yield return new WaitForSeconds(0.5f);
            runner = FusionNetworkManager.Instance?.Runner;
            if (runner == null || !runner.IsRunning)
            {
                Debug.LogError("FusionLobbySpawner: NetworkRunner 仍未运行，无法 Spawn FusionLobbyManager");
                yield break;
            }
        }

        // 查找场景中的 FusionLobbyManager
        var lobbyMgr = FindObjectOfType<FusionLobbyManager>();
        if (lobbyMgr == null)
        {
            Debug.LogError("FusionLobbySpawner: 场景中未找到 FusionLobbyManager！请运行 Tools/联机工具/Fusion/一键配置 online + GameScene");
            yield break;
        }

        // 检查 NetworkObject
        var netObj = lobbyMgr.GetComponent<NetworkObject>();
        if (netObj == null)
        {
            Debug.LogError("FusionLobbySpawner: FusionLobbyManager 缺少 NetworkObject 组件！请运行 Tools/联机工具/Fusion/一键配置 online + GameScene");
            yield break;
        }

        // 检查是否已经被 Spawn
        if (netObj.Id.IsValid)
        {
            Debug.Log("FusionLobbySpawner: FusionLobbyManager 已注册到网络中");
            yield break;
        }

        // 只有 Host 才能 Spawn 对象
        if (runner.IsServer)
        {
            Debug.Log("FusionLobbySpawner: Host 开始注册场景对象");
            
            try
            {
                // 使用 NetworkSceneManagerDefault 来注册场景对象
                var sceneManager = runner.GetComponent<NetworkSceneManagerDefault>();
                if (sceneManager != null)
                {
                    var currentScene = SceneManager.GetActiveScene();
                    var sceneRef = sceneManager.GetSceneRef(currentScene.path);
                    
                    if (sceneRef.IsValid)
                    {
                        // 尝试注册场景对象
                        var sceneObjects = new NetworkObject[] { netObj };
                        runner.RegisterSceneObjects(sceneRef, sceneObjects);
                        Debug.Log($"FusionLobbySpawner: 已注册场景对象到网络中 (SceneRef: {sceneRef}, SceneName: {currentScene.name})");
                    }
                    else
                    {
                        Debug.LogWarning($"FusionLobbySpawner: 无法获取场景 SceneRef (SceneName: {currentScene.name}, Path: {currentScene.path})");
                        // 尝试使用场景索引
                        if (currentScene.buildIndex >= 0)
                        {
                            var sceneRefByIndex = SceneRef.FromIndex(currentScene.buildIndex);
                            var sceneObjects = new NetworkObject[] { netObj };
                            runner.RegisterSceneObjects(sceneRefByIndex, sceneObjects);
                            Debug.Log($"FusionLobbySpawner: 使用场景索引注册场景对象 (SceneRef: {sceneRefByIndex}, BuildIndex: {currentScene.buildIndex})");
                        }
                    }
                }
                else
                {
                    Debug.LogError("FusionLobbySpawner: 未找到 NetworkSceneManagerDefault 组件");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"FusionLobbySpawner: 注册场景对象失败: {e.Message}\n{e.StackTrace}");
            }
        }
        else
        {
            Debug.Log("FusionLobbySpawner: 客户端等待 Host 注册场景对象");
        }

        // 等待并检查是否成功
        yield return new WaitForSeconds(1f);
        CheckRegistration();
    }

    void CheckRegistration()
    {
        var lobbyMgr = FindObjectOfType<FusionLobbyManager>();
        if (lobbyMgr != null)
        {
            var netObj = lobbyMgr.GetComponent<NetworkObject>();
            if (netObj != null && netObj.Id.IsValid)
            {
                Debug.Log("FusionLobbySpawner: FusionLobbyManager 已成功注册到网络中");
            }
            else
            {
                Debug.LogWarning("FusionLobbySpawner: FusionLobbyManager 仍未注册到网络中。可能需要检查 PrefabTable 配置。");
            }
        }
    }
}
