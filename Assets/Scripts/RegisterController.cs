using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// 注册页面控制器
/// </summary>
public class RegisterController : MonoBehaviour
{
    [Header("UI引用")]
    public InputField usernameInput;
    public InputField passwordInput;
    public InputField confirmPasswordInput; // 确认密码（可选）
    public Button registerButton;
    public Button backButton;
    public Text messageText;
    
    [Header("场景设置")]
    [Tooltip("登录场景名称（必须是 'login'）")]
    public string loginSceneName = "login"; // 登录场景名称
    [Tooltip("主菜单场景名称（注册成功后进入）")]
    public string menuSceneName = "start"; // 主菜单场景名称（注册成功后进入）
    
    [Header("UI面板")]
    public GameObject registerPanel; // 注册面板（如果使用面板切换）
    
    [Header("音效设置")]
    public AudioClip buttonClickSound;
    public AudioClip pageSwitchSound;
    
    private AudioSource audioSource;
    private DatabaseManager dbManager;
    
    void Start()
    {
        // 强制修复场景名称（确保使用正确的场景名称）
        if (loginSceneName != "login")
        {
            Debug.LogWarning($"RegisterController: 检测到错误的登录场景名称 '{loginSceneName}'，已自动修复为 'login'");
            loginSceneName = "login";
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
            Debug.LogWarning("RegisterController: MusicManager.Instance 为 null！");
        }
        
        // 初始化按钮事件
        if (registerButton != null)
        {
            registerButton.onClick.AddListener(OnRegisterButtonClicked);
        }
        
        if (backButton != null)
        {
            backButton.onClick.AddListener(OnBackButtonClicked);
        }
        
        // 确保注册面板显示
        if (registerPanel != null)
        {
            registerPanel.SetActive(true);
        }
        
        // 清空消息文本
        if (messageText != null)
        {
            messageText.text = "";
        }
    }
    
    /// <summary>
    /// 注册按钮点击事件
    /// </summary>
    public void OnRegisterButtonClicked()
    {
        PlayButtonClickSound();
        
        if (usernameInput == null || passwordInput == null)
        {
            ShowMessage("输入框未设置！", Color.red);
            return;
        }
        
        string username = usernameInput.text.Trim();
        string password = passwordInput.text;
        string confirmPassword = confirmPasswordInput != null ? confirmPasswordInput.text : password;
        
        // 验证输入
        if (string.IsNullOrEmpty(username))
        {
            ShowMessage("请输入账号！", Color.red);
            return;
        }
        
        if (username.Length < 3)
        {
            ShowMessage("账号长度至少3个字符！", Color.red);
            return;
        }
        
        if (string.IsNullOrEmpty(password))
        {
            ShowMessage("请输入密码！", Color.red);
            return;
        }
        
        if (password.Length < 3)
        {
            ShowMessage("密码长度至少3个字符！", Color.red);
            return;
        }
        
        // 如果设置了确认密码，验证两次密码是否一致
        if (confirmPasswordInput != null && password != confirmPassword)
        {
            ShowMessage("两次输入的密码不一致！", Color.red);
            return;
        }
        
        // 注册用户
        if (dbManager != null && dbManager.RegisterUser(username, password))
        {
            // 注册成功，自动登录
            int userId = dbManager.GetUserId(username);
            if (userId > 0)
            {
                // 设置当前用户
                UserDataManager.Instance.SetCurrentUser(userId, username);
                
                ShowMessage("注册成功！正在登录...", Color.green);
                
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
                ShowMessage("注册失败：无法获取用户ID", Color.red);
            }
        }
        else
        {
            ShowMessage("注册失败：用户名已存在或发生错误！", Color.red);
        }
    }
    
    /// <summary>
    /// 返回按钮点击事件
    /// </summary>
    public void OnBackButtonClicked()
    {
        PlayButtonClickSound();
        
        Debug.Log($"RegisterController: 返回按钮被点击，准备返回登录页面: {loginSceneName}");
        
        // 暂停背景音乐（切换场景时暂停）
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.PauseMusic();
        }
        
        // 返回登录页面
        if (!string.IsNullOrEmpty(loginSceneName))
        {
            Debug.Log($"RegisterController: 开始加载登录场景: {loginSceneName}");
            StartCoroutine(LoadSceneDelayed(loginSceneName, true));
        }
        else
        {
            Debug.LogError("RegisterController: loginSceneName 为空！无法返回登录页面");
            ShowMessage("场景名称未设置！", Color.red);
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
            Debug.Log("RegisterController: 播放按钮点击音效");
        }
        else
        {
            Debug.LogWarning($"RegisterController: 无法播放按钮音效 - audioSource: {audioSource != null}, buttonClickSound: {buttonClickSound != null}");
        }
    }
    
    /// <summary>
    /// 延迟加载场景
    /// </summary>
    IEnumerator LoadSceneDelayed(string sceneName, bool playPageSwitchSound = false)
    {
        Debug.Log($"RegisterController: LoadSceneDelayed 开始，场景名称: {sceneName}");
        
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
        
        Debug.Log($"RegisterController: 正在加载场景: {sceneName}");
        
        // 检查场景是否存在
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("RegisterController: 场景名称为空！");
            ShowMessage("场景名称未设置！", Color.red);
            yield break;
        }
        
        // 尝试加载场景
        try
        {
            SceneManager.LoadScene(sceneName);
            Debug.Log($"RegisterController: 场景加载命令已发送: {sceneName}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"RegisterController: 场景加载失败: {sceneName}, 错误: {e.Message}");
            ShowMessage($"场景加载失败: {sceneName}\n请检查场景是否已添加到Build Settings", Color.red);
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
            Debug.LogWarning("RegisterController: buttonClickSound 未设置！请在Inspector中为RegisterController组件分配音频文件。");
        }
        if (pageSwitchSound == null)
        {
            Debug.LogWarning("RegisterController: pageSwitchSound 未设置！请在Inspector中为RegisterController组件分配音频文件。");
        }
    }
}
