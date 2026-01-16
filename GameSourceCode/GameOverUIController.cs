using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// 游戏失败UI控制器 - 管理游戏失败界面
/// </summary>
public class GameOverUIController : MonoBehaviour
{
    [Header("UI引用")]
    public GameObject gameOverPanel; // 游戏失败面板
    public Text gameOverText; // 游戏失败文本
    public Button confirmButton; // 确认按钮
    
    [Header("场景设置")]
    public string menuSceneName = "start"; // 主菜单场景名称
    
    [Header("音效设置")]
    [Tooltip("按钮点击音效")]
    public AudioClip buttonClickSound;
    
    private AudioSource audioSource;
    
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
        
        // 初始隐藏游戏失败面板
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }
        
        // 初始化按钮事件
        if (confirmButton != null)
        {
            confirmButton.onClick.AddListener(OnConfirmButtonClicked);
        }
    }
    
    /// <summary>
    /// 显示游戏失败界面
    /// </summary>
    public void ShowGameOver()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }
        
        // 解锁鼠标
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
    
    /// <summary>
    /// 确认按钮点击事件（返回主菜单）
    /// </summary>
    void OnConfirmButtonClicked()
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
            Debug.LogWarning("GameOverUIController: buttonClickSound 未设置！请在Inspector中为GameOverUIController组件分配音频文件。");
        }
    }
}

