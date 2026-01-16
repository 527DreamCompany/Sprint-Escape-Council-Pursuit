using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// 暂停菜单控制器 - 处理ESC键和菜单显示
/// </summary>
public class PauseMenuController : MonoBehaviour
{
    [Header("UI引用")]
    public GameObject pauseMenuCanvas; // 暂停菜单Canvas
    public Button continueButton; // 继续游戏按钮
    public Button mainMenuButton; // 回到主界面按钮
    public Button quitButton; // 退出游戏按钮
    
    [Header("场景设置")]
    public string menuSceneName = "start"; // 主菜单场景名称
    
    [Header("音效设置")]
    [Tooltip("按钮点击音效")]
    public AudioClip buttonClickSound;
    
    private bool isPaused = false;
    private AudioSource audioSource;
    
    void Start()
    {
        // 确保游戏时间正常
        Time.timeScale = 1f;
        
        // 确保有AudioSource组件
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }
        
        // 加载音效资源
        LoadAudioClips();
        
        // 初始化按钮事件
        if (continueButton != null)
        {
            continueButton.onClick.AddListener(OnContinueButtonClicked);
        }
        
        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(OnMainMenuButtonClicked);
        }
        
        if (quitButton != null)
        {
            quitButton.onClick.AddListener(OnQuitButtonClicked);
        }
        
        // 初始隐藏菜单
        if (pauseMenuCanvas != null)
        {
            pauseMenuCanvas.SetActive(false);
        }
        
        // 确保初始状态不是暂停
        isPaused = false;
    }
    
    void Update()
    {
        // 检测ESC键
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePauseMenu();
        }
    }
    
    /// <summary>
    /// 切换暂停菜单显示/隐藏
    /// </summary>
    void TogglePauseMenu()
    {
        isPaused = !isPaused;
        
        if (pauseMenuCanvas != null)
        {
            pauseMenuCanvas.SetActive(isPaused);
        }
        
        // 暂停/恢复游戏时间
        Time.timeScale = isPaused ? 0f : 1f;
        
        // 暂停/恢复背景音乐
        if (MusicManager.Instance != null)
        {
            if (isPaused)
            {
                MusicManager.Instance.PauseMusic();
            }
            else
            {
                MusicManager.Instance.ResumeMusic();
            }
        }
        
        // 控制鼠标光标
        if (isPaused)
        {
            // 暂停时解锁鼠标，显示光标
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            // 继续游戏时锁定鼠标，隐藏光标
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
    
    /// <summary>
    /// 继续游戏按钮点击事件
    /// </summary>
    void OnContinueButtonClicked()
    {
        PlayButtonSound();
        
        isPaused = false;
        
        if (pauseMenuCanvas != null)
        {
            pauseMenuCanvas.SetActive(false);
        }
        
        Time.timeScale = 1f;
        
        // 恢复背景音乐
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.ResumeMusic();
        }
        
        // 锁定鼠标，隐藏光标
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
    
    /// <summary>
    /// 回到主界面按钮点击事件
    /// </summary>
    void OnMainMenuButtonClicked()
    {
        PlayButtonSound();
        
        // 恢复时间
        Time.timeScale = 1f;
        
        // 加载主菜单场景
        if (string.IsNullOrEmpty(menuSceneName))
        {
            Debug.LogError("主菜单场景名称未设置！");
            return;
        }
        
        SceneManager.LoadScene(menuSceneName);
    }
    
    /// <summary>
    /// 退出游戏按钮点击事件
    /// </summary>
    void OnQuitButtonClicked()
    {
        PlayButtonSound();
        
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }
    
    /// <summary>
    /// 播放按钮点击音效
    /// </summary>
    void PlayButtonSound()
    {
        if (audioSource != null && buttonClickSound != null)
        {
            audioSource.PlayOneShot(buttonClickSound);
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
            Debug.LogWarning("PauseMenuController: buttonClickSound 未设置！请在Inspector中为PauseMenuController组件分配音频文件。");
        }
    }
    
    void OnDestroy()
    {
        // 确保退出时恢复时间
        Time.timeScale = 1f;
    }
}

