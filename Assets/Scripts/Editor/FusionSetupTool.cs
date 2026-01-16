using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using Fusion;
using FusionGame;

/// <summary>
/// 一键配置 Photon Fusion：不改 UI，只自动补齐场景中的 Fusion 组件挂载。
/// </summary>
public static class FusionSetupTool
{
    private const string ChoiceScenePath = "Assets/Olympic_Stadium/choice.unity";
    private const string OnlineScenePath = "Assets/Olympic_Stadium/online.unity";
    private const string GameScenePath = "Assets/Olympic_Stadium/GameScene.unity";

    [MenuItem("Tools/联机工具/Fusion/一键配置 online + GameScene")]
    public static void SetupOnlineAndGameScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        var activeScene = SceneManager.GetActiveScene().path;

        try
        {
            SetupOnlineScene();
            SetupGameScene();

            EditorUtility.DisplayDialog(
                "完成",
                "Fusion 一键配置完成：\n- online: 已创建/更新 FusionLobbyManager(NetworkObject + FusionLobbyManager)\n- GameScene: 已给 PlayerController/NPCController 批量添加 NetworkObject + FusionPlayer/FusionNPC\n\n接下来：运行一次游戏测试（两台机器创建/加入同房间号）。",
                "确定"
            );
        }
        finally
        {
            // 尽量恢复原场景
            if (!string.IsNullOrEmpty(activeScene))
            {
                EditorSceneManager.OpenScene(activeScene);
            }
        }
    }

    [MenuItem("Tools/联机工具/Fusion/仅配置 online")]
    public static void SetupOnlineOnly()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        SetupOnlineScene();
        EditorUtility.DisplayDialog("完成", "online 场景 Fusion 配置完成。", "确定");
    }

    [MenuItem("Tools/联机工具/Fusion/仅配置 GameScene")]
    public static void SetupGameOnly()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        SetupGameScene();
        EditorUtility.DisplayDialog("完成", "GameScene 场景 Fusion 配置完成。", "确定");
    }

    private static void SetupOnlineScene()
    {
        var scene = EditorSceneManager.OpenScene(OnlineScenePath, OpenSceneMode.Single);

        // 1) 创建或查找 FusionLobbyManager 容器
        var lobbyGo = GameObject.Find("FusionLobbyManager");
        if (lobbyGo == null)
        {
            lobbyGo = new GameObject("FusionLobbyManager");
            Undo.RegisterCreatedObjectUndo(lobbyGo, "Create FusionLobbyManager");
        }

        // 2) 确保有 NetworkObject（Fusion 的 NetworkBehaviour 需要）
        var netObj = lobbyGo.GetComponent<NetworkObject>();
        if (netObj == null)
        {
            netObj = Undo.AddComponent<NetworkObject>(lobbyGo);
        }

        // 3) 确保有 FusionLobbyManager
        var lobbyMgr = lobbyGo.GetComponent<FusionLobbyManager>();
        if (lobbyMgr == null)
        {
            lobbyMgr = Undo.AddComponent<FusionLobbyManager>(lobbyGo);
        }

        // 4) 尝试把大厅控制器上的 gameSceneName 同步一下（不改 UI，只保证字段一致）
        var uiLobby = Object.FindObjectOfType<MultiplayerLobbyController>();
        if (uiLobby != null)
        {
            lobbyMgr.gameSceneName = uiLobby.gameSceneName;
        }

        // 5) 确保有 FusionLobbySpawner（自动 Spawn 管理器）
        var spawner = Object.FindObjectOfType<FusionLobbySpawner>();
        if (spawner == null)
        {
            var spawnerGo = new GameObject("FusionLobbySpawner");
            Undo.RegisterCreatedObjectUndo(spawnerGo, "Create FusionLobbySpawner");
            Undo.AddComponent<FusionLobbySpawner>(spawnerGo);
        }

        // 6) 确保有 EventSystem（UI 按钮需要）
        var eventSystem = Object.FindObjectOfType<EventSystem>();
        if (eventSystem == null)
        {
            var eventSystemGo = new GameObject("EventSystem");
            Undo.RegisterCreatedObjectUndo(eventSystemGo, "Create EventSystem");
            eventSystem = Undo.AddComponent<EventSystem>(eventSystemGo);
            Undo.AddComponent<StandaloneInputModule>(eventSystemGo);
            Debug.Log("FusionSetupTool: 已创建 EventSystem（UI 按钮需要）");
        }
        else
        {
            // 确保有 StandaloneInputModule
            if (eventSystem.GetComponent<StandaloneInputModule>() == null)
            {
                Undo.AddComponent<StandaloneInputModule>(eventSystem.gameObject);
                Debug.Log("FusionSetupTool: 已为 EventSystem 添加 StandaloneInputModule");
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void SetupGameScene()
    {
        var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

        // 0) 确保有 GameSceneCameraSetup（摄像机设置）
        var cameraSetup = Object.FindObjectOfType<GameSceneCameraSetup>();
        if (cameraSetup == null)
        {
            var cameraSetupGo = new GameObject("GameSceneCameraSetup");
            Undo.RegisterCreatedObjectUndo(cameraSetupGo, "Create GameSceneCameraSetup");
            Undo.AddComponent<GameSceneCameraSetup>(cameraSetupGo);
            Debug.Log("FusionSetupTool: 已创建 GameSceneCameraSetup（摄像机设置）");
        }

        // 0.5) 确保有 GameSceneSpawner（场景对象注册器）
        var sceneSpawner = Object.FindObjectOfType<GameSceneSpawner>();
        if (sceneSpawner == null)
        {
            var spawnerGo = new GameObject("GameSceneSpawner");
            Undo.RegisterCreatedObjectUndo(spawnerGo, "Create GameSceneSpawner");
            Undo.AddComponent<GameSceneSpawner>(spawnerGo);
            Debug.Log("FusionSetupTool: 已创建 GameSceneSpawner（场景对象注册器）");
        }

        // 1) 玩家：找到所有带 PlayerController 的对象
        var players = Object.FindObjectsOfType<PlayerController>(true);
        foreach (var p in players)
        {
            var go = p.gameObject;
            EnsureNetworkObject(go);

            var fp = go.GetComponent<FusionPlayer>();
            if (fp == null)
            {
                Undo.AddComponent<FusionPlayer>(go);
            }
        }

        // 2) NPC：找到所有带 NPCController 的对象，但过滤掉子部件和玩家对象
        var npcs = Object.FindObjectsOfType<NPCController>(true);
        int validNPCCount = 0;
        foreach (var n in npcs)
        {
            var go = n.gameObject;
            
            // 过滤条件：只处理真正的 NPC
            // 1. 必须有 CharacterController（子部件通常没有）
            if (go.GetComponent<CharacterController>() == null)
            {
                continue; // 跳过子部件
            }
            
            // 2. 不能是玩家对象
            if (go.CompareTag("Player") || go.GetComponent<PlayerController>() != null)
            {
                continue; // 跳过玩家对象
            }
            
            // 3. 必须是根对象或只有一层父对象（避免深层子部件）
            if (go.transform.parent != null && go.transform.parent.parent != null)
            {
                continue; // 跳过深层子对象
            }
            
            // 4. 必须有 NPC Tag 或 NPCController
            if (!go.CompareTag("NPC") && n == null)
            {
                continue; // 跳过没有 NPC 标识的对象
            }
            
            // 通过所有过滤条件，这是真正的 NPC
            EnsureNetworkObject(go);

            var fn = go.GetComponent<FusionNPC>();
            if (fn == null)
            {
                Undo.AddComponent<FusionNPC>(go);
                validNPCCount++;
            }
        }
        
        Debug.Log($"FusionSetupTool: 已为 {validNPCCount} 个真正的 NPC 添加 FusionNPC 组件（已过滤子部件）");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void EnsureNetworkObject(GameObject go)
    {
        var netObj = go.GetComponent<NetworkObject>();
        if (netObj == null)
        {
            Undo.AddComponent<NetworkObject>(go);
        }
    }
}

