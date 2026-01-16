using UnityEngine;
using UnityEngine.SceneManagement;
using Fusion;
using System.Collections;
using System.Collections.Generic;

namespace FusionGame
{
/// <summary>
/// Fusion 联机大厅管理器 - 同步角色选择和准备状态
/// </summary>
public class FusionLobbyManager : NetworkBehaviour
{
    public enum PlayerRole
    {
        None = 0,
        Runner = 1,
        StudentCouncil = 2
    }

    [Networked] public PlayerRole Player1Role { get; set; } = PlayerRole.None;
    [Networked] public PlayerRole Player2Role { get; set; } = PlayerRole.None;
    [Networked] public bool Player1Ready { get; set; } = false;
    [Networked] public bool Player2Ready { get; set; } = false;
    [Networked] public string Player1Username { get; set; } = "";
    [Networked] public string Player2Username { get; set; } = "";

    [Header("场景设置")]
    public string gameSceneName = "GameScene";

    private MultiplayerLobbyController lobbyController;
    private Dictionary<PlayerRef, int> playerSlotMap = new Dictionary<PlayerRef, int>();
    private bool isLoadingScene = false; // 防止重复加载场景
    private Coroutine loadSceneCoroutine = null; // 保存协程引用，防止重复启动

    public static FusionLobbyManager Instance { get; private set; }

    public override void Spawned()
    {
        if (Object.HasStateAuthority)
        {
            Instance = this;
            int hostPlayerCount = 0;
            if (Object.Runner != null)
            {
                foreach (var p in Object.Runner.ActivePlayers) hostPlayerCount++;
            }
            Debug.Log($"FusionLobbyManager: Host Spawned, Runner: {Object.Runner != null}, ActivePlayers: {hostPlayerCount}");
        }
        else
        {
            int clientPlayerCount = 0;
            if (Object.Runner != null)
            {
                foreach (var p in Object.Runner.ActivePlayers) clientPlayerCount++;
            }
            Debug.Log($"FusionLobbyManager: Client Spawned, Runner: {Object.Runner != null}, ActivePlayers: {clientPlayerCount}");
        }

        // 查找大厅控制器
        lobbyController = FindObjectOfType<MultiplayerLobbyController>();
        if (lobbyController == null)
        {
            Debug.LogWarning("FusionLobbyManager: 未找到 MultiplayerLobbyController");
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority) return;

        // 更新玩家槽位映射
        UpdatePlayerSlots();

        // 检查是否可以开始游戏
        CheckGameStart();
    }

    void UpdatePlayerSlots()
    {
        if (Object.Runner == null) return;
        
        playerSlotMap.Clear();
        int slotIndex = 0;
        foreach (var player in Object.Runner.ActivePlayers)
        {
            playerSlotMap[player] = slotIndex;
            slotIndex++;
        }
    }

    /// <summary>
    /// 选择角色（客户端调用，转发到服务器）
    /// </summary>
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_SelectRole(PlayerRef player, PlayerRole role, string username)
    {
        int slot = GetPlayerSlot(player);
        if (slot == 0)
        {
            Player1Role = role;
            Player1Username = username;
            Player1Ready = (role != PlayerRole.None);
        }
        else if (slot == 1)
        {
            Player2Role = role;
            Player2Username = username;
            Player2Ready = (role != PlayerRole.None);
        }

        Debug.Log($"FusionLobbyManager: 玩家 {slot} 选择角色 {role}, 用户名: {username}");
    }

    /// <summary>
    /// 取消选择角色
    /// </summary>
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_DeselectRole(PlayerRef player)
    {
        int slot = GetPlayerSlot(player);
        if (slot == 0)
        {
            Player1Role = PlayerRole.None;
            Player1Ready = false;
        }
        else if (slot == 1)
        {
            Player2Role = PlayerRole.None;
            Player2Ready = false;
        }
    }

    /// <summary>
    /// 获取玩家槽位（0=第一个玩家，1=第二个玩家）
    /// </summary>
    int GetPlayerSlot(PlayerRef player)
    {
        if (Object.Runner == null) return 0;
        
        if (playerSlotMap.ContainsKey(player))
        {
            return playerSlotMap[player];
        }

        // 如果没有映射，按连接顺序分配
        int index = 0;
        foreach (var p in Object.Runner.ActivePlayers)
        {
            if (p == player)
            {
                return index;
            }
            index++;
        }
        return 0;
    }

    /// <summary>
    /// 获取本地玩家的槽位
    /// </summary>
    int GetLocalPlayerSlot()
    {
        if (Object.Runner == null || Object.Runner.LocalPlayer == null) return 0;
        return GetPlayerSlot(Object.Runner.LocalPlayer);
    }

    /// <summary>
    /// 检查是否可以开始游戏
    /// </summary>
    void CheckGameStart()
    {
        // 需要两个玩家都选择了不同的角色
        bool canStart = (Player1Role != PlayerRole.None && Player2Role != PlayerRole.None) &&
                        (Player1Role != Player2Role) &&
                        (Player1Ready && Player2Ready);

        if (canStart)
        {
            // 通知所有客户端可以开始游戏
            RPC_OnBothPlayersReady();
        }
    }

    /// <summary>
    /// 当两个玩家都准备好时（客户端RPC）
    /// </summary>
    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    void RPC_OnBothPlayersReady()
    {
        if (lobbyController != null)
        {
            lobbyController.OnBothPlayersReady();
        }
    }

    /// <summary>
    /// 开始游戏（由任何玩家调用，但只有 Host 会处理）
    /// </summary>
    [Rpc(RpcSources.All, RpcTargets.StateAuthority, InvokeLocal = false)]
    public void RPC_StartGame()
    {
        if (!Object.HasStateAuthority)
        {
            Debug.LogWarning("FusionLobbyManager: RPC_StartGame 被非 Host 调用，忽略");
            return;
        }

        Debug.Log($"FusionLobbyManager: Host 收到 RPC_StartGame，Player1Role: {Player1Role}, Player2Role: {Player2Role}");

        // 注意：角色信息会在RPC_LoadGameScene中根据每个客户端的本地槽位正确保存
        // 这里不需要提前保存，因为RPC_LoadGameScene会在所有客户端上执行，每个客户端会根据自己的槽位保存正确的角色

        // 通知所有客户端开始加载游戏场景（包括 Host 自己）
        Debug.Log($"FusionLobbyManager: Host 准备发送 RPC_LoadGameScene 到所有客户端，Runner: {Object.Runner != null}, IsRunning: {Object.Runner?.IsRunning}, ActivePlayers: {GetPlayerCount()}");
        
        // 确保 RPC 正确发送到所有客户端
        if (Object.Runner != null && Object.Runner.IsRunning)
        {
            RPC_LoadGameScene();
            Debug.Log("FusionLobbyManager: RPC_LoadGameScene 已发送");
        }
        else
        {
            Debug.LogError("FusionLobbyManager: Runner 未运行，无法发送 RPC_LoadGameScene");
        }
    }

    /// <summary>
    /// 加载游戏场景（通知所有客户端，包括 Host）
    /// </summary>
    [Rpc(RpcSources.StateAuthority, RpcTargets.All, InvokeLocal = true, Channel = RpcChannel.Reliable)]
    void RPC_LoadGameScene(RpcInfo info = default)
    {
        FileLogger.Log($"FusionLobbyManager: RPC_LoadGameScene 被调用 - 来源: {info.Source}");
        
        // 防止重复加载 - 使用更严格的检查
        if (isLoadingScene)
        {
            FileLogger.Log("FusionLobbyManager: 场景正在加载中，忽略重复调用");
            return; // 静默返回，不打印日志（避免日志过多）
        }

        // 检查当前场景是否已经是目标场景（在设置标志之前检查）
        string currentScene = SceneManager.GetActiveScene().name;
        if (currentScene == gameSceneName)
        {
            FileLogger.Log($"FusionLobbyManager: 当前场景已经是 {gameSceneName}，无需重复加载");
            return; // 静默返回
        }

        // 如果协程正在运行，停止它
        if (loadSceneCoroutine != null)
        {
            FileLogger.Log("FusionLobbyManager: 停止旧的场景加载协程");
            StopCoroutine(loadSceneCoroutine);
            loadSceneCoroutine = null;
        }

        // 设置标志，防止重复调用
        isLoadingScene = true;
        FileLogger.Log($"FusionLobbyManager: 开始加载场景 - 当前: {currentScene}, 目标: {gameSceneName}");
        
        // 启动协程来保存角色信息和加载场景
        loadSceneCoroutine = StartCoroutine(SaveRolesAndLoadScene());
    }
    
    /// <summary>
    /// 保存角色信息并加载场景（协程）
    /// </summary>
    System.Collections.IEnumerator SaveRolesAndLoadScene()
    {
        // 所有客户端都保存角色信息（根据本地玩家的槽位）
        // 重要：在场景加载前保存，确保后续脚本能读取到
        if (Object.Runner != null && Object.Runner.LocalPlayer != null)
        {
            int localSlot = GetLocalPlayerSlot(Object.Runner.LocalPlayer);
            string myRole;
            string otherRole;
            
            // 根据本地玩家的槽位，获取该玩家选择的角色
            if (localSlot == 0)
            {
                // 本地玩家是Player1
                myRole = Player1Role == PlayerRole.Runner ? "Runner" : "StudentCouncil";
                otherRole = Player2Role == PlayerRole.Runner ? "Runner" : "StudentCouncil";
                PlayerPrefs.SetString("Player1Role", myRole);
                PlayerPrefs.SetString("Player2Role", otherRole);
            }
            else if (localSlot == 1)
            {
                // 本地玩家是Player2
                myRole = Player2Role == PlayerRole.Runner ? "Runner" : "StudentCouncil";
                otherRole = Player1Role == PlayerRole.Runner ? "Runner" : "StudentCouncil";
                PlayerPrefs.SetString("Player1Role", otherRole);
                PlayerPrefs.SetString("Player2Role", myRole);
            }
            else
            {
                // 槽位错误，使用默认值（但确保两个玩家角色不同）
                Debug.LogError($"FusionLobbyManager: 本地玩家槽位错误: {localSlot}，使用默认角色");
                myRole = (localSlot == 0) ? "Runner" : "StudentCouncil";
                otherRole = (localSlot == 0) ? "StudentCouncil" : "Runner";
                PlayerPrefs.SetString("Player1Role", (localSlot == 0) ? "Runner" : "StudentCouncil");
                PlayerPrefs.SetString("Player2Role", (localSlot == 0) ? "StudentCouncil" : "Runner");
            }
            
            // 也保存一个通用的 PlayerRole（用于兼容）
            PlayerPrefs.SetString("PlayerRole", myRole);
            
            // 立即保存，确保数据持久化
            PlayerPrefs.Save();
            
            // 验证保存是否成功
            string savedPlayer1Role = PlayerPrefs.GetString("Player1Role", "");
            string savedPlayer2Role = PlayerPrefs.GetString("Player2Role", "");
            string savedPlayerRole = PlayerPrefs.GetString("PlayerRole", "");
            
            FileLogger.Log($"FusionLobbyManager: 已保存角色信息 - PlayerRole: {myRole}, Player1Role: {savedPlayer1Role}, Player2Role: {savedPlayer2Role}, 验证: PlayerRole={savedPlayerRole}");
            Debug.Log($"FusionLobbyManager: 已保存角色信息 - PlayerRole: {myRole}, Player1Role: {savedPlayer1Role}, Player2Role: {savedPlayer2Role}");
            
            // 验证两个角色不同
            if (savedPlayer1Role == savedPlayer2Role && !string.IsNullOrEmpty(savedPlayer1Role))
            {
                Debug.LogError($"FusionLobbyManager: 警告！两个玩家角色相同: {savedPlayer1Role}，强制修复");
                FileLogger.Log($"FusionLobbyManager: 警告！两个玩家角色相同: {savedPlayer1Role}，强制修复");
                // 强制修复
                PlayerPrefs.SetString("Player1Role", "Runner");
                PlayerPrefs.SetString("Player2Role", "StudentCouncil");
                PlayerPrefs.Save();
            }
        }
        else
        {
            FileLogger.Log("FusionLobbyManager: 无法获取本地玩家信息，使用默认角色");
            Debug.LogWarning("FusionLobbyManager: 无法获取本地玩家信息，使用默认角色");
            // 即使没有本地玩家信息，也尝试保存默认值（确保两个玩家角色不同）
            PlayerPrefs.SetString("Player1Role", "Runner");
            PlayerPrefs.SetString("Player2Role", "StudentCouncil");
            PlayerPrefs.SetString("PlayerRole", "Runner");
            PlayerPrefs.Save();
        }
        
        // 验证保存是否成功（立即验证）
        string finalPlayer1Role = PlayerPrefs.GetString("Player1Role", "");
        string finalPlayer2Role = PlayerPrefs.GetString("Player2Role", "");
        FileLogger.Log($"FusionLobbyManager: 最终验证 - Player1Role: {finalPlayer1Role}, Player2Role: {finalPlayer2Role}");
        
        // 如果验证失败，再次尝试保存
        if (string.IsNullOrEmpty(finalPlayer1Role) && string.IsNullOrEmpty(finalPlayer2Role))
        {
            Debug.LogWarning("FusionLobbyManager: PlayerPrefs 验证失败，再次保存默认值");
            PlayerPrefs.SetString("Player1Role", "Runner");
            PlayerPrefs.SetString("Player2Role", "StudentCouncil");
            PlayerPrefs.SetString("PlayerRole", "Runner");
            PlayerPrefs.Save();
        }
        
        // 等待一小段时间，确保 PlayerPrefs 完全写入
        yield return new WaitForSeconds(0.2f);
        
        // 再次验证
        finalPlayer1Role = PlayerPrefs.GetString("Player1Role", "");
        finalPlayer2Role = PlayerPrefs.GetString("Player2Role", "");
        FileLogger.Log($"FusionLobbyManager: 延迟验证 - Player1Role: {finalPlayer1Role}, Player2Role: {finalPlayer2Role}");

        // 所有客户端都加载场景
        // 注意：不能在 try-catch 中使用 yield return，所以将逻辑移到单独的方法
        if (Object.Runner != null && Object.Runner.IsRunning)
        {
            // 使用 Fusion 的 NetworkRunner.LoadScene 确保网络同步
            loadSceneCoroutine = StartCoroutine(LoadSceneDelayedWithErrorHandling());
        }
        else
        {
            // 如果 Runner 未运行，直接使用 Unity SceneManager
            loadSceneCoroutine = StartCoroutine(LoadSceneDelayedFallback());
        }
        
        // 等待协程完成（通过检查 loadSceneCoroutine 是否为 null）
        while (loadSceneCoroutine != null)
        {
            yield return null;
        }
    }

    System.Collections.IEnumerator LoadSceneDelayedWithErrorHandling()
    {
        FileLogger.Log("FusionLobbyManager: LoadSceneDelayedWithErrorHandling 协程开始");
        yield return null; // 等待一帧，确保 RPC 完全处理
        
        FileLogger.Log("FusionLobbyManager: LoadSceneDelayedWithErrorHandling 协程继续执行");
        
        // 再次检查是否已经在目标场景
        string currentScene = SceneManager.GetActiveScene().name;
        if (currentScene == gameSceneName)
        {
            FileLogger.Log($"FusionLobbyManager: 场景已经是 {gameSceneName}，取消加载");
            isLoadingScene = false;
            loadSceneCoroutine = null;
            yield break;
        }
        
        // 检查对象是否还存在（场景切换时可能被销毁）
        if (this == null || gameObject == null)
        {
            FileLogger.Log("FusionLobbyManager: 对象已被销毁，取消场景加载");
            isLoadingScene = false;
            loadSceneCoroutine = null;
            yield break;
        }
        
        // 只有 Host 可以调用 NetworkRunner.LoadScene，Client 使用 SceneManager.LoadScene
        bool isServer = Object != null && Object.IsValid && Object.Runner != null && Object.Runner.IsRunning && Object.Runner.IsServer;
        FileLogger.Log($"FusionLobbyManager: 准备加载场景 - IsServer: {isServer}, Runner.IsRunning: {Object?.Runner?.IsRunning}");
        
        bool loadSuccess = false;
        if (isServer)
        {
            try
            {
                FileLogger.Log("FusionLobbyManager: Host 使用 NetworkRunner.LoadScene 加载场景");
                // 使用 Fusion 的 NetworkRunner.LoadScene，确保网络对象正确同步
                var loadOp = Object.Runner.LoadScene(gameSceneName, UnityEngine.SceneManagement.LoadSceneMode.Single);
                FileLogger.Log("FusionLobbyManager: NetworkRunner.LoadScene 已调用");
                loadSuccess = true;
            }
            catch (System.Exception e)
            {
                FileLogger.Log($"FusionLobbyManager: Fusion 场景加载失败: {e.Message}\n{e.StackTrace}");
                Debug.LogError($"FusionLobbyManager: Fusion 场景加载失败: {e.Message}");
                loadSuccess = false;
            }
        }
        else
        {
            // Client 端使用 Unity SceneManager 加载场景
            FileLogger.Log("FusionLobbyManager: Client 使用 SceneManager.LoadScene 加载场景");
            try
            {
                SceneManager.LoadScene(gameSceneName);
                loadSuccess = true;
            }
            catch (System.Exception e)
            {
                FileLogger.Log($"FusionLobbyManager: SceneManager 场景加载失败: {e.Message}");
                Debug.LogError($"FusionLobbyManager: SceneManager 场景加载失败: {e.Message}");
                loadSuccess = false;
            }
        }
        
        // 如果加载失败，尝试回退方案
        if (!loadSuccess)
        {
            FileLogger.Log("FusionLobbyManager: 场景加载失败，尝试回退方案");
            yield return StartCoroutine(LoadSceneDelayedFallback());
        }
        else
        {
            FileLogger.Log("FusionLobbyManager: 场景加载命令已发送");
            // 清理标志
            loadSceneCoroutine = null;
        }
    }
    
    System.Collections.IEnumerator LoadSceneDelayed()
    {
        FileLogger.Log("FusionLobbyManager: LoadSceneDelayed 协程开始");
        yield return null; // 等待一帧，确保 RPC 完全处理
        
        FileLogger.Log("FusionLobbyManager: LoadSceneDelayed 协程继续执行");
        
        // 再次检查是否已经在目标场景
        string currentScene = SceneManager.GetActiveScene().name;
        if (currentScene == gameSceneName)
        {
            FileLogger.Log($"FusionLobbyManager: 场景已经是 {gameSceneName}，取消加载");
            isLoadingScene = false;
            loadSceneCoroutine = null;
            yield break;
        }
        
        // 检查对象是否还存在（场景切换时可能被销毁）
        if (this == null || gameObject == null)
        {
            FileLogger.Log("FusionLobbyManager: 对象已被销毁，取消场景加载");
            isLoadingScene = false;
            loadSceneCoroutine = null;
            yield break;
        }
        
        // 只有 Host 可以调用 NetworkRunner.LoadScene，Client 使用 SceneManager.LoadScene
        bool isServer = Object != null && Object.IsValid && Object.Runner != null && Object.Runner.IsRunning && Object.Runner.IsServer;
        FileLogger.Log($"FusionLobbyManager: 准备加载场景 - IsServer: {isServer}, Runner.IsRunning: {Object?.Runner?.IsRunning}");
        
        if (isServer)
        {
            FileLogger.Log("FusionLobbyManager: Host 使用 NetworkRunner.LoadScene 加载场景");
            // 使用 Fusion 的 NetworkRunner.LoadScene，确保网络对象正确同步
            var loadOp = Object.Runner.LoadScene(gameSceneName, UnityEngine.SceneManagement.LoadSceneMode.Single);
            FileLogger.Log("FusionLobbyManager: NetworkRunner.LoadScene 已调用");
        }
        else
        {
            // Client 端使用 Unity SceneManager 加载场景
            FileLogger.Log("FusionLobbyManager: Client 使用 SceneManager.LoadScene 加载场景");
            SceneManager.LoadScene(gameSceneName);
        }
        
        FileLogger.Log("FusionLobbyManager: 场景加载命令已发送");
        
        // 清理标志
        loadSceneCoroutine = null;
    }

    System.Collections.IEnumerator LoadSceneDelayedFallback()
    {
        yield return null; // 等待一帧
        
        // 检查对象是否还存在
        if (this == null || gameObject == null)
        {
            isLoadingScene = false;
            loadSceneCoroutine = null;
            yield break;
        }
        
        SceneManager.LoadScene(gameSceneName);
        
        // 清理标志
        loadSceneCoroutine = null;
    }

    int GetPlayerCount()
    {
        if (Object.Runner == null) return 0;
        int count = 0;
        foreach (var p in Object.Runner.ActivePlayers) count++;
        return count;
    }

    /// <summary>
    /// 获取玩家槽位
    /// </summary>
    int GetLocalPlayerSlot(PlayerRef player)
    {
        if (Object.Runner == null) return 0;
        
        int index = 0;
        foreach (var p in Object.Runner.ActivePlayers)
        {
            if (p == player)
            {
                return index;
            }
            index++;
        }
        return 0;
    }

    /// <summary>
    /// 获取当前玩家的角色
    /// </summary>
    public PlayerRole GetLocalPlayerRole()
    {
        if (Object == null || !Object.IsValid || Object.Runner == null || Object.Runner.LocalPlayer == null) 
        {
            return PlayerRole.None;
        }

        int slot = GetLocalPlayerSlot();
        if (slot == 0)
        {
            return Player1Role;
        }
        else if (slot == 1)
        {
            return Player2Role;
        }
        return PlayerRole.None;
    }

    /// <summary>
    /// 获取另一个玩家的角色
    /// </summary>
    public PlayerRole GetOtherPlayerRole()
    {
        if (Object == null || !Object.IsValid || Object.Runner == null || Object.Runner.LocalPlayer == null) 
        {
            return PlayerRole.None;
        }

        int slot = GetLocalPlayerSlot();
        if (slot == 0)
        {
            return Player2Role;
        }
        else if (slot == 1)
        {
            return Player1Role;
        }
        return PlayerRole.None;
    }

    /// <summary>
    /// 获取当前玩家的用户名
    /// </summary>
    public string GetLocalPlayerUsername()
    {
        if (Object == null || !Object.IsValid || Object.Runner == null || Object.Runner.LocalPlayer == null) 
        {
            return "";
        }

        int slot = GetLocalPlayerSlot();
        if (slot == 0)
        {
            return Player1Username;
        }
        else if (slot == 1)
        {
            return Player2Username;
        }
        return "";
    }

    /// <summary>
    /// 获取另一个玩家的用户名
    /// </summary>
    public string GetOtherPlayerUsername()
    {
        if (Object == null || !Object.IsValid || Object.Runner == null || Object.Runner.LocalPlayer == null) 
        {
            return "";
        }

        int slot = GetLocalPlayerSlot();
        if (slot == 0)
        {
            return Player2Username;
        }
        else if (slot == 1)
        {
            return Player1Username;
        }
        return "";
    }
}
}