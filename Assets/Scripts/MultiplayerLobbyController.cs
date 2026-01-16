using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using Fusion;
using FusionGame;

/// <summary>
/// 联机菜单控制器 - 使用 Fusion 同步角色选择
/// </summary>
public class MultiplayerLobbyController : MonoBehaviour
{
    [Header("UI引用")]
    public Text statusText; // 状态文字（连接中/准备开始）
    public Button runnerButton; // 代跑者按钮
    public Button studentCouncilButton; // 学生会按钮
    public Text runnerUsernameText; // 代跑者用户名
    public Text studentCouncilUsernameText; // 学生会用户名
    public Image runnerImagePlaceholder; // 代跑者图片占位符
    public Image studentCouncilImagePlaceholder; // 学生会图片占位符
    public Button startGameButton; // 开始游戏按钮
    public Button returnButton; // 返回按钮
    
    [Header("场景设置")]
    public string menuSceneName = "start"; // 主菜单场景名称（返回时使用）
    public string gameSceneName = "GameScene"; // 游戏场景名称
    
    [Header("音效设置")]
    public AudioClip buttonClickSound;
    public AudioClip pageSwitchSound;
    
    private AudioSource audioSource;
    private FusionLobbyManager lobbyManager;
    private NetworkRunner runner;
    private float lastUIUpdateTime = 0f; // UI更新节流
    
    // 阵容选择状态
    public enum TeamRole
    {
        None = 0,           // 未选择
        Runner = 1,         // 代跑者
        StudentCouncil = 2  // 学生会
    }
    
    private TeamRole currentPlayerRole = TeamRole.None;
    private bool isBothPlayersReady = false; // 是否两个玩家都准备好了
    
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
        
        // 获取 Fusion 网络管理器
        runner = FusionNetworkManager.Instance?.Runner;
        if (runner == null)
        {
            Debug.LogWarning("MultiplayerLobbyController: 未找到 NetworkRunner，将在 Update 中重试");
        }
        
        // 检查 EventSystem，如果没有则自动创建
        if (UnityEngine.EventSystems.EventSystem.current == null)
        {
            Debug.LogWarning("MultiplayerLobbyController: 场景中没有 EventSystem，正在自动创建...");
            var eventSystemGo = new GameObject("EventSystem");
            var eventSystem = eventSystemGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystemGo.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            Debug.Log("MultiplayerLobbyController: 已自动创建 EventSystem");
        }
        else
        {
            Debug.Log($"MultiplayerLobbyController: EventSystem 已找到: {UnityEngine.EventSystems.EventSystem.current.name}, enabled = {UnityEngine.EventSystems.EventSystem.current.enabled}");
        }
        
        // 初始化UI
        InitializeUI();
        
        // 初始化按钮事件
        SetupButtonListeners();
        
        // 初始状态：连接中
        UpdateStatusText("连接中");
    }

    void Update()
    {
        // 定期查找 FusionLobbyManager
        if (lobbyManager == null)
        {
            lobbyManager = FindObjectOfType<FusionLobbyManager>();
            if (lobbyManager != null)
            {
                Debug.Log($"MultiplayerLobbyController: 找到 FusionLobbyManager, Object.IsValid: {lobbyManager.Object?.IsValid ?? false}");
            }
        }

        if (runner == null)
        {
            runner = FusionNetworkManager.Instance?.Runner;
            if (runner != null)
            {
                int playerCount = 0;
                foreach (var p in runner.ActivePlayers) playerCount++;
                Debug.Log($"MultiplayerLobbyController: 找到 NetworkRunner, IsRunning: {runner.IsRunning}, ActivePlayers: {playerCount}");
            }
        }

        // 更新 UI（同步网络状态）- 限制更新频率，避免每帧都调用
        if (lobbyManager != null && runner != null && runner.IsRunning)
        {
            // 检查玩家连接状态
            int playerCount = 0;
            foreach (var p in runner.ActivePlayers) playerCount++;
            
            // 限制更新频率：每0.5秒更新一次，而不是每帧（减少到0.5秒，避免频繁调用）
            float currentTime = Time.time;
            if (lastUIUpdateTime == 0f || (currentTime - lastUIUpdateTime) >= 0.5f)
            {
                lastUIUpdateTime = currentTime;
                
                if (playerCount >= 2)
                {
                    UpdateUIFromNetwork();
                }
                else if (playerCount == 1)
                {
                    UpdateStatusText("等待其他玩家加入...");
                }
                else
                {
                    UpdateStatusText("连接中");
                }
            }
        }
        else
        {
            // 只在第一次或状态改变时输出警告（避免刷屏）
            if (Time.frameCount % 60 == 0) // 每60帧输出一次
            {
                if (lobbyManager == null)
                {
                    Debug.LogWarning("MultiplayerLobbyController: 未找到 FusionLobbyManager");
                }
                else if (lobbyManager.Object == null || !lobbyManager.Object.IsValid)
                {
                    Debug.LogWarning("MultiplayerLobbyController: FusionLobbyManager 尚未被 Spawn");
                }
                if (runner == null)
                {
                    Debug.LogWarning("MultiplayerLobbyController: 未找到 NetworkRunner");
                }
                else if (!runner.IsRunning)
                {
                    Debug.LogWarning("MultiplayerLobbyController: NetworkRunner 未运行");
                }
            }
        }
    }
    
    /// <summary>
    /// 初始化UI
    /// </summary>
    void InitializeUI()
    {
        // 初始状态：隐藏用户名
        if (runnerUsernameText != null)
        {
            runnerUsernameText.gameObject.SetActive(false);
        }
        if (studentCouncilUsernameText != null)
        {
            studentCouncilUsernameText.gameObject.SetActive(false);
        }
        
        // 初始状态：显示占位符
        if (runnerImagePlaceholder != null)
        {
            runnerImagePlaceholder.gameObject.SetActive(true);
        }
        if (studentCouncilImagePlaceholder != null)
        {
            studentCouncilImagePlaceholder.gameObject.SetActive(true);
        }
        
        // 初始状态：开始游戏按钮不可用
        if (startGameButton != null)
        {
            startGameButton.interactable = false;
        }
    }
    
    /// <summary>
    /// 设置按钮事件监听
    /// </summary>
    void SetupButtonListeners()
    {
        Debug.Log("MultiplayerLobbyController: 开始设置按钮事件监听");
        
        if (runnerButton != null)
        {
            runnerButton.onClick.AddListener(OnRunnerButtonClicked);
            Debug.Log("MultiplayerLobbyController: 代跑者按钮事件已绑定");
        }
        else
        {
            Debug.LogError("MultiplayerLobbyController: runnerButton 未设置！请在 Inspector 中分配。");
        }
        
        if (studentCouncilButton != null)
        {
            studentCouncilButton.onClick.AddListener(OnStudentCouncilButtonClicked);
            Debug.Log("MultiplayerLobbyController: 学生会按钮事件已绑定");
        }
        else
        {
            Debug.LogError("MultiplayerLobbyController: studentCouncilButton 未设置！请在 Inspector 中分配。");
        }
        
        if (startGameButton != null)
        {
            startGameButton.onClick.AddListener(OnStartGameButtonClicked);
            Debug.Log("MultiplayerLobbyController: 开始游戏按钮事件已绑定");
        }
        else
        {
            Debug.LogError("MultiplayerLobbyController: startGameButton 未设置！请在 Inspector 中分配。");
        }
        
        if (returnButton != null)
        {
            returnButton.onClick.AddListener(OnReturnButtonClicked);
            Debug.Log("MultiplayerLobbyController: 返回按钮事件已绑定");
        }
        else
        {
            Debug.LogError("MultiplayerLobbyController: returnButton 未设置！请在 Inspector 中分配。");
        }
    }
    
    /// <summary>
    /// 代跑者按钮点击事件
    /// </summary>
    public void OnRunnerButtonClicked()
    {
        Debug.Log("MultiplayerLobbyController: 代跑者按钮被点击");
        
        // 检查 EventSystem
        if (UnityEngine.EventSystems.EventSystem.current == null)
        {
            Debug.LogError("MultiplayerLobbyController: EventSystem.current 为 null！");
        }
        else
        {
            Debug.Log($"MultiplayerLobbyController: EventSystem.current = {UnityEngine.EventSystems.EventSystem.current.name}, enabled = {UnityEngine.EventSystems.EventSystem.current.enabled}");
        }
        
        // 检查按钮状态
        if (runnerButton != null)
        {
            Debug.Log($"MultiplayerLobbyController: runnerButton.interactable = {runnerButton.interactable}, enabled = {runnerButton.enabled}, gameObject.activeSelf = {runnerButton.gameObject.activeSelf}");
        }
        
        PlayButtonClickSound();
        
        // 如果已经选择了，则取消选择
        if (currentPlayerRole == TeamRole.Runner)
        {
            DeselectRole();
        }
        else
        {
            SelectRole(TeamRole.Runner);
        }
        
        UpdateUI();
    }
    
    /// <summary>
    /// 学生会按钮点击事件
    /// </summary>
    public void OnStudentCouncilButtonClicked()
    {
        Debug.Log("MultiplayerLobbyController: 学生会按钮被点击");
        PlayButtonClickSound();
        
        // 如果已经选择了，则取消选择
        if (currentPlayerRole == TeamRole.StudentCouncil)
        {
            DeselectRole();
        }
        else
        {
            SelectRole(TeamRole.StudentCouncil);
        }
        
        UpdateUI();
    }
    
    /// <summary>
    /// 选择阵容
    /// </summary>
    void SelectRole(TeamRole role)
    {
        Debug.Log($"MultiplayerLobbyController: SelectRole 被调用 - 角色: {role}");
        
        // 先清除之前选择的阵营显示（如果切换阵营）
        if (currentPlayerRole != TeamRole.None && currentPlayerRole != role)
        {
            if (currentPlayerRole == TeamRole.Runner && runnerUsernameText != null)
            {
                runnerUsernameText.gameObject.SetActive(false);
            }
            else if (currentPlayerRole == TeamRole.StudentCouncil && studentCouncilUsernameText != null)
            {
                studentCouncilUsernameText.gameObject.SetActive(false);
            }
        }
        
        currentPlayerRole = role;
        
        // 先显示本地效果（即使网络没准备好也要显示）
        string currentUsername = GetCurrentUsername();
        if (role == TeamRole.Runner && runnerUsernameText != null)
        {
            runnerUsernameText.text = $"用户: {currentUsername}";
            runnerUsernameText.gameObject.SetActive(true);
            Debug.Log($"MultiplayerLobbyController: 显示代跑者用户名: {currentUsername}");
        }
        else if (role == TeamRole.StudentCouncil && studentCouncilUsernameText != null)
        {
            studentCouncilUsernameText.text = $"用户: {currentUsername}";
            studentCouncilUsernameText.gameObject.SetActive(true);
            Debug.Log($"MultiplayerLobbyController: 显示学生会用户名: {currentUsername}");
        }
        
        // 通过网络同步角色选择（如果网络准备好了）
        if (lobbyManager != null && runner != null && runner.IsRunning && runner.LocalPlayer != null)
        {
            // 确保 FusionLobbyManager 已经被 Spawn
            if (lobbyManager.Object != null && lobbyManager.Object.IsValid)
            {
                FusionLobbyManager.PlayerRole fusionRole = (role == TeamRole.Runner) 
                    ? FusionLobbyManager.PlayerRole.Runner 
                    : FusionLobbyManager.PlayerRole.StudentCouncil;
                
                string username = GetCurrentUsername();
                lobbyManager.RPC_SelectRole(runner.LocalPlayer, fusionRole, username);
                Debug.Log($"MultiplayerLobbyController: 发送角色选择 RPC - 角色: {fusionRole}, 用户名: {username}, PlayerRef: {runner.LocalPlayer}");
            }
            else
            {
                Debug.LogWarning("MultiplayerLobbyController: FusionLobbyManager 尚未被 Spawn，无法发送 RPC（但本地UI已更新）");
            }
        }
        else
        {
            Debug.LogWarning($"MultiplayerLobbyController: 网络未准备好，无法发送 RPC - lobbyManager: {lobbyManager != null}, runner: {runner != null}, IsRunning: {runner?.IsRunning}, LocalPlayer: {runner?.LocalPlayer != null}（但本地UI已更新）");
        }
        
        CheckIfBothPlayersReady();
    }
    
    /// <summary>
    /// 取消选择阵容
    /// </summary>
    void DeselectRole()
    {
        // 通过网络同步取消选择
        if (lobbyManager != null && runner != null && runner.LocalPlayer != null)
        {
            lobbyManager.RPC_DeselectRole(runner.LocalPlayer);
        }
        
        // 隐藏当前玩家的用户名
        if (currentPlayerRole == TeamRole.Runner && runnerUsernameText != null)
        {
            runnerUsernameText.gameObject.SetActive(false);
        }
        else if (currentPlayerRole == TeamRole.StudentCouncil && studentCouncilUsernameText != null)
        {
            studentCouncilUsernameText.gameObject.SetActive(false);
        }
        
        currentPlayerRole = TeamRole.None;
        
        CheckIfBothPlayersReady();
    }
    
    /// <summary>
    /// 检查是否两个玩家都准备好了
    /// </summary>
    void CheckIfBothPlayersReady()
    {
        // 从网络同步状态检查
        if (lobbyManager != null && lobbyManager.Object != null && lobbyManager.Object.IsValid)
        {
            try
            {
                FusionLobbyManager.PlayerRole localRole = lobbyManager.GetLocalPlayerRole();
                FusionLobbyManager.PlayerRole otherRole = lobbyManager.GetOtherPlayerRole();
                
                isBothPlayersReady = (localRole != FusionLobbyManager.PlayerRole.None && 
                                      otherRole != FusionLobbyManager.PlayerRole.None &&
                                      localRole != otherRole);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"MultiplayerLobbyController: 检查准备状态时出错: {e.Message}");
                // 临时逻辑：如果当前玩家选择了阵容，就认为准备好了
                isBothPlayersReady = (currentPlayerRole != TeamRole.None);
            }
        }
        else
        {
            // 临时逻辑：如果当前玩家选择了阵容，就认为准备好了
            isBothPlayersReady = (currentPlayerRole != TeamRole.None);
        }
        
        if (isBothPlayersReady)
        {
            UpdateStatusText("准备开始");
            if (startGameButton != null)
            {
                startGameButton.interactable = true;
            }
        }
        else
        {
            UpdateStatusText("连接中");
            if (startGameButton != null)
            {
                startGameButton.interactable = false;
            }
        }
    }

    /// <summary>
    /// 从网络状态更新 UI
    /// </summary>
    void UpdateUIFromNetwork()
    {
        if (lobbyManager == null || runner == null) return;

        // 检查 FusionLobbyManager 是否已经被 Spawn（Client 端可能还没有）
        // 但我们可以先尝试读取数据，即使 Object 还没 Valid
        bool isManagerValid = (lobbyManager.Object != null && lobbyManager.Object.IsValid);
        
        if (!isManagerValid)
        {
            // 如果是 Host，应该已经被 Spawn；如果是 Client，可能还在等待同步
            if (runner.IsServer)
            {
                Debug.LogWarning("MultiplayerLobbyController: Host 端的 FusionLobbyManager 尚未被 Spawn");
            }
            else
            {
                // Client 端等待 Host Spawn
                UpdateStatusText("等待房间同步...");
            }
            return;
        }

        FusionLobbyManager.PlayerRole localRole = lobbyManager.GetLocalPlayerRole();
        FusionLobbyManager.PlayerRole otherRole = lobbyManager.GetOtherPlayerRole();
        string localUsername = lobbyManager.GetLocalPlayerUsername();
        string otherUsername = lobbyManager.GetOtherPlayerUsername();
        
        // 移除日志，避免刷屏（只在角色改变时记录）
        // Debug.Log($"MultiplayerLobbyController: UpdateUIFromNetwork - LocalRole: {localRole}, OtherRole: {otherRole}, LocalUser: {localUsername}, OtherUser: {otherUsername}");

        // 更新当前玩家显示
        if (localRole == FusionLobbyManager.PlayerRole.Runner)
        {
            if (runnerUsernameText != null)
            {
                runnerUsernameText.text = $"用户: {localUsername}";
                runnerUsernameText.gameObject.SetActive(true);
            }
            currentPlayerRole = TeamRole.Runner;
        }
        else if (localRole == FusionLobbyManager.PlayerRole.StudentCouncil)
        {
            if (studentCouncilUsernameText != null)
            {
                studentCouncilUsernameText.text = $"用户: {localUsername}";
                studentCouncilUsernameText.gameObject.SetActive(true);
            }
            currentPlayerRole = TeamRole.StudentCouncil;
        }

        // 更新另一个玩家显示
        if (otherRole == FusionLobbyManager.PlayerRole.Runner)
        {
            if (runnerUsernameText != null && localRole != FusionLobbyManager.PlayerRole.Runner)
            {
                runnerUsernameText.text = $"用户: {otherUsername}";
                runnerUsernameText.gameObject.SetActive(true);
            }
        }
        else if (otherRole == FusionLobbyManager.PlayerRole.StudentCouncil)
        {
            if (studentCouncilUsernameText != null && localRole != FusionLobbyManager.PlayerRole.StudentCouncil)
            {
                studentCouncilUsernameText.text = $"用户: {otherUsername}";
                studentCouncilUsernameText.gameObject.SetActive(true);
            }
        }
        else
        {
        }

        CheckIfBothPlayersReady();
    }

    /// <summary>
    /// 当两个玩家都准备好时调用（由 FusionLobbyManager 调用）
    /// </summary>
    public void OnBothPlayersReady()
    {
        isBothPlayersReady = true;
        UpdateStatusText("准备开始");
        if (startGameButton != null)
        {
            startGameButton.interactable = true;
        }
    }
    
    /// <summary>
    /// 更新状态文字
    /// </summary>
    void UpdateStatusText(string text)
    {
        if (statusText != null)
        {
            statusText.text = text;
        }
    }
    
    /// <summary>
    /// 更新UI
    /// </summary>
    void UpdateUI()
    {
        // 更新按钮状态（如果已选择，按钮保持原色，未选择时恢复默认）
        // 注意：按钮颜色应该在Inspector中设置，这里只处理选中状态的视觉反馈
        if (runnerButton != null)
        {
            var colors = runnerButton.colors;
            if (currentPlayerRole == TeamRole.Runner)
            {
                // 已选择：保持绿色（或使用highlighted颜色）
                colors.normalColor = new Color(0.2f, 0.8f, 0.2f);
            }
            else
            {
                // 未选择：恢复默认绿色（代跑者按钮本身就是绿色）
                colors.normalColor = new Color(0.2f, 0.8f, 0.2f);
            }
            runnerButton.colors = colors;
        }
        
        if (studentCouncilButton != null)
        {
            var colors = studentCouncilButton.colors;
            if (currentPlayerRole == TeamRole.StudentCouncil)
            {
                // 已选择：保持蓝色（或使用highlighted颜色）
                colors.normalColor = new Color(0.2f, 0.6f, 0.9f);
            }
            else
            {
                // 未选择：恢复默认蓝色（学生会按钮本身就是蓝色）
                colors.normalColor = new Color(0.2f, 0.6f, 0.9f);
            }
            studentCouncilButton.colors = colors;
        }
    }
    
    /// <summary>
    /// 获取当前用户名
    /// </summary>
    string GetCurrentUsername()
    {
        if (UserDataManager.Instance != null && UserDataManager.Instance.IsLoggedIn())
        {
            return UserDataManager.Instance.GetCurrentUsername();
        }
        return "未登录";
    }
    
    /// <summary>
    /// 开始游戏按钮点击事件
    /// </summary>
    public void OnStartGameButtonClicked()
    {
        PlayButtonClickSound();
        
        if (!isBothPlayersReady)
        {
            Debug.LogWarning("MultiplayerLobbyController: 两个玩家都还没准备好！");
            return;
        }
        
        // 保存选择的角色（供游戏场景使用）
        if (lobbyManager != null)
        {
            FusionLobbyManager.PlayerRole localRole = lobbyManager.GetLocalPlayerRole();
            if (localRole == FusionLobbyManager.PlayerRole.Runner)
            {
                PlayerPrefs.SetString("PlayerRole", "Runner");
            }
            else if (localRole == FusionLobbyManager.PlayerRole.StudentCouncil)
            {
                PlayerPrefs.SetString("PlayerRole", "StudentCouncil");
            }
        }
        else
        {
            if (currentPlayerRole == TeamRole.Runner)
            {
                PlayerPrefs.SetString("PlayerRole", "Runner");
            }
            else if (currentPlayerRole == TeamRole.StudentCouncil)
            {
                PlayerPrefs.SetString("PlayerRole", "StudentCouncil");
            }
        }
        PlayerPrefs.Save();
        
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
        
        // 通过 Fusion 开始游戏（任何玩家都可以调用，但只有 Host 会处理）
        if (lobbyManager != null && runner != null && runner.IsRunning)
        {
            // 检查 FusionLobbyManager 是否有效
            if (lobbyManager.Object != null && lobbyManager.Object.IsValid)
            {
                Debug.Log($"MultiplayerLobbyController: 调用 RPC_StartGame，IsServer: {runner.IsServer}, IsClient: {!runner.IsServer}");
                lobbyManager.RPC_StartGame();
            }
            else
            {
                Debug.LogError("MultiplayerLobbyController: FusionLobbyManager 无效，无法发送 RPC");
            }
        }
        else
        {
            Debug.LogWarning($"MultiplayerLobbyController: 无法开始游戏 - lobbyManager: {lobbyManager != null}, runner: {runner != null}, IsRunning: {runner?.IsRunning}");
        }
    }
    
    /// <summary>
    /// 返回按钮点击事件
    /// </summary>
    public void OnReturnButtonClicked()
    {
        Debug.Log("MultiplayerLobbyController: 返回按钮被点击");
        
        // 检查 EventSystem
        if (UnityEngine.EventSystems.EventSystem.current == null)
        {
            Debug.LogError("MultiplayerLobbyController: EventSystem.current 为 null！");
        }
        
        // 检查按钮状态
        if (returnButton != null)
        {
            Debug.Log($"MultiplayerLobbyController: returnButton.interactable = {returnButton.interactable}, enabled = {returnButton.enabled}");
        }
        
        PlayButtonClickSound();
        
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
        
        // 直接加载主菜单场景（不使用协程避免对象销毁问题）
        UnityEngine.SceneManagement.SceneManager.LoadScene(menuSceneName);
    }
    
    /// <summary>
    /// 延迟加载场景
    /// </summary>
    IEnumerator LoadSceneDelayed(string sceneName)
    {
        yield return new WaitForSeconds(0.2f);
        
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("MultiplayerLobbyController: 场景名称为空！");
            yield break;
        }
        
        try
        {
            SceneManager.LoadScene(sceneName);
            Debug.Log($"MultiplayerLobbyController: 加载场景: {sceneName}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"MultiplayerLobbyController: 场景加载失败: {sceneName}, 错误: {e.Message}");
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
    /// 检查音频资源是否已设置
    /// </summary>
    void LoadAudioClips()
    {
        if (buttonClickSound == null)
        {
            Debug.LogWarning("MultiplayerLobbyController: buttonClickSound 未设置！请在Inspector中分配音频文件。");
        }
        if (pageSwitchSound == null)
        {
            Debug.LogWarning("MultiplayerLobbyController: pageSwitchSound 未设置！请在Inspector中分配音频文件。");
        }
    }
}
