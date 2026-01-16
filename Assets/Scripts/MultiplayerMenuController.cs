using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;
using FusionGame;

/// <summary>
/// 联机选择菜单控制器（创建房间/加入房间）
/// </summary>
public class MultiplayerMenuController : MonoBehaviour
{
    [Header("UI引用")]
    public InputField roomCodeInput; // 房间号输入框
    public Button createRoomButton; // 创建房间按钮
    public Button joinRoomButton; // 加入房间按钮
    public Button returnButton; // 返回按钮
    public Text messageText; // 消息文本
    
    [Header("等待界面")]
    public GameObject waitingPanel; // 等待面板（可选，如果存在则显示）
    public Text waitingStatusText; // 等待状态文本（可选）
    
    [Header("场景设置")]
    public string menuSceneName = "start"; // 主菜单场景名称
    public string lobbySceneName = "online"; // 联机大厅场景名称（已废弃，现在直接进入游戏场景）
    public string gameSceneName = "GameScene"; // 游戏场景名称（多人游戏直接进入）
    
    [Header("音效设置")]
    public AudioClip buttonClickSound;
    public AudioClip pageSwitchSound;
    
    private AudioSource audioSource;
    private bool isWaitingForPlayers = false; // 是否正在等待玩家
    private Coroutine waitForPlayersCoroutine = null; // 等待玩家的协程
    
    [Header("自动连接设置")]
    [SerializeField] private bool autoConnect = false; // 是否自动连接（默认关闭，避免自动连接导致问题）
    [SerializeField] private string defaultRoomCode = ""; // 默认房间号（留空，由用户输入）
    
    void Start()
    {
        // 确保有AudioSource组件
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }
        
        // 加载音效资源
        LoadAudioClips();
        
        // 播放背景音乐
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.ResumeMusic();
            if (!MusicManager.Instance.IsPlaying())
            {
                MusicManager.Instance.PlayMenuBGM();
            }
        }
        
        // 初始化UI（先清空输入框，防止有默认值）
        InitializeUI();
        
        // 初始化等待面板（默认隐藏）
        ShowWaitingPanel(false);
        
        // 设置按钮事件
        SetupButtonListeners();
        
        // 强制检查：确保autoConnect为false且输入框为空（防止Inspector中被修改）
        // 如果Inspector中autoConnect被设置为true，这里会强制关闭
        bool shouldAutoConnect = autoConnect && !string.IsNullOrEmpty(defaultRoomCode);
        
        // 再次确保输入框为空（防止Inspector中有默认值）
        if (roomCodeInput != null)
        {
            // 如果输入框有值但不是我们想要的，清空它
            string currentText = roomCodeInput.text.Trim();
            if (!string.IsNullOrEmpty(currentText) && !shouldAutoConnect)
            {
                roomCodeInput.text = "";
                FileLogger.Log($"[关键] 检测到输入框有值 '{currentText}'，已清空（autoConnect={autoConnect}）");
                Debug.Log($"[关键] 检测到输入框有值 '{currentText}'，已清空（autoConnect={autoConnect}）");
            }
        }
        
        // 自动连接逻辑：编辑器=Host，打包exe=Client（默认关闭）
        // 注意：如果需要在Inspector中启用，请手动设置autoConnect为true和defaultRoomCode
        if (shouldAutoConnect)
        {
            FileLogger.Log($"[关键] 自动连接已启用: RoomCode={defaultRoomCode}, IsEditor={Application.isEditor}");
            Debug.Log($"[关键] 自动连接已启用: RoomCode={defaultRoomCode}, IsEditor={Application.isEditor}");
            StartCoroutine(AutoConnectWithDelay());
        }
        else
        {
            FileLogger.Log($"[关键] 自动连接已禁用: autoConnect={autoConnect}, defaultRoomCode='{defaultRoomCode}'");
            Debug.Log($"[关键] 自动连接已禁用: autoConnect={autoConnect}, defaultRoomCode='{defaultRoomCode}'");
        }
    }
    
    /// <summary>
    /// 自动连接（延迟执行，确保UI已初始化）
    /// </summary>
    System.Collections.IEnumerator AutoConnectWithDelay()
    {
        // 等待一帧，确保所有组件都已初始化
        yield return null;
        
        // 核心修复：再次强制清空输入框（防止Inspector中有默认值）
        if (roomCodeInput != null)
        {
            string currentText = roomCodeInput.text.Trim();
            if (!string.IsNullOrEmpty(currentText))
            {
                roomCodeInput.text = "";
                FileLogger.Log($"[关键] AutoConnectWithDelay: 强制清空输入框 '{currentText}'");
                Debug.Log($"[关键] AutoConnectWithDelay: 强制清空输入框 '{currentText}'");
            }
        }
        
        // 再次检查autoConnect（防止在等待期间被修改）
        if (!autoConnect || string.IsNullOrEmpty(defaultRoomCode))
        {
            FileLogger.Log("[关键] 自动连接已取消: autoConnect=false 或 defaultRoomCode为空");
            yield break;
        }
        
        // 判断运行环境
        bool isEditor = Application.isEditor;
        string roomCode = defaultRoomCode;
        
        // 如果输入框有值，使用输入框的值（但优先使用defaultRoomCode）
        if (roomCodeInput != null && !string.IsNullOrEmpty(roomCodeInput.text.Trim()) && string.IsNullOrEmpty(roomCode))
        {
            roomCode = roomCodeInput.text.Trim();
        }
        
        // 如果roomCode仍然为空，取消自动连接
        if (string.IsNullOrEmpty(roomCode))
        {
            FileLogger.Log("[关键] 自动连接已取消: 房间号为空");
            yield break;
        }
        
        if (isEditor)
        {
            // Unity编辑器：自动创建房间（Host）
            Debug.Log("MultiplayerMenuController: 检测到Unity编辑器环境，自动创建房间（Host）");
            FileLogger.Log("MultiplayerMenuController: 检测到Unity编辑器环境，自动创建房间（Host）");
            
            if (roomCodeInput != null)
            {
                roomCodeInput.text = roomCode;
            }
            
            // 显示消息
            ShowMessage("Unity编辑器：自动创建房间（Host）...", Color.green);
            
            // 自动创建房间
            CreateRoom(roomCode);
        }
        else
        {
            // 打包的exe：自动加入房间（Client）
            Debug.Log("MultiplayerMenuController: 检测到打包exe环境，自动加入房间（Client）");
            FileLogger.Log("MultiplayerMenuController: 检测到打包exe环境，自动加入房间（Client）");
            
            if (roomCodeInput != null)
            {
                roomCodeInput.text = roomCode;
            }
            
            // 显示消息
            ShowMessage("打包exe：自动加入房间（Client）...", Color.green);
            
            // 自动加入房间
            JoinRoom(roomCode);
        }
    }
    
    /// <summary>
    /// 初始化UI
    /// </summary>
    void InitializeUI()
    {
        // 清空消息文本
        if (messageText != null)
        {
            messageText.text = "";
        }
        
        // 清空输入框
        if (roomCodeInput != null)
        {
            roomCodeInput.text = "";
        }
    }
    
    /// <summary>
    /// 设置按钮事件监听
    /// </summary>
    void SetupButtonListeners()
    {
        if (createRoomButton != null)
        {
            createRoomButton.onClick.AddListener(OnCreateRoomButtonClicked);
        }
        
        if (joinRoomButton != null)
        {
            joinRoomButton.onClick.AddListener(OnJoinRoomButtonClicked);
        }
        
        if (returnButton != null)
        {
            returnButton.onClick.AddListener(OnReturnButtonClicked);
        }
    }
    
    /// <summary>
    /// 创建房间按钮点击事件
    /// </summary>
    public void OnCreateRoomButtonClicked()
    {
        PlayButtonClickSound();
        
        if (roomCodeInput == null)
        {
            ShowMessage("错误：房间号输入框未设置！", Color.red);
            return;
        }
        
        string roomCode = roomCodeInput.text.Trim();
        
        // 验证房间号
        if (string.IsNullOrEmpty(roomCode))
        {
            ShowMessage("请输入房间号！", Color.red);
            return;
        }
        
        if (roomCode.Length != 6)
        {
            ShowMessage("房间号必须是6位数字！", Color.red);
            return;
        }
        
        // 检查是否为纯数字
        if (!System.Text.RegularExpressions.Regex.IsMatch(roomCode, @"^\d+$"))
        {
            ShowMessage("房间号只能包含数字！", Color.red);
            return;
        }
        
        // 创建房间
        CreateRoom(roomCode);
    }
    
    /// <summary>
    /// 加入房间按钮点击事件
    /// </summary>
    public void OnJoinRoomButtonClicked()
    {
        PlayButtonClickSound();
        
        if (roomCodeInput == null)
        {
            ShowMessage("错误：房间号输入框未设置！", Color.red);
            return;
        }
        
        string roomCode = roomCodeInput.text.Trim();
        
        // 验证房间号
        if (string.IsNullOrEmpty(roomCode))
        {
            ShowMessage("请输入房间号！", Color.red);
            return;
        }
        
        if (roomCode.Length != 6)
        {
            ShowMessage("房间号必须是6位数字！", Color.red);
            return;
        }
        
        // 检查是否为纯数字
        if (!System.Text.RegularExpressions.Regex.IsMatch(roomCode, @"^\d+$"))
        {
            ShowMessage("房间号只能包含数字！", Color.red);
            return;
        }
        
        // 加入房间
        JoinRoom(roomCode);
    }
    
    /// <summary>
    /// 返回按钮点击事件
    /// </summary>
    public void OnReturnButtonClicked()
    {
        PlayButtonClickSound();
        
        // 如果正在等待玩家，停止等待
        if (isWaitingForPlayers)
        {
            isWaitingForPlayers = false;
            if (waitForPlayersCoroutine != null)
            {
                StopCoroutine(waitForPlayersCoroutine);
                waitForPlayersCoroutine = null;
            }
            ShowWaitingPanel(false);
            ShowMessage("已取消等待", Color.yellow);
            
            // 断开网络连接
            var manager = FusionNetworkManager.Instance;
            if (manager != null && manager.Runner != null && manager.Runner.IsRunning)
            {
                manager.Runner.Shutdown();
            }
        }
        
        // 播放页面切换音效
        if (audioSource != null && pageSwitchSound != null)
        {
            audioSource.PlayOneShot(pageSwitchSound);
        }
        
        // 暂停背景音乐
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.PauseMusic();
        }
        
        // 延迟加载主菜单场景
        StartCoroutine(LoadSceneDelayed(menuSceneName));
    }
    
    /// <summary>
    /// 检查房间是否存在（Fusion 下通过 Session 列表查询，这里先简单返回 true，交给 Fusion 判断）
    /// </summary>
    bool IsRoomExists(string roomCode)
    {
        // 真实情况应查询 Fusion 的 SessionList，这里先交给 Join 流程自己去失败处理
        return true;
    }
    
    /// <summary>
    /// 创建房间（使用 Photon Fusion）
    /// </summary>
    async void CreateRoom(string roomCode)
    {
        Debug.Log($"MultiplayerMenuController: 创建房间 - 房间号: {roomCode}");
        
        ShowMessage("正在创建房间...", Color.green);
        
        // 保存房间信息（供后续场景使用）
        PlayerPrefs.SetString("RoomCode", roomCode);
        PlayerPrefs.SetInt("IsHost", 1); // 1 表示主机，0 表示客户端
        PlayerPrefs.Save();
        
        var manager = FusionNetworkManager.EnsureInstance();
        
        // 如果 Runner 已经在运行，先断开连接
        if (manager.Runner != null && manager.Runner.IsRunning)
        {
            Debug.Log("MultiplayerMenuController: 检测到已有连接，先断开");
            try
            {
                var shutdownTask = manager.Runner.Shutdown();
                // 等待 Shutdown 完成，确保旧连接完全关闭
                await shutdownTask;
                await System.Threading.Tasks.Task.Delay(200); // 额外等待确保完全清理
                Debug.Log("MultiplayerMenuController: 旧连接已完全断开");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"MultiplayerMenuController: 断开旧连接时出错: {e.Message}");
            }
        }
        
        try
        {
            Debug.Log($"MultiplayerMenuController: 开始创建 Fusion 房间 - 房间号: {roomCode}");
            await manager.StartGameAsync(roomCode, true);
            Debug.Log($"MultiplayerMenuController: Fusion 房间创建成功，Runner.IsRunning: {manager.Runner?.IsRunning}");
            
            // 等待一小段时间确保房间在服务器上完全创建并可见（给客户端时间找到房间）
            await System.Threading.Tasks.Task.Delay(1000); // 增加到1秒，确保房间完全创建
            
            // 检查对象是否还存在（避免场景切换后访问已销毁对象）
            if (this == null || gameObject == null)
            {
                Debug.LogWarning("MultiplayerMenuController: 对象已被销毁，无法继续");
                return;
            }
            
            // 显示等待界面
            ShowWaitingPanel(true);
            ShowMessage("等待另一个玩家加入...", Color.yellow);
            
            // 开始等待两个玩家都连接
            isWaitingForPlayers = true;
            if (waitForPlayersCoroutine != null)
            {
                StopCoroutine(waitForPlayersCoroutine);
            }
            waitForPlayersCoroutine = StartCoroutine(WaitForBothPlayersAndLoadScene(manager));
        }
        catch (System.Exception e)
        {
            Debug.LogError($"MultiplayerMenuController: 创建 Fusion 房间失败: {e.Message}\n{e.StackTrace}");
            
            // 停止等待
            isWaitingForPlayers = false;
            if (waitForPlayersCoroutine != null)
            {
                StopCoroutine(waitForPlayersCoroutine);
                waitForPlayersCoroutine = null;
            }
            ShowWaitingPanel(false);
            
            // 检查是否是房间已存在的错误
            string errorMsg = e.Message;
            if (errorMsg.Contains("房间已存在") || errorMsg.Contains("Room") || errorMsg.Contains("Session"))
            {
                ShowMessage("房间已存在，请使用其他房间号", Color.red);
            }
            else if (errorMsg.Contains("Object reference not set"))
            {
                ShowMessage("网络初始化失败，请重试", Color.red);
            }
            else
            {
                ShowMessage("创建房间失败，请稍后重试", Color.red);
            }
            return;
        }
    }
    
    /// <summary>
    /// 加入房间（使用 Photon Fusion）
    /// </summary>
    async void JoinRoom(string roomCode)
    {
        Debug.Log($"MultiplayerMenuController: 加入房间 - 房间号: {roomCode}");
        
        ShowMessage("正在连接房间...", Color.green);
        
        // 保存房间信息（供后续场景使用）
        PlayerPrefs.SetString("RoomCode", roomCode);
        PlayerPrefs.SetInt("IsHost", 0); // 0 表示客户端
        PlayerPrefs.Save();
        
        var manager = FusionNetworkManager.EnsureInstance();
        
        // 如果 Runner 已经在运行，先断开连接
        if (manager.Runner != null && manager.Runner.IsRunning)
        {
            Debug.Log("MultiplayerMenuController: 检测到已有连接，先断开");
            try
            {
                var shutdownTask = manager.Runner.Shutdown();
                // 等待 Shutdown 完成，确保旧连接完全关闭
                await shutdownTask;
                await System.Threading.Tasks.Task.Delay(200); // 额外等待确保完全清理
                Debug.Log("MultiplayerMenuController: 旧连接已完全断开");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"MultiplayerMenuController: 断开旧连接时出错: {e.Message}");
            }
        }
        
        // 添加重试逻辑（最多重试3次）
        int maxRetries = 3;
        int retryCount = 0;
        bool success = false;
        
        while (retryCount < maxRetries && !success)
        {
            try
            {
                if (retryCount > 0)
                {
                    Debug.Log($"MultiplayerMenuController: 重试加入房间 ({retryCount}/{maxRetries})...");
                    ShowMessage($"正在重试连接... ({retryCount}/{maxRetries})", Color.yellow);
                    // 等待一小段时间再重试
                    await System.Threading.Tasks.Task.Delay(1000 * retryCount); // 递增延迟：1秒、2秒、3秒
                }
                
                Debug.Log($"MultiplayerMenuController: 开始加入 Fusion 房间 - 房间号: {roomCode}");
                await manager.StartGameAsync(roomCode, false);
                Debug.Log($"MultiplayerMenuController: Fusion 房间加入成功，Runner.IsRunning: {manager.Runner?.IsRunning}");
                
                success = true;
                
                // 等待一小段时间确保 Runner 完全启动
                await System.Threading.Tasks.Task.Delay(500);
                
                // 检查对象是否还存在（避免场景切换后访问已销毁对象）
                if (this == null || gameObject == null)
                {
                    Debug.LogWarning("MultiplayerMenuController: 对象已被销毁，无法继续");
                    return;
                }
                
                // 显示等待界面
                ShowWaitingPanel(true);
                ShowMessage("等待另一个玩家加入...", Color.yellow);
                
                // 开始等待两个玩家都连接
                isWaitingForPlayers = true;
                if (waitForPlayersCoroutine != null)
                {
                    StopCoroutine(waitForPlayersCoroutine);
                }
                waitForPlayersCoroutine = StartCoroutine(WaitForBothPlayersAndLoadScene(manager));
            }
            catch (System.Exception e)
            {
                retryCount++;
                Debug.LogWarning($"MultiplayerMenuController: 加入房间失败 (尝试 {retryCount}/{maxRetries}): {e.Message}");
                
                // 检查是否是房间不存在的错误
                string errorMsg = e.Message;
                bool isRoomNotFound = errorMsg.Contains("房间不存在") || 
                                     errorMsg.Contains("RoomNotFound") || 
                                     errorMsg.Contains("SessionNotFound") ||
                                     errorMsg.Contains("GameNotFound");
                
                // 如果是房间不存在且还有重试次数，继续重试
                if (isRoomNotFound && retryCount < maxRetries)
                {
                    Debug.Log($"MultiplayerMenuController: 房间可能还未创建，等待后重试...");
                    continue;
                }
                
                // 如果重试次数用完或不是房间不存在错误，显示错误
                if (retryCount >= maxRetries || !isRoomNotFound)
                {
                    Debug.LogError($"MultiplayerMenuController: 加入 Fusion 房间失败: {e.Message}\n{e.StackTrace}");
                    
                    // 停止等待
                    isWaitingForPlayers = false;
                    if (waitForPlayersCoroutine != null)
                    {
                        StopCoroutine(waitForPlayersCoroutine);
                        waitForPlayersCoroutine = null;
                    }
                    ShowWaitingPanel(false);
                    
                    if (isRoomNotFound)
                    {
                        ShowMessage("房间不存在，请确保房间已创建", Color.red);
                    }
                    else if (errorMsg.Contains("超时") || errorMsg.Contains("Timeout"))
                    {
                        ShowMessage("连接超时，请检查网络或重试", Color.red);
                    }
                    else if (errorMsg.Contains("Object reference not set"))
                    {
                        ShowMessage("网络初始化失败，请重试", Color.red);
                    }
                    else if (errorMsg.Contains("连接失败") || errorMsg.Contains("ConnectFailed"))
                    {
                        ShowMessage("连接失败，请检查网络", Color.red);
                    }
                    else
                    {
                        ShowMessage($"加入房间失败: {errorMsg}", Color.red);
                    }
                    return;
                }
            }
        }
    }
    
    /// <summary>
    /// 延迟进入联机大厅
    /// </summary>
    IEnumerator EnterLobbyDelayed(string roomCode, bool isHost)
    {
        yield return new WaitForSeconds(0.5f);
        
        // 检查对象是否已被销毁
        if (this == null || gameObject == null)
        {
            yield break;
        }
        
        // 暂停背景音乐
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.PauseMusic();
        }
        
        // TODO: 保存房间信息到某个管理器，供联机大厅使用
        // 例如：MultiplayerManager.Instance.SetRoomCode(roomCode);
        //       MultiplayerManager.Instance.SetIsHost(isHost);
        
        // 加载联机大厅场景（直接加载，不使用协程避免对象销毁问题）
        if (this != null && gameObject != null)
        {
            SceneManager.LoadScene(lobbySceneName);
        }
    }
    
    /// <summary>
    /// 延迟加载场景
    /// </summary>
    IEnumerator LoadSceneDelayed(string sceneName)
    {
        yield return new WaitForSeconds(0.2f);
        
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("MultiplayerMenuController: 场景名称为空！");
            yield break;
        }
        
        try
        {
            SceneManager.LoadScene(sceneName);
            Debug.Log($"MultiplayerMenuController: 加载场景: {sceneName}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"MultiplayerMenuController: 场景加载失败: {sceneName}, 错误: {e.Message}");
        }
    }
    
    /// <summary>
    /// 显示消息
    /// </summary>
    void ShowMessage(string message, Color color)
    {
        if (messageText != null)
        {
            messageText.text = message;
            messageText.color = color;
        }
    }
    
    /// <summary>
    /// 播放按钮点击音效
    /// </summary>
    void PlayButtonClickSound()
    {
        if (audioSource != null && buttonClickSound != null)
        {
            audioSource.PlayOneShot(buttonClickSound);
        }
    }
    
    /// <summary>
    /// 等待两个玩家都连接后加载游戏场景
    /// </summary>
    IEnumerator WaitForBothPlayersAndLoadScene(FusionNetworkManager manager)
    {
        Debug.Log("MultiplayerMenuController: 开始等待两个玩家都连接...");
        
        float waitTime = 0f;
        float maxWaitTime = 300f; // 最多等待5分钟
        
        while (isWaitingForPlayers && waitTime < maxWaitTime)
        {
            yield return new WaitForSeconds(0.2f); // 每0.2秒检查一次，加快响应速度
            waitTime += 0.2f;
            
            // 检查对象是否还存在
            if (this == null || gameObject == null || manager == null)
            {
                Debug.LogWarning("MultiplayerMenuController: 对象已被销毁，停止等待");
                yield break;
            }
            
            var runner = manager.Runner;
            if (runner == null || !runner.IsRunning)
            {
                Debug.LogWarning("MultiplayerMenuController: Runner 未运行，继续等待...");
                continue;
            }
            
            // 统计当前连接的玩家数量
            int playerCount = 0;
            foreach (var player in runner.ActivePlayers)
            {
                playerCount++;
            }
            
            // 更新等待状态显示
            if (waitingStatusText != null)
            {
                waitingStatusText.text = $"等待玩家加入... ({playerCount}/2)";
            }
            else if (messageText != null)
            {
                messageText.text = $"等待玩家加入... ({playerCount}/2)";
            }
            
            Debug.Log($"MultiplayerMenuController: 当前玩家数量: {playerCount}/2");
            
            // 如果两个玩家都连接了，加载游戏场景
            if (playerCount >= 2)
            {
                Debug.Log("MultiplayerMenuController: 两个玩家都已连接，开始加载游戏场景");
                isWaitingForPlayers = false;
                
                // 更新状态
                ShowMessage("两个玩家已连接，正在进入游戏...", Color.green);
                if (waitingStatusText != null)
                {
                    waitingStatusText.text = "两个玩家已连接，正在进入游戏...";
                }
                
                // 等待一小段时间让玩家看到消息
                yield return new WaitForSeconds(1f);
                
                // 检查对象是否还存在
                if (this == null || gameObject == null || manager == null)
                {
                    Debug.LogWarning("MultiplayerMenuController: 对象已被销毁，无法加载场景");
                    yield break;
                }
                
                // 加载游戏场景
                runner = manager.Runner;
                if (runner != null && runner.IsRunning)
                {
                    try
                    {
                        Debug.Log($"MultiplayerMenuController: 使用 Fusion NetworkRunner 加载游戏场景: {gameSceneName}");
                        var loadOp = runner.LoadScene(gameSceneName, UnityEngine.SceneManagement.LoadSceneMode.Single);
                        Debug.Log($"MultiplayerMenuController: 场景加载操作已启动: {gameSceneName}");
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning($"MultiplayerMenuController: Fusion 场景加载失败，使用 Unity SceneManager: {e.Message}");
                        UnityEngine.SceneManagement.SceneManager.LoadScene(gameSceneName);
                    }
                }
                else
                {
                    Debug.LogWarning("MultiplayerMenuController: Runner 未运行，使用 Unity SceneManager");
                    UnityEngine.SceneManagement.SceneManager.LoadScene(gameSceneName);
                }
                
                yield break;
            }
        }
        
        // 超时处理
        if (waitTime >= maxWaitTime)
        {
            Debug.LogWarning("MultiplayerMenuController: 等待超时，停止等待");
            isWaitingForPlayers = false;
            ShowMessage("等待超时，请重试", Color.red);
            ShowWaitingPanel(false);
        }
    }
    
    /// <summary>
    /// 显示/隐藏等待面板
    /// </summary>
    void ShowWaitingPanel(bool show)
    {
        if (waitingPanel != null)
        {
            waitingPanel.SetActive(show);
        }
        
        // 如果显示等待面板，禁用创建/加入按钮
        if (createRoomButton != null)
        {
            createRoomButton.interactable = !show;
        }
        if (joinRoomButton != null)
        {
            joinRoomButton.interactable = !show;
        }
        if (returnButton != null)
        {
            returnButton.interactable = !show;
        }
        if (roomCodeInput != null)
        {
            roomCodeInput.interactable = !show;
        }
    }
    
    /// <summary>
    /// 检查音频资源是否已设置
    /// </summary>
    void LoadAudioClips()
    {
        if (buttonClickSound == null)
        {
            Debug.LogWarning("MultiplayerMenuController: buttonClickSound 未设置！请在Inspector中分配音频文件。");
        }
        if (pageSwitchSound == null)
        {
            Debug.LogWarning("MultiplayerMenuController: pageSwitchSound 未设置！请在Inspector中分配音频文件。");
        }
    }
}
