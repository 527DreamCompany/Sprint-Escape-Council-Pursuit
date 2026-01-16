using System.Threading.Tasks;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.SceneManagement;
using FusionGame;

namespace FusionGame
{
/// <summary>
/// 全局 Fusion 网络管理器：负责启动/停止 NetworkRunner，并在场景之间保持不销毁。
/// </summary>
public class FusionNetworkManager : MonoBehaviour, INetworkRunnerCallbacks
{
    public static FusionNetworkManager Instance { get; private set; }

    /// <summary>
    /// 当前的 NetworkRunner（Host 或 Client 共用）。
    /// </summary>
    public NetworkRunner Runner { get; private set; }

    /// <summary>
    /// 当前房间号（SessionName）。
    /// </summary>
    public string CurrentRoomCode { get; private set; }

    /// <summary>
    /// 是否为房主（CreateRoom 时为 true，JoinRoom 时为 false）。
    /// </summary>
    public bool IsHost { get; private set; }

    /// <summary>
    /// Runner 是否已经启动并在运行。
    /// </summary>
    public bool IsRunning => Runner != null && Runner.IsRunning;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        // 确保文件日志系统已启动
        if (FindObjectOfType<FileLogger>() == null)
        {
            var loggerObj = new GameObject("FileLogger");
            loggerObj.AddComponent<FileLogger>();
        }
        
        Debug.Log("FusionNetworkManager: Awake - 已设置为 DontDestroyOnLoad");
        FileLogger.Log("FusionNetworkManager: 已初始化");
    }

    /// <summary>
    /// 确保场景中有一个全局 FusionNetworkManager。
    /// 在调用 CreateRoom / JoinRoom 前可以安全调用。
    /// </summary>
    public static FusionNetworkManager EnsureInstance()
    {
        if (Instance != null) return Instance;

        var go = new GameObject("FusionNetworkManager");
        return go.AddComponent<FusionNetworkManager>();
    }

    /// <summary>
    /// 启动 Fusion 并加入/创建房间。
    /// </summary>
    public async Task StartGameAsync(string roomCode, bool asHost)
    {
        // 验证房间号
        if (string.IsNullOrEmpty(roomCode))
        {
            Debug.LogError("FusionNetworkManager: 房间号为空");
            FileLogger.Log("FusionNetworkManager: 房间号为空");
            throw new System.ArgumentException("房间号不能为空", nameof(roomCode));
        }

        if (roomCode.Length < 1 || roomCode.Length > 64)
        {
            Debug.LogError($"FusionNetworkManager: 房间号长度无效: {roomCode.Length}");
            FileLogger.Log($"FusionNetworkManager: 房间号长度无效: {roomCode.Length}");
            throw new System.ArgumentException($"房间号长度必须在1-64之间，当前: {roomCode.Length}", nameof(roomCode));
        }

        // 检查 AppId 配置
        try
        {
            // 使用反射或直接访问，避免命名空间问题
            // Fusion 会自动从 PhotonAppSettings.asset 读取配置，这里只做警告
            // 如果 AppId 未配置，StartGame 会返回 InvalidAuthentication 错误
            Debug.Log("FusionNetworkManager: 跳过 AppId 检查，Fusion 会在连接时自动验证");
            FileLogger.Log("FusionNetworkManager: 跳过 AppId 检查，Fusion 会在连接时自动验证");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"FusionNetworkManager: 检查 AppId 配置时出错: {e.Message}");
            FileLogger.Log($"FusionNetworkManager: 检查 AppId 配置时出错: {e.Message}");
            // 不抛出异常，继续尝试连接
        }

        // 检查 gameObject 是否存在
        if (gameObject == null)
        {
            Debug.LogError("FusionNetworkManager: gameObject 为 null，无法启动游戏");
            FileLogger.Log("FusionNetworkManager: gameObject 为 null，无法启动游戏");
            throw new System.Exception("FusionNetworkManager gameObject 已被销毁");
        }
        
        // 核心修复：无论 Runner 是否运行，只要存在就完全清理（避免重用错误）
        if (Runner != null)
        {
            Debug.Log($"FusionNetworkManager: 检测到旧的 Runner，正在清理... IsRunning: {Runner.IsRunning}");
            FileLogger.Log($"FusionNetworkManager: 检测到旧的 Runner，正在清理... IsRunning: {Runner.IsRunning}");
            
            try
            {
                // 如果正在运行，先 Shutdown
                if (Runner.IsRunning)
                {
                    Debug.Log("FusionNetworkManager: Runner 正在运行，先 Shutdown");
                    FileLogger.Log("FusionNetworkManager: Runner 正在运行，先 Shutdown");
                    var shutdownTask = Runner.Shutdown();
                    await shutdownTask;
                    await System.Threading.Tasks.Task.Delay(200); // 增加等待时间
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"FusionNetworkManager: Shutdown 时出错: {e.Message}");
                FileLogger.Log($"FusionNetworkManager: Shutdown 时出错: {e.Message}");
            }
            
            // 销毁旧的 Runner（无论是否运行）
            try
            {
                if (Runner != null)
                {
                    Debug.Log("FusionNetworkManager: 销毁旧的 Runner 组件");
                    FileLogger.Log("FusionNetworkManager: 销毁旧的 Runner 组件");
                    DestroyImmediate(Runner); // 使用 DestroyImmediate 立即销毁
                    Runner = null;
                    // 等待确保完全销毁
                    await System.Threading.Tasks.Task.Delay(200);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"FusionNetworkManager: 销毁 Runner 时出错: {e.Message}");
                FileLogger.Log($"FusionNetworkManager: 销毁 Runner 时出错: {e.Message}");
                Runner = null; // 强制清空引用
            }
        }
        
        // 确保 Runner 完全清理后再创建新的
        EnsureRunner();

        // 检查 Runner 是否成功创建
        if (Runner == null)
        {
            Debug.LogError("FusionNetworkManager: Runner 为 null，无法启动游戏");
            FileLogger.Log("FusionNetworkManager: Runner 为 null，无法启动游戏");
            throw new System.Exception("无法创建 NetworkRunner 组件");
        }

        // 检查 gameObject 是否仍然有效
        if (gameObject == null || Runner.gameObject == null)
        {
            Debug.LogError("FusionNetworkManager: gameObject 或 Runner.gameObject 为 null，无法启动游戏");
            FileLogger.Log("FusionNetworkManager: gameObject 或 Runner.gameObject 为 null，无法启动游戏");
            throw new System.Exception("FusionNetworkManager gameObject 已被销毁");
        }

        CurrentRoomCode = roomCode;
        IsHost = asHost;

        var mode = asHost ? GameMode.Host : GameMode.Client;

        // 使用默认的场景管理器
        var sceneManager = Runner.GetComponent<NetworkSceneManagerDefault>();
        if (sceneManager == null)
        {
            try
            {
                sceneManager = Runner.gameObject.AddComponent<NetworkSceneManagerDefault>();
                Debug.Log("FusionNetworkManager: 已添加 NetworkSceneManagerDefault");
                FileLogger.Log("FusionNetworkManager: 已添加 NetworkSceneManagerDefault");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"FusionNetworkManager: 添加 NetworkSceneManagerDefault 时出错: {e.Message}");
                FileLogger.Log($"FusionNetworkManager: 添加 NetworkSceneManagerDefault 时出错: {e.Message}");
                throw new System.Exception($"无法添加场景管理器: {e.Message}");
            }
        }

        // 添加 ObjectProvider（Fusion 需要）
        var objectProvider = Runner.GetComponent<NetworkObjectProviderDefault>();
        if (objectProvider == null)
        {
            try
            {
                objectProvider = Runner.gameObject.AddComponent<NetworkObjectProviderDefault>();
                Debug.Log("FusionNetworkManager: 已添加 NetworkObjectProviderDefault");
                FileLogger.Log("FusionNetworkManager: 已添加 NetworkObjectProviderDefault");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"FusionNetworkManager: 添加 NetworkObjectProviderDefault 时出错: {e.Message}");
                FileLogger.Log($"FusionNetworkManager: 添加 NetworkObjectProviderDefault 时出错: {e.Message}");
                throw new System.Exception($"无法添加对象提供者: {e.Message}");
            }
        }

        // 获取当前场景的 SceneRef（用于场景对象注册）
        SceneRef currentSceneRef = default;
        try
        {
            var currentScene = SceneManager.GetActiveScene();
            if (sceneManager != null)
            {
                currentSceneRef = sceneManager.GetSceneRef(currentScene.path);
                if (!currentSceneRef.IsValid && currentScene.buildIndex >= 0)
                {
                    currentSceneRef = SceneRef.FromIndex(currentScene.buildIndex);
                }
            }
            
            if (currentSceneRef.IsValid)
            {
                Debug.Log($"FusionNetworkManager: 当前场景 SceneRef: {currentSceneRef}, 场景名: {currentScene.name}");
                FileLogger.Log($"FusionNetworkManager: 当前场景 SceneRef: {currentSceneRef}, 场景名: {currentScene.name}");
            }
            else
            {
                Debug.LogWarning("FusionNetworkManager: 无法获取有效的 SceneRef，使用默认 NetworkSceneInfo");
                FileLogger.Log("FusionNetworkManager: 无法获取有效的 SceneRef，使用默认 NetworkSceneInfo");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"FusionNetworkManager: 获取 SceneRef 时出错: {e.Message}");
            FileLogger.Log($"FusionNetworkManager: 获取 SceneRef 时出错: {e.Message}");
        }
        
        // 构建 NetworkSceneInfo
        NetworkSceneInfo sceneInfo = new NetworkSceneInfo();
        if (currentSceneRef.IsValid)
        {
            sceneInfo.AddSceneRef(currentSceneRef, LoadSceneMode.Single);
            Debug.Log($"FusionNetworkManager: 使用 SceneRef: {currentSceneRef}");
            FileLogger.Log($"FusionNetworkManager: 使用 SceneRef: {currentSceneRef}");
        }
        else
        {
            Debug.Log("FusionNetworkManager: 使用空的 NetworkSceneInfo（保持当前场景）");
            FileLogger.Log("FusionNetworkManager: 使用空的 NetworkSceneInfo（保持当前场景）");
        }
        
        var startArgs = new StartGameArgs
        {
            GameMode = mode,
            SessionName = roomCode,
            Scene = sceneInfo,
            SceneManager = sceneManager,
            ObjectProvider = objectProvider,
            PlayerCount = 2, // 限制2个玩家
            IsOpen = true, // 房间开放，允许加入
            IsVisible = true, // 房间可见，可以在大厅列表中看到
            MatchmakingMode = Fusion.Photon.Realtime.MatchmakingMode.FillRoom // 填充房间模式
        };

        Debug.Log($"FusionNetworkManager: 准备 StartGame - Mode: {mode}, SessionName: '{roomCode}' (长度: {roomCode?.Length ?? 0}), Runner.IsRunning: {Runner.IsRunning}");
        FileLogger.Log($"FusionNetworkManager: 准备 StartGame - Mode: {mode}, SessionName: '{roomCode}' (长度: {roomCode?.Length ?? 0}), Runner.IsRunning: {Runner.IsRunning}");
        
        StartGameResult result;
        try
        {
            // 添加超时处理（最多等待30秒）
            var timeoutTask = System.Threading.Tasks.Task.Delay(30000); // 30秒超时
            var startGameTask = Runner.StartGame(startArgs);
            
            var completedTask = await System.Threading.Tasks.Task.WhenAny(startGameTask, timeoutTask);
            
            if (completedTask == timeoutTask)
            {
                // 超时了
                Debug.LogError("FusionNetworkManager: StartGame 超时（30秒）");
                FileLogger.Log("FusionNetworkManager: StartGame 超时（30秒）");
                throw new System.TimeoutException("连接超时，请检查网络或重试");
            }
            
            result = await startGameTask;
        }
        catch (System.TimeoutException)
        {
            throw; // 重新抛出超时异常
        }
        catch (System.Exception e)
        {
            Debug.LogError($"FusionNetworkManager: StartGame 抛出异常: {e.Message}\n{e.StackTrace}");
            FileLogger.Log($"FusionNetworkManager: StartGame 抛出异常: {e.Message}\n{e.StackTrace}");
            throw new System.Exception($"启动游戏时发生异常: {e.Message}", e);
        }
        
        if (result.Ok)
        {
            FileLogger.Log($"[关键] 网络启动成功: Mode={mode}, Room={roomCode}, IsRunning={Runner.IsRunning}");
            Debug.Log($"[关键] 网络启动成功: Mode={mode}, Room={roomCode}, IsRunning={Runner.IsRunning}");
        }
        else
        {
            FileLogger.Log($"[关键] 网络启动失败: Reason={result.ShutdownReason}, Room={roomCode}");
            Debug.LogError($"[关键] 网络启动失败: Reason={result.ShutdownReason}, Room={roomCode}");
            
            // 根据 ShutdownReason 提供更友好的错误信息
            string errorMessage = $"Fusion StartGame 失败: {result.ShutdownReason}";
            
            switch (result.ShutdownReason)
            {
                case ShutdownReason.Ok:
                    // Ok 通常表示正常关闭，但如果是创建/加入失败，可能是房间问题
                    if (asHost)
                    {
                        errorMessage = "创建房间失败，房间可能已存在";
                    }
                    else
                    {
                        errorMessage = "加入房间失败，房间可能不存在或已关闭";
                    }
                    break;
                    
                case ShutdownReason.Error:
                    errorMessage = "网络错误，请检查网络连接";
                    break;
                    
                case ShutdownReason.IncompatibleConfiguration:
                    errorMessage = "配置不兼容，请检查 Fusion 设置";
                    break;
                    
                case ShutdownReason.ServerInRoom:
                    errorMessage = "服务器已在房间中";
                    break;
                    
                case ShutdownReason.DisconnectedByPluginLogic:
                    errorMessage = "连接被插件逻辑断开";
                    break;
                    
                case ShutdownReason.GameClosed:
                    errorMessage = "游戏已关闭";
                    break;
                    
                case ShutdownReason.GameNotFound:
                    if (!asHost)
                    {
                        errorMessage = "房间不存在，请检查房间号";
                    }
                    break;
                    
                case ShutdownReason.MaxCcuReached:
                    errorMessage = "服务器人数已满";
                    break;
                    
                case ShutdownReason.InvalidRegion:
                    errorMessage = "无效的区域设置";
                    break;
                    
                case ShutdownReason.GameIdAlreadyExists:
                    if (asHost)
                    {
                        errorMessage = "房间已存在，请使用其他房间号";
                    }
                    break;
                    
                case ShutdownReason.GameIsFull:
                    if (!asHost)
                    {
                        errorMessage = "房间已满，无法加入";
                    }
                    break;
                    
                case ShutdownReason.InvalidAuthentication:
                    errorMessage = "认证失败，请检查 AppId 配置";
                    break;
                    
                default:
                    // 保持原始错误信息
                    break;
            }
            
            throw new System.Exception(errorMessage);
        }
    }

    void EnsureRunner()
    {
        // 检查 gameObject 是否存在
        if (gameObject == null)
        {
            Debug.LogError("FusionNetworkManager: gameObject 为 null，无法创建 NetworkRunner");
            FileLogger.Log("FusionNetworkManager: gameObject 为 null，无法创建 NetworkRunner");
            return;
        }

        // 核心修复：如果 Runner 已存在，无论状态如何都清理（避免重用错误）
        if (Runner != null)
        {
            Debug.Log($"FusionNetworkManager: EnsureRunner 检测到旧的 Runner，正在清理... IsRunning: {Runner.IsRunning}");
            FileLogger.Log($"FusionNetworkManager: EnsureRunner 检测到旧的 Runner，正在清理... IsRunning: {Runner.IsRunning}");
            
            // 销毁 Runner 组件（使用 DestroyImmediate 立即销毁）
            try
            {
                DestroyImmediate(Runner);
                Debug.Log("FusionNetworkManager: EnsureRunner - Runner 组件已销毁");
                FileLogger.Log("FusionNetworkManager: EnsureRunner - Runner 组件已销毁");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"FusionNetworkManager: EnsureRunner - 销毁 Runner 时出错: {e.Message}");
                FileLogger.Log($"FusionNetworkManager: EnsureRunner - 销毁 Runner 时出错: {e.Message}");
            }
            
            Runner = null;
        }

        // 再次检查 gameObject 是否存在（可能在异步操作中被销毁）
        if (gameObject == null)
        {
            Debug.LogError("FusionNetworkManager: gameObject 在创建 Runner 前被销毁");
            FileLogger.Log("FusionNetworkManager: gameObject 在创建 Runner 前被销毁");
            return;
        }

        // 检查是否已经有 NetworkRunner 组件（防止重复添加）
        NetworkRunner existingRunner = gameObject.GetComponent<NetworkRunner>();
        if (existingRunner != null)
        {
            Debug.LogWarning("FusionNetworkManager: 检测到已存在的 NetworkRunner 组件，正在移除");
            FileLogger.Log("FusionNetworkManager: 检测到已存在的 NetworkRunner 组件，正在移除");
            try
            {
                DestroyImmediate(existingRunner);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"FusionNetworkManager: 移除已存在的 NetworkRunner 时出错: {e.Message}");
                FileLogger.Log($"FusionNetworkManager: 移除已存在的 NetworkRunner 时出错: {e.Message}");
            }
        }

        // 创建新的 Runner
        try
        {
            Runner = gameObject.AddComponent<NetworkRunner>();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"FusionNetworkManager: 创建 NetworkRunner 组件时出错: {e.Message}");
            FileLogger.Log($"FusionNetworkManager: 创建 NetworkRunner 组件时出错: {e.Message}");
            Runner = null;
            return;
        }
        
        if (Runner == null)
        {
            Debug.LogError("FusionNetworkManager: 无法创建 NetworkRunner 组件");
            FileLogger.Log("FusionNetworkManager: 无法创建 NetworkRunner 组件");
            return;
        }
        
        Runner.ProvideInput = true; // 允许本地端提供输入（后续游戏场景会用到）
        
        // 注册回调（重要：确保网络事件能被正确处理）
        try
        {
            Runner.AddCallbacks(this);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"FusionNetworkManager: 注册回调时出错: {e.Message}");
            FileLogger.Log($"FusionNetworkManager: 注册回调时出错: {e.Message}");
        }
        
        // 确保 Runner 不会被销毁
        if (Runner.gameObject != null)
        {
            DontDestroyOnLoad(Runner.gameObject);
        }
        
        Debug.Log("FusionNetworkManager: 已创建新的 NetworkRunner 并注册回调");
        FileLogger.Log("FusionNetworkManager: 已创建新的 NetworkRunner 并注册回调");
    }

    #region INetworkRunnerCallbacks 空实现（后面需要时再填）

    public void OnConnectedToServer(NetworkRunner runner) 
    {
        Debug.Log($"FusionNetworkManager: OnConnectedToServer - 已连接到服务器");
        FileLogger.Log($"FusionNetworkManager: OnConnectedToServer - 已连接到服务器");
    }
    
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) 
    {
        Debug.LogWarning($"FusionNetworkManager: OnDisconnectedFromServer - 原因: {reason}");
        FileLogger.Log($"FusionNetworkManager: OnDisconnectedFromServer - 原因: {reason}");
    }
    
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) 
    {
        Debug.Log($"FusionNetworkManager: OnConnectRequest - 收到连接请求");
        FileLogger.Log($"FusionNetworkManager: OnConnectRequest - 收到连接请求");
    }
    
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) 
    {
        Debug.LogError($"FusionNetworkManager: OnConnectFailed - 连接失败，原因: {reason}, 地址: {remoteAddress}");
        FileLogger.Log($"FusionNetworkManager: OnConnectFailed - 连接失败，原因: {reason}, 地址: {remoteAddress}");
    }
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
    
    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) 
    {
        Debug.LogWarning($"FusionNetworkManager: OnShutdown - 原因: {shutdownReason}");
        FileLogger.Log($"FusionNetworkManager: OnShutdown - 原因: {shutdownReason}");
        
        // 如果 Runner 被关闭，清理引用
        if (runner == Runner)
        {
            // 注意：不要在这里销毁 Runner，因为可能正在重新启动
            Debug.Log("FusionNetworkManager: Runner 已关闭");
            FileLogger.Log("FusionNetworkManager: Runner 已关闭");
        }
    }
    public void OnSessionListUpdated(NetworkRunner runner, System.Collections.Generic.List<SessionInfo> sessionList) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, System.Collections.Generic.Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, System.ArraySegment<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
    public void OnSceneLoadDone(NetworkRunner runner) 
    {
        FileLogger.Log($"FusionNetworkManager: OnSceneLoadDone - 场景: {SceneManager.GetActiveScene().name}");
        
        // 在游戏场景加载完成后，为所有玩家分配 FusionPlayer 对象
        if (SceneManager.GetActiveScene().name == "GameScene")
        {
            StartCoroutine(AssignAllPlayersToSceneObjects(runner));
        }
    }
    
    public void OnSceneLoadStart(NetworkRunner runner) { }
    
    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        FileLogger.Log($"FusionNetworkManager: OnPlayerJoined - Player: {player}, IsLocalPlayer: {player == runner.LocalPlayer}");
        
        // 如果已经在游戏场景中，立即为这个玩家分配
        if (SceneManager.GetActiveScene().name == "GameScene")
        {
            StartCoroutine(AssignPlayerToSceneObject(runner, player));
        }
    }
    
    System.Collections.IEnumerator AssignAllPlayersToSceneObjects(NetworkRunner runner)
    {
        // 等待场景对象完全注册和 PlayerPrefs 保存
        yield return new WaitForSeconds(2f);
        
        // 验证 PlayerPrefs 是否已保存
        int checkAttempts = 0;
        while (checkAttempts < 10)
        {
            string player1Role = PlayerPrefs.GetString("Player1Role", "");
            string player2Role = PlayerPrefs.GetString("Player2Role", "");
            
            if (!string.IsNullOrEmpty(player1Role) || !string.IsNullOrEmpty(player2Role))
            {
                FileLogger.Log($"FusionNetworkManager: PlayerPrefs 已保存 - Player1Role: {player1Role}, Player2Role: {player2Role}");
                break;
            }
            
            checkAttempts++;
            yield return new WaitForSeconds(0.2f);
        }
        
        if (checkAttempts >= 10)
        {
            FileLogger.Log("FusionNetworkManager: 警告 - PlayerPrefs 可能未保存，使用默认角色分配");
            Debug.LogWarning("FusionNetworkManager: 警告 - PlayerPrefs 可能未保存，使用默认角色分配");
        }
        
        // 只有服务器/Host才能分配InputAuthority
        if (!runner.IsServer)
        {
            FileLogger.Log("FusionNetworkManager: 非服务器，跳过角色分配");
            yield break;
        }
        
        FileLogger.Log($"FusionNetworkManager: 开始为所有玩家分配FusionPlayer对象");
        
        // 查找场景中所有 FusionPlayer 对象（包括已分配和未分配的）
        FusionPlayer[] allPlayers = FindObjectsOfType<FusionPlayer>();
        FileLogger.Log($"FusionNetworkManager: 找到 {allPlayers.Length} 个FusionPlayer对象");
        
        // 详细列出所有FusionPlayer对象的状态
        foreach (var fp in allPlayers)
        {
            if (fp != null && fp.Object != null)
            {
                string objName = fp.gameObject.name;
                string inputAuth = fp.Object.InputAuthority == PlayerRef.None ? "未分配" : fp.Object.InputAuthority.ToString();
                FileLogger.Log($"FusionNetworkManager: FusionPlayer对象 - 名称: {objName}, InputAuthority: {inputAuth}, 激活: {fp.gameObject.activeSelf}");
            }
        }
        
        // 明确查找Runner和StudentCouncil专用的FusionPlayer对象
        FusionPlayer runnerPlayerObject = null;
        FusionPlayer studentCouncilPlayerObject = null;
        
        foreach (var fp in allPlayers)
        {
            if (fp == null || fp.Object == null) continue;
            
            string objName = fp.gameObject.name;
            
            // 只考虑未分配InputAuthority的对象
            if (fp.Object.InputAuthority != PlayerRef.None)
            {
                FileLogger.Log($"FusionNetworkManager: 跳过已分配InputAuthority的FusionPlayer对象: {objName}");
                continue;
            }
            
            // 检查是否是学生会对象（名称包含"Student Union"、"StudentUnion"或"StudentCouncil"）
            bool isStudentUnion = objName.Contains("Student Union") || objName.Contains("StudentUnion") || objName.Contains("StudentCouncil");
            bool hasNPCTag = fp.gameObject.CompareTag("NPC");
            
            if (isStudentUnion || hasNPCTag)
            {
                // 学生会对象：名称包含"Student Union"或tag为"NPC"
                if (studentCouncilPlayerObject == null)
                {
                    studentCouncilPlayerObject = fp;
                    FileLogger.Log($"FusionNetworkManager: 找到StudentCouncil专用FusionPlayer对象: {objName} (名称包含Student Union: {isStudentUnion}, NPC标签: {hasNPCTag})");
                }
            }
            else
            {
                // 不是学生会对象，可能是Runner用的
                
                // 检查是否有PlayerController组件或Player标签（真正的玩家对象）
                PlayerController playerController = fp.GetComponent<PlayerController>();
                bool hasPlayerTag = fp.gameObject.CompareTag("Player");
                bool isRunner = objName.Contains("runner") || objName.Contains("Runner");
                
                // 关键：如果对象名称包含"runner"、有PlayerController或Player标签，认为是玩家对象
                if (isRunner || playerController != null || hasPlayerTag)
                {
                    if (runnerPlayerObject == null)
                    {
                        runnerPlayerObject = fp;
                        FileLogger.Log($"FusionNetworkManager: 找到Runner专用FusionPlayer对象: {objName} (名称包含runner: {isRunner}, PlayerController: {playerController != null}, Player标签: {hasPlayerTag})");
                    }
                }
                else
                {
                    // 没有PlayerController且不是Player标签，检查是否是NPC对象
                    if (objName.StartsWith("npc_") || objName.Contains("NPC") || objName.Contains("npc_"))
                    {
                        FileLogger.Log($"FusionNetworkManager: 跳过NPC对象（无PlayerController且无Player标签）: {objName}");
                        continue; // 明确跳过NPC对象
                    }
                    else
                    {
                        FileLogger.Log($"FusionNetworkManager: 跳过无PlayerController且非Player标签的FusionPlayer对象: {objName}");
                    }
                }
            }
        }
        
        // 如果还是没找到Runner对象，尝试查找所有带PlayerController的对象（即使没有FusionPlayer组件）
        if (runnerPlayerObject == null)
        {
            FileLogger.Log("FusionNetworkManager: 未找到Runner FusionPlayer对象，尝试查找所有带PlayerController的对象...");
            PlayerController[] allPlayerControllers = FindObjectsOfType<PlayerController>();
            FileLogger.Log($"FusionNetworkManager: 找到 {allPlayerControllers.Length} 个PlayerController对象");
            
            foreach (var pc in allPlayerControllers)
            {
                if (pc == null || pc.gameObject == null) continue;
                
                string objName = pc.gameObject.name;
                bool hasPlayerTag = pc.gameObject.CompareTag("Player");
                bool hasNPCTag = pc.gameObject.CompareTag("NPC");
                bool isRunner = objName.Contains("runner") || objName.Contains("Runner");
                bool isStudentUnion = objName.Contains("Student Union") || objName.Contains("StudentUnion");
                
                FileLogger.Log($"FusionNetworkManager: 检查PlayerController对象: {objName}, Tag: {pc.gameObject.tag}, Player标签: {hasPlayerTag}, NPC标签: {hasNPCTag}, 名称包含runner: {isRunner}, 名称包含Student Union: {isStudentUnion}");
                
                // 关键：如果对象名称包含"runner"或有Player标签，认为是Runner玩家对象
                // 如果对象名称包含"Student Union"或有NPC标签，认为是学生会对象
                if (isStudentUnion || hasNPCTag)
                {
                    FileLogger.Log($"FusionNetworkManager: 跳过学生会对象（有PlayerController但tag为NPC）: {objName}");
                    continue; // 学生会对象不应该有PlayerController，跳过
                }
                
                if (!isRunner && !hasPlayerTag && (objName.StartsWith("npc_") || objName.Contains("NPC")))
                {
                    FileLogger.Log($"FusionNetworkManager: 跳过NPC对象（无Player标签且名称不包含runner）: {objName}");
                    continue;
                }
                
                // 检查是否有FusionPlayer组件
                FusionPlayer fp = pc.GetComponent<FusionPlayer>();
                if (fp != null && fp.Object != null)
                {
                    if (fp.Object.InputAuthority == PlayerRef.None)
                    {
                        runnerPlayerObject = fp;
                        FileLogger.Log($"FusionNetworkManager: 通过PlayerController找到Runner FusionPlayer对象: {objName}");
                        break;
                    }
                    else
                    {
                        FileLogger.Log($"FusionNetworkManager: PlayerController对象 {objName} 的FusionPlayer已被分配: {fp.Object.InputAuthority}");
                    }
                }
                else if (fp == null)
                {
                    // 找到PlayerController但没有FusionPlayer组件
                    FileLogger.Log($"FusionNetworkManager: 找到PlayerController对象 {objName}，但没有FusionPlayer组件！");
                    
                    // 检查是否有NetworkObject组件
                    NetworkObject netObj = pc.GetComponent<NetworkObject>();
                    if (netObj == null)
                    {
                        FileLogger.Log($"FusionNetworkManager: 对象 {objName} 也没有NetworkObject组件！无法动态添加FusionPlayer。请运行Tools/联机工具/Fusion/设置场景网络对象");
                    }
                    else
                    {
                        FileLogger.Log($"FusionNetworkManager: 对象 {objName} 有NetworkObject组件，但FusionPlayer组件可能尚未被网络系统识别。等待网络系统注册...");
                        // 注意：不能在这里动态添加FusionPlayer，因为NetworkObject已经注册了
                        // 需要确保场景中的对象已经正确设置
                    }
                }
            }
            
            if (runnerPlayerObject == null)
            {
                FileLogger.Log("FusionNetworkManager: 通过PlayerController查找后仍未找到Runner对象");
            }
        }
        
        // 获取FusionLobbyManager来读取角色信息
        FusionLobbyManager lobbyManager = FindObjectOfType<FusionLobbyManager>();
        if (lobbyManager == null)
        {
            FileLogger.Log("FusionNetworkManager: 未找到FusionLobbyManager，使用PlayerPrefs作为后备");
        }
        
        // 先收集所有玩家的角色信息
        System.Collections.Generic.List<System.Tuple<PlayerRef, int, string>> playersWithRoles = new System.Collections.Generic.List<System.Tuple<PlayerRef, int, string>>();
        int playerSlot = 0;
        bool hasRunner = false; // 跟踪是否已有Runner
        bool hasStudentCouncil = false; // 跟踪是否已有StudentCouncil
        
        foreach (var activePlayer in runner.ActivePlayers)
        {
            FusionLobbyManager.PlayerRole playerRole = FusionLobbyManager.PlayerRole.None;
            string roleStr = "";
            
            // 优先从FusionLobbyManager读取（网络同步的角色信息）
            if (lobbyManager != null && lobbyManager.Object != null && lobbyManager.Object.IsValid)
            {
                if (playerSlot == 0)
                {
                    playerRole = lobbyManager.Player1Role;
                }
                else if (playerSlot == 1)
                {
                    playerRole = lobbyManager.Player2Role;
                }
                
                // 确保角色有效且不重复
                if (playerRole == FusionLobbyManager.PlayerRole.None)
                {
                    // 如果角色未设置，根据已有角色分配
                    if (!hasRunner)
                    {
                        playerRole = FusionLobbyManager.PlayerRole.Runner;
                        hasRunner = true;
                    }
                    else if (!hasStudentCouncil)
                    {
                        playerRole = FusionLobbyManager.PlayerRole.StudentCouncil;
                        hasStudentCouncil = true;
                    }
                    else
                    {
                        // 两个角色都已分配，使用默认（不应该发生）
                        playerRole = (playerSlot == 0) ? FusionLobbyManager.PlayerRole.Runner : FusionLobbyManager.PlayerRole.StudentCouncil;
                    }
                }
                else
                {
                    // 检查角色是否重复
                    if (playerRole == FusionLobbyManager.PlayerRole.Runner)
                    {
                        if (hasRunner)
                        {
                            // 已有Runner，强制分配StudentCouncil
                            Debug.LogWarning($"FusionNetworkManager: 玩家 {activePlayer} 的角色重复（Runner），强制分配为 StudentCouncil");
                            FileLogger.Log($"FusionNetworkManager: 玩家 {activePlayer} 的角色重复（Runner），强制分配为 StudentCouncil");
                            playerRole = FusionLobbyManager.PlayerRole.StudentCouncil;
                        }
                        hasRunner = true;
                    }
                    else if (playerRole == FusionLobbyManager.PlayerRole.StudentCouncil)
                    {
                        if (hasStudentCouncil)
                        {
                            // 已有StudentCouncil，强制分配Runner
                            Debug.LogWarning($"FusionNetworkManager: 玩家 {activePlayer} 的角色重复（StudentCouncil），强制分配为 Runner");
                            FileLogger.Log($"FusionNetworkManager: 玩家 {activePlayer} 的角色重复（StudentCouncil），强制分配为 Runner");
                            playerRole = FusionLobbyManager.PlayerRole.Runner;
                        }
                        hasStudentCouncil = true;
                    }
                }
                
                roleStr = playerRole == FusionLobbyManager.PlayerRole.Runner ? "Runner" : "StudentCouncil";
                FileLogger.Log($"FusionNetworkManager: 从FusionLobbyManager读取 - 玩家 {activePlayer} (槽位 {playerSlot}) 的角色: {roleStr}");
            }
            else
            {
                // 如果FusionLobbyManager不可用，从PlayerPrefs读取
                if (playerSlot == 0)
                {
                    roleStr = PlayerPrefs.GetString("Player1Role", "");
                }
                else
                {
                    roleStr = PlayerPrefs.GetString("Player2Role", "");
                }
                
                // 如果PlayerPrefs也没有，使用默认值（但确保两个玩家角色不同）
                if (string.IsNullOrEmpty(roleStr))
                {
                    // 默认：第一个玩家是Runner，第二个是StudentCouncil
                    if (!hasRunner)
                    {
                        roleStr = "Runner";
                        hasRunner = true;
                    }
                    else if (!hasStudentCouncil)
                    {
                        roleStr = "StudentCouncil";
                        hasStudentCouncil = true;
                    }
                    else
                    {
                        // 两个角色都已分配（不应该发生）
                        roleStr = (playerSlot == 0) ? "Runner" : "StudentCouncil";
                    }
                    FileLogger.Log($"FusionNetworkManager: PlayerPrefs为空，使用默认角色 - 玩家 {activePlayer} (槽位 {playerSlot}) 的角色: {roleStr}");
                }
                else
                {
                    // 检查角色是否重复
                    if (roleStr == "Runner")
                    {
                        if (hasRunner)
                        {
                            Debug.LogWarning($"FusionNetworkManager: 玩家 {activePlayer} 的角色重复（Runner），强制分配为 StudentCouncil");
                            FileLogger.Log($"FusionNetworkManager: 玩家 {activePlayer} 的角色重复（Runner），强制分配为 StudentCouncil");
                            roleStr = "StudentCouncil";
                        }
                        hasRunner = true;
                    }
                    else if (roleStr == "StudentCouncil")
                    {
                        if (hasStudentCouncil)
                        {
                            Debug.LogWarning($"FusionNetworkManager: 玩家 {activePlayer} 的角色重复（StudentCouncil），强制分配为 Runner");
                            FileLogger.Log($"FusionNetworkManager: 玩家 {activePlayer} 的角色重复（StudentCouncil），强制分配为 Runner");
                            roleStr = "Runner";
                        }
                        hasStudentCouncil = true;
                    }
                    FileLogger.Log($"FusionNetworkManager: 从PlayerPrefs读取 - 玩家 {activePlayer} (槽位 {playerSlot}) 的角色: {roleStr}");
                }
            }
            
            playersWithRoles.Add(new System.Tuple<PlayerRef, int, string>(activePlayer, playerSlot, roleStr));
            FileLogger.Log($"FusionNetworkManager: 最终分配 - 玩家 {activePlayer} (槽位 {playerSlot}) 的角色: {roleStr}");
            playerSlot++;
        }
        
        // 验证：确保至少有一个Runner和一个StudentCouncil
        int runnerCount = 0;
        int studentCouncilCount = 0;
        foreach (var playerInfo in playersWithRoles)
        {
            if (playerInfo.Item3 == "Runner") runnerCount++;
            else if (playerInfo.Item3 == "StudentCouncil") studentCouncilCount++;
        }
        
        if (runnerCount == 0 || studentCouncilCount == 0)
        {
            Debug.LogError($"FusionNetworkManager: 角色分配错误！Runner数量: {runnerCount}, StudentCouncil数量: {studentCouncilCount}");
            FileLogger.Log($"FusionNetworkManager: 角色分配错误！Runner数量: {runnerCount}, StudentCouncil数量: {studentCouncilCount}");
            
            // 强制修复：确保至少有一个Runner和一个StudentCouncil
            if (playersWithRoles.Count >= 2)
            {
                playersWithRoles[0] = new System.Tuple<PlayerRef, int, string>(playersWithRoles[0].Item1, playersWithRoles[0].Item2, "Runner");
                playersWithRoles[1] = new System.Tuple<PlayerRef, int, string>(playersWithRoles[1].Item1, playersWithRoles[1].Item2, "StudentCouncil");
                FileLogger.Log("FusionNetworkManager: 已强制修复角色分配 - Player0=Runner, Player1=StudentCouncil");
            }
        }
        
        // 为每个玩家分配正确的FusionPlayer对象
        foreach (var playerInfo in playersWithRoles)
        {
            var activePlayer = playerInfo.Item1;
            var slot = playerInfo.Item2;
            var roleStr = playerInfo.Item3;
            
            FusionPlayer targetFusionPlayer = null;
            
            if (roleStr == "Runner")
            {
                // Runner角色：使用非StudentCouncil_Hidden的FusionPlayer对象
                if (runnerPlayerObject != null && runnerPlayerObject.Object != null)
                {
                    // 检查对象是否仍然可用
                    if (runnerPlayerObject.Object.InputAuthority == PlayerRef.None)
                    {
                        targetFusionPlayer = runnerPlayerObject;
                    }
                    else
                    {
                        // 对象已被分配，重新查找
                        FileLogger.Log($"FusionNetworkManager: Runner对象已被分配，重新查找...");
                        foreach (var fp in allPlayers)
                        {
                            if (fp == null || fp.Object == null) continue;
                            if (fp.Object.InputAuthority != PlayerRef.None) continue;
                            
                            string objName = fp.gameObject.name;
                            if (!objName.Contains("StudentCouncil") && 
                                !objName.StartsWith("npc_") && 
                                !objName.Contains("NPC"))
                            {
                                targetFusionPlayer = fp;
                                runnerPlayerObject = fp; // 更新引用
                                FileLogger.Log($"FusionNetworkManager: 重新找到Runner FusionPlayer对象: {objName}");
                                break;
                            }
                        }
                    }
                }
                
                if (targetFusionPlayer == null)
                {
                    FileLogger.Log($"FusionNetworkManager: 严重错误 - 未找到Runner专用的FusionPlayer对象！");
                    FileLogger.Log($"FusionNetworkManager: 已找到的FusionPlayer对象列表（共{allPlayers.Length}个）：");
                    foreach (var fp in allPlayers)
                    {
                        if (fp != null && fp.Object != null)
                        {
                            string objName = fp.gameObject.name;
                            bool hasPlayerController = fp.GetComponent<PlayerController>() != null;
                            bool hasPlayerTag = fp.gameObject.CompareTag("Player");
                            FileLogger.Log($"  - {objName}, InputAuthority: {fp.Object.InputAuthority}, PlayerController: {hasPlayerController}, PlayerTag: {hasPlayerTag}");
                        }
                    }
                    
                    // 再次尝试查找PlayerController对象
                    PlayerController[] pcs = FindObjectsOfType<PlayerController>();
                    FileLogger.Log($"FusionNetworkManager: 场景中PlayerController对象数量: {pcs.Length}");
                    foreach (var pc in pcs)
                    {
                        if (pc != null && pc.gameObject != null)
                        {
                            string objName = pc.gameObject.name;
                            bool hasFusionPlayer = pc.GetComponent<FusionPlayer>() != null;
                            bool hasNetworkObject = pc.GetComponent<NetworkObject>() != null;
                            FileLogger.Log($"  - PlayerController: {objName}, FusionPlayer: {hasFusionPlayer}, NetworkObject: {hasNetworkObject}, Tag: {pc.gameObject.tag}");
                        }
                    }
                    
                    Debug.LogError($"FusionNetworkManager: 严重错误 - 未找到Runner专用的FusionPlayer对象！\n" +
                        $"场景中需要有一个带PlayerController和FusionPlayer组件的对象。\n" +
                        $"请运行: Tools/联机工具/Fusion/设置场景网络对象");
                    continue;
                }
            }
            else if (roleStr == "StudentCouncil")
            {
                // StudentCouncil角色：使用名称包含"Student Union"或tag为"NPC"的FusionPlayer对象
                if (studentCouncilPlayerObject != null && studentCouncilPlayerObject.Object != null)
                {
                    // 检查对象是否仍然可用
                    if (studentCouncilPlayerObject.Object.InputAuthority == PlayerRef.None)
                    {
                        targetFusionPlayer = studentCouncilPlayerObject;
                    }
                    else
                    {
                        // 对象已被分配，重新查找
                        FileLogger.Log($"FusionNetworkManager: StudentCouncil对象已被分配，重新查找...");
                        foreach (var fp in allPlayers)
                        {
                            if (fp == null || fp.Object == null) continue;
                            if (fp.Object.InputAuthority != PlayerRef.None) continue;
                            
                            string objName = fp.gameObject.name;
                            bool isStudentUnion = objName.Contains("Student Union") || objName.Contains("StudentUnion") || objName.Contains("StudentCouncil");
                            bool hasNPCTag = fp.gameObject.CompareTag("NPC");
                            
                            if (isStudentUnion || hasNPCTag)
                            {
                                targetFusionPlayer = fp;
                                studentCouncilPlayerObject = fp; // 更新引用
                                FileLogger.Log($"FusionNetworkManager: 重新找到StudentCouncil FusionPlayer对象: {objName} (名称包含Student Union: {isStudentUnion}, NPC标签: {hasNPCTag})");
                                break;
                            }
                        }
                    }
                }
                
                if (targetFusionPlayer == null)
                {
                    FileLogger.Log($"FusionNetworkManager: 严重错误 - 未找到StudentCouncil专用的FusionPlayer对象！场景中需要名为'FusionPlayer_StudentCouncil_Hidden'的对象！");
                    Debug.LogError($"FusionNetworkManager: 严重错误 - 未找到StudentCouncil专用的FusionPlayer对象！请运行 Tools/联机工具/Fusion/添加第二个FusionPlayer对象（给StudentCouncil）");
                    continue;
                }
            }
            
            // 分配InputAuthority
            if (targetFusionPlayer != null && targetFusionPlayer.Object != null)
            {
                // 再次确认对象仍然可用
                if (targetFusionPlayer.Object.InputAuthority == PlayerRef.None)
                {
                    targetFusionPlayer.Object.AssignInputAuthority(activePlayer);
                    FileLogger.Log($"[关键] FusionNetworkManager: 为{roleStr}玩家 {activePlayer} (槽位 {slot}) 分配 FusionPlayer 对象 {targetFusionPlayer.gameObject.name}");
                    
                    // 等待多帧，确保InputAuthority同步
                    yield return null;
                    yield return null;
                    yield return null;
                    
                    if (targetFusionPlayer != null && targetFusionPlayer.Object != null)
                    {
                        FileLogger.Log($"[关键] FusionNetworkManager: 调用OnInputAuthorityAssigned - 对象: {targetFusionPlayer.gameObject.name}, HasInputAuthority: {targetFusionPlayer.Object.HasInputAuthority}, InputAuthority: {targetFusionPlayer.Object.InputAuthority}");
                        targetFusionPlayer.OnInputAuthorityAssigned();
                    }
                }
                else
                {
                    FileLogger.Log($"FusionNetworkManager: 警告 - FusionPlayer对象 {targetFusionPlayer.gameObject.name} 在分配前已被其他玩家占用");
                }
            }
        }
    }
    
    System.Collections.IEnumerator AssignPlayerToSceneObject(NetworkRunner runner, PlayerRef player)
    {
        // 等待场景完全加载和对象注册
        yield return new WaitForSeconds(1f);
        
        // 只有服务器/Host才能分配InputAuthority
        if (!runner.IsServer) yield break;
        
        // 查找场景中所有未分配 InputAuthority 的 FusionPlayer 对象
        FusionPlayer[] allPlayers = FindObjectsOfType<FusionPlayer>();
        FileLogger.Log($"FusionNetworkManager: 找到 {allPlayers.Length} 个FusionPlayer对象，准备为玩家 {player} 分配");
        
        foreach (var fusionPlayer in allPlayers)
        {
            if (fusionPlayer.Object != null && fusionPlayer.Object.InputAuthority == PlayerRef.None)
            {
                // 为这个玩家分配 InputAuthority（只有服务器可以分配）
                if (runner.IsServer)
                {
                    fusionPlayer.Object.AssignInputAuthority(player);
                    FileLogger.Log($"FusionNetworkManager: 为玩家 {player} 分配 FusionPlayer 对象 {fusionPlayer.gameObject.name}");
                    Debug.Log($"FusionNetworkManager: 为玩家 {player} 分配 FusionPlayer 对象 {fusionPlayer.gameObject.name}");
                }
                break;
            }
        }
    }
    
    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) { }
    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
        // 收集输入数据
        var inputData = new NetworkInputData();
        
        // 收集移动输入
        inputData.moveDirection = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
        
        // 收集按钮输入
        inputData.buttons.Set(NetworkInputData.JUMP, Input.GetButtonDown("Jump"));
        inputData.buttons.Set(NetworkInputData.RUN, Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
        inputData.buttons.Set(NetworkInputData.SWITCH_NPC, Input.GetKeyDown(KeyCode.C));
        
        // 核心修复：同时设置IsCSwitched（用于FusionPlayer的C键检测）
        inputData.IsCSwitched = Input.GetKeyDown(KeyCode.C);
        
        input.Set(inputData);
    }
    
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }

    #endregion
}
}

