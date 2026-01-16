using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// 登录页面控制器
/// </summary>
public class LoginController : MonoBehaviour
{
    [Header("UI引用")]
    public InputField usernameInput;
    public InputField passwordInput;
    public Button loginButton;
    public Button registerButton;
    public Text messageText;
    
    [Header("场景设置")]
    public string menuSceneName = "start"; // 主菜单场景名称
    public string registerSceneName = "Register"; // 注册场景名称（如果使用场景切换）
    
    [Header("UI面板")]
    public GameObject loginPanel; // 登录面板（如果使用面板切换）
    
    [Header("音效设置")]
    public AudioClip buttonClickSound;
    public AudioClip pageSwitchSound;
    
    private AudioSource audioSource;
    private DatabaseManager dbManager;
    
    void Start()
    {
        // 强制修复场景名称（确保使用正确的场景名称）
        if (registerSceneName != "Register")
        {
            Debug.LogWarning($"LoginController: 检测到错误的注册场景名称 '{registerSceneName}'，已自动修复为 'Register'");
            registerSceneName = "Register";
        }
        
        // 确保有AudioSource组件
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }
        
        // 获取数据库管理器
        dbManager = DatabaseManager.Instance;
        
        // 加载音效资源
        LoadAudioClips();
        
        // 播放开始页面背景音乐（如果之前暂停了，恢复播放；否则播放新的）
        if (MusicManager.Instance != null)
        {
            // 尝试恢复音乐（如果之前暂停了）
            MusicManager.Instance.ResumeMusic();
            // 如果恢复失败（没有暂停的音乐），则播放新的
            if (!MusicManager.Instance.IsPlaying())
            {
                MusicManager.Instance.PlayMenuBGM();
            }
        }
        else
        {
            Debug.LogWarning("LoginController: MusicManager.Instance 为 null！");
        }
        
        // 初始化按钮事件
        if (loginButton != null)
        {
            loginButton.onClick.AddListener(OnLoginButtonClicked);
        }
        
        if (registerButton != null)
        {
            registerButton.onClick.AddListener(OnRegisterButtonClicked);
        }
        
        // 确保登录面板显示
        if (loginPanel != null)
        {
            loginPanel.SetActive(true);
        }
        
        // 清空消息文本
        if (messageText != null)
        {
            messageText.text = "";
        }
        
        // 检查是否已经登录（自动登录）
        if (UserDataManager.Instance != null && UserDataManager.Instance.IsLoggedIn())
        {
            // 如果已登录，直接进入主菜单
            StartCoroutine(LoadSceneDelayed(menuSceneName, true));
        }
    }
    
    /// <summary>
    /// 登录按钮点击事件
    /// </summary>
    public void OnLoginButtonClicked()
    {
        PlayButtonClickSound();
        
        if (usernameInput == null || passwordInput == null)
        {
            ShowMessage("输入框未设置！", Color.red);
            return;
        }
        
        string username = usernameInput.text.Trim();
        string password = passwordInput.text;
        
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            ShowMessage("请输入账号和密码！", Color.red);
            return;
        }
        
        // 验证登录
        if (dbManager != null && dbManager.LoginUser(username, password))
        {
            // 登录成功
            int userId = dbManager.GetUserId(username);
            if (userId > 0)
            {
                // 设置当前用户
                UserDataManager.Instance.SetCurrentUser(userId, username);
                
                // 加载用户游戏数据
                LoadUserGameData(userId);
                
                ShowMessage("登录成功！", Color.green);
                
                // 暂停背景音乐（切换场景时暂停）
                if (MusicManager.Instance != null)
                {
                    MusicManager.Instance.PauseMusic();
                }
                
                // 延迟加载主菜单场景
                StartCoroutine(LoadSceneDelayed(menuSceneName, true));
            }
            else
            {
                ShowMessage("登录失败：无法获取用户ID", Color.red);
            }
        }
        else
        {
            ShowMessage("账号或密码错误！", Color.red);
        }
    }
    
    /// <summary>
    /// 注册按钮点击事件
    /// </summary>
    public void OnRegisterButtonClicked()
    {
        PlayButtonClickSound();
        
        // 暂停背景音乐（切换场景时暂停）
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.PauseMusic();
        }
        
        // 切换到注册页面
        // 如果使用场景切换
        if (!string.IsNullOrEmpty(registerSceneName))
        {
            StartCoroutine(LoadSceneDelayed(registerSceneName, true));
        }
        // 如果使用面板切换，可以在这里切换面板
    }
    
    /// <summary>
    /// 加载用户游戏数据
    /// </summary>
    void LoadUserGameData(int userId)
    {
        if (dbManager == null) return;
        
        DatabaseManager.GameDataResult gameData = dbManager.LoadGameData(userId);
        
        // 将数据加载到PlayerPrefs（为了兼容现有系统）
        PlayerPrefs.SetInt("PlayerCoins", gameData.coins);
        PlayerPrefs.SetInt("GameDifficulty", gameData.difficulty);
        
        for (int i = 0; i < gameData.shopItems.Length && i < 10; i++)
        {
            PlayerPrefs.SetFloat($"ShopItem_{i}_Value", gameData.shopItems[i]);
        }
        
        PlayerPrefs.Save();
        
        Debug.Log($"LoginController: 已加载用户ID {userId} 的游戏数据");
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
            
            // 3秒后清空消息
            StartCoroutine(ClearMessageDelayed());
        }
    }
    
    /// <summary>
    /// 延迟清空消息
    /// </summary>
    IEnumerator ClearMessageDelayed()
    {
        yield return new WaitForSeconds(3f);
        if (messageText != null)
        {
            messageText.text = "";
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
            Debug.Log("LoginController: 播放按钮点击音效");
        }
        else
        {
            Debug.LogWarning($"LoginController: 无法播放按钮音效 - audioSource: {audioSource != null}, buttonClickSound: {buttonClickSound != null}");
        }
    }
    
    /// <summary>
    /// 检查音频资源是否已设置（打包后必须通过Inspector设置）
    /// </summary>
    void LoadAudioClips()
    {
        // 检查音频文件是否已设置，如果未设置则输出警告
        if (buttonClickSound == null)
        {
            Debug.LogWarning("LoginController: buttonClickSound 未设置！请在Inspector中为LoginController组件分配音频文件。");
        }
        if (pageSwitchSound == null)
        {
            Debug.LogWarning("LoginController: pageSwitchSound 未设置！请在Inspector中为LoginController组件分配音频文件。");
        }
    }
    
    /// <summary>
    /// 延迟加载场景
    /// </summary>
    IEnumerator LoadSceneDelayed(string sceneName, bool playPageSwitchSound = false)
    {
        Debug.Log($"LoginController: LoadSceneDelayed 开始，场景名称: {sceneName}");
        
        if (playPageSwitchSound && audioSource != null && pageSwitchSound != null)
        {
            yield return new WaitForSeconds(0.1f);
            audioSource.PlayOneShot(pageSwitchSound);
            yield return new WaitForSeconds(0.1f);
        }
        else
        {
            yield return new WaitForSeconds(0.2f);
        }
        
        Debug.Log($"LoginController: 正在加载场景: {sceneName}");
        
        // 检查场景是否存在
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("LoginController: 场景名称为空！");
            if (messageText != null)
            {
                ShowMessage("场景名称未设置！", Color.red);
            }
            yield break;
        }
        
        // 尝试加载场景
        try
        {
            SceneManager.LoadScene(sceneName);
            Debug.Log($"LoginController: 场景加载命令已发送: {sceneName}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"LoginController: 场景加载失败: {sceneName}, 错误: {e.Message}");
            if (messageText != null)
            {
                ShowMessage($"场景加载失败: {sceneName}\n请检查场景是否已添加到Build Settings", Color.red);
            }
        }
    }
}
