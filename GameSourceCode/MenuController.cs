using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

public class MenuController : MonoBehaviour
{
    private AudioSource audioSource;
    [Header("UI按钮引用")]
    public Button startButton; // 开始游戏按钮
    public Button shopButton; // 商店按钮
    public Button quitButton; // 退出游戏按钮
    
    [Header("场景设置")]
    public string gameSceneName = "GameScene"; // 游戏主场景名称
    public string shopSceneName = "store"; // 商店场景名称
    
    [Header("UI面板")]
    public GameObject mainMenuPanel;
    
    [Header("音效设置")]
    [Tooltip("页面按钮音效（开始游戏、商店、退出等）")]
    public AudioClip buttonClickSound;
    [Tooltip("切换页面音效")]
    public AudioClip pageSwitchSound;
    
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
        
        // 播放开始页面背景音乐
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.PlayMenuBGM();
        }
        
        // 初始化按钮事件
        if (startButton != null)
        {
            startButton.onClick.AddListener(OnStartButtonClicked);
        }
        
        if (shopButton != null)
        {
            shopButton.onClick.AddListener(OnShopButtonClicked);
        }
        
        if (quitButton != null)
        {
            quitButton.onClick.AddListener(OnQuitButtonClicked);
        }
        
        // 确保主菜单面板显示
        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(true);
        }
    }
    
    /// <summary>
    /// 开始游戏按钮点击事件
    /// </summary>
    public void OnStartButtonClicked()
    {
        // 播放按钮点击音效
        PlayButtonClickSound();
        
        Debug.Log("开始游戏 - 加载场景: " + gameSceneName);
        
        // 检查场景名称是否设置
        if (string.IsNullOrEmpty(gameSceneName))
        {
            Debug.LogError("游戏场景名称未设置！请在MenuController中设置gameSceneName。");
            return;
        }
        
        // 延迟加载场景，让音效播放
        StartCoroutine(LoadSceneDelayed(gameSceneName, true));
    }
    
    /// <summary>
    /// 商店按钮点击事件
    /// </summary>
    public void OnShopButtonClicked()
    {
        // 播放按钮点击音效
        PlayButtonClickSound();
        
        Debug.Log("打开商店 - 加载场景: " + shopSceneName);
        
        // 检查场景名称是否设置
        if (string.IsNullOrEmpty(shopSceneName))
        {
            Debug.LogError("商店场景名称未设置！请在MenuController中设置shopSceneName。");
            return;
        }
        
        // 延迟加载场景，让音效播放
        StartCoroutine(LoadSceneDelayed(shopSceneName, true));
    }
    
    /// <summary>
    /// 退出游戏按钮点击事件
    /// </summary>
    public void OnQuitButtonClicked()
    {
        // 播放按钮点击音效
        PlayButtonClickSound();
        
        Debug.Log("退出游戏");
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }
    
    /// <summary>
    /// 播放按钮点击音效
    /// </summary>
    void PlayButtonClickSound()
    {
        if (audioSource != null && buttonClickSound != null)
        {
            audioSource.PlayOneShot(buttonClickSound);
            Debug.Log("MenuController: 播放按钮点击音效");
        }
        else
        {
            Debug.LogWarning($"MenuController: 无法播放按钮音效 - audioSource: {audioSource != null}, buttonClickSound: {buttonClickSound != null}");
        }
    }
    
    /// <summary>
    /// 延迟加载场景
    /// </summary>
    IEnumerator LoadSceneDelayed(string sceneName, bool playPageSwitchSound = false)
    {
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
        SceneManager.LoadScene(sceneName);
    }
    
    /// <summary>
    /// 检查音频资源是否已设置（打包后必须通过Inspector设置）
    /// </summary>
    void LoadAudioClips()
    {
        // 检查音频文件是否已设置，如果未设置则输出警告
        if (buttonClickSound == null)
        {
            Debug.LogWarning("MenuController: buttonClickSound 未设置！请在Inspector中为MenuController组件分配音频文件。");
        }
        if (pageSwitchSound == null)
        {
            Debug.LogWarning("MenuController: pageSwitchSound 未设置！请在Inspector中为MenuController组件分配音频文件。");
        }
    }
}

