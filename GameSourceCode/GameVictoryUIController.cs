using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// 游戏完成结算UI控制器 - 管理游戏完成结算界面
/// </summary>
public class GameVictoryUIController : MonoBehaviour
{
    [Header("UI引用")]
    public GameObject victoryPanel; // 游戏完成面板
    public Text titleText; // 标题文本
    public Text phoneText; // 手机数量文本
    public Text coinText; // 金币文本
    public Text arrowText; // 箭头文本
    public Button returnButton; // 返回主菜单按钮
    
    [Header("场景设置")]
    public string menuSceneName = "start"; // 主菜单场景名称
    
    [Header("动画设置")]
    public float animationDelay = 0.5f; // 每个元素出现的延迟时间
    public float fadeInDuration = 0.5f; // 淡入动画时长
    
    [Header("音效设置")]
    [Tooltip("按钮点击音效")]
    public AudioClip buttonClickSound;
    
    private bool isAnimating = false;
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
        
        // 初始隐藏游戏完成面板
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(false);
        }
        
        // 初始化按钮事件
        if (returnButton != null)
        {
            returnButton.onClick.AddListener(OnReturnButtonClicked);
        }
        
        // 初始隐藏所有文本元素
        if (titleText != null) titleText.gameObject.SetActive(false);
        if (phoneText != null) phoneText.gameObject.SetActive(false);
        if (arrowText != null) arrowText.gameObject.SetActive(false);
        if (coinText != null) coinText.gameObject.SetActive(false);
        if (returnButton != null) returnButton.gameObject.SetActive(false);
    }
    
    /// <summary>
    /// 显示游戏完成结算界面
    /// </summary>
    public void ShowVictory(int phoneCount, int coinsEarned)
    {
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
        }
        
        // 解锁鼠标
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        
        // 开始动画序列
        StartCoroutine(AnimateVictorySequence(phoneCount, coinsEarned));
    }
    
    /// <summary>
    /// 动画序列：依次显示各个元素
    /// </summary>
    IEnumerator AnimateVictorySequence(int phoneCount, int coinsEarned)
    {
        isAnimating = true;
        
        // 1. 显示标题
        if (titleText != null)
        {
            titleText.gameObject.SetActive(true);
            titleText.text = "恭喜你完成校园跑";
            StartCoroutine(FadeInText(titleText));
            yield return new WaitForSecondsRealtime(animationDelay);
        }
        
        // 2. 显示手机数量
        if (phoneText != null)
        {
            phoneText.gameObject.SetActive(true);
            phoneText.text = $"手机 × {phoneCount}";
            StartCoroutine(FadeInText(phoneText));
            yield return new WaitForSecondsRealtime(animationDelay);
        }
        
        // 3. 显示箭头
        if (arrowText != null)
        {
            arrowText.gameObject.SetActive(true);
            arrowText.text = "→";
            StartCoroutine(FadeInText(arrowText));
            yield return new WaitForSecondsRealtime(animationDelay);
        }
        
        // 4. 显示金币（带数字递增动画）
        if (coinText != null)
        {
            coinText.gameObject.SetActive(true);
            yield return StartCoroutine(AnimateCoinText(coinText, coinsEarned));
            yield return new WaitForSecondsRealtime(animationDelay);
        }
        
        // 5. 显示返回按钮
        if (returnButton != null)
        {
            returnButton.gameObject.SetActive(true);
            StartCoroutine(FadeInButton(returnButton));
        }
        
        isAnimating = false;
    }
    
    /// <summary>
    /// 文本淡入动画
    /// </summary>
    IEnumerator FadeInText(Text text)
    {
        if (text == null) yield break;
        
        Color originalColor = text.color;
        text.color = new Color(originalColor.r, originalColor.g, originalColor.b, 0f);
        
        float elapsed = 0f;
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float alpha = Mathf.Lerp(0f, 1f, elapsed / fadeInDuration);
            text.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);
            yield return null;
        }
        
        text.color = originalColor;
    }
    
    /// <summary>
    /// 金币文本数字递增动画
    /// </summary>
    IEnumerator AnimateCoinText(Text text, int targetValue)
    {
        if (text == null) yield break;
        
        Color originalColor = text.color;
        text.color = new Color(originalColor.r, originalColor.g, originalColor.b, 0f);
        
        // 淡入
        float elapsed = 0f;
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float alpha = Mathf.Lerp(0f, 1f, elapsed / fadeInDuration);
            text.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);
            yield return null;
        }
        
        text.color = originalColor;
        
        // 数字递增动画
        int currentValue = 0;
        float incrementSpeed = targetValue / 1.0f; // 1秒内完成递增
        
        while (currentValue < targetValue)
        {
            currentValue = Mathf.Min(currentValue + Mathf.CeilToInt(incrementSpeed * Time.unscaledDeltaTime), targetValue);
            text.text = $"金币 + {currentValue}";
            yield return null;
        }
        
        text.text = $"金币 + {targetValue}";
    }
    
    /// <summary>
    /// 按钮淡入动画
    /// </summary>
    IEnumerator FadeInButton(Button button)
    {
        if (button == null) yield break;
        
        Image buttonImage = button.GetComponent<Image>();
        Text buttonText = button.GetComponentInChildren<Text>();
        
        if (buttonImage != null)
        {
            Color originalColor = buttonImage.color;
            buttonImage.color = new Color(originalColor.r, originalColor.g, originalColor.b, 0f);
            
            float elapsed = 0f;
            while (elapsed < fadeInDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float alpha = Mathf.Lerp(0f, 1f, elapsed / fadeInDuration);
                buttonImage.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);
                yield return null;
            }
            
            buttonImage.color = originalColor;
        }
        
        if (buttonText != null)
        {
            Color originalColor = buttonText.color;
            buttonText.color = new Color(originalColor.r, originalColor.g, originalColor.b, 0f);
            
            float elapsed = 0f;
            while (elapsed < fadeInDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float alpha = Mathf.Lerp(0f, 1f, elapsed / fadeInDuration);
                buttonText.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);
                yield return null;
            }
            
            buttonText.color = originalColor;
        }
    }
    
    /// <summary>
    /// 返回主菜单按钮点击事件
    /// </summary>
    void OnReturnButtonClicked()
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
            Debug.LogWarning("GameVictoryUIController: buttonClickSound 未设置！请在Inspector中为GameVictoryUIController组件分配音频文件。");
        }
    }
}

