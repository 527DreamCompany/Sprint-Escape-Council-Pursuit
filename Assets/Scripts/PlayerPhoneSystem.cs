using UnityEngine;
using System.Collections;
using FusionGame;

/// <summary>
/// 玩家手机系统 - 管理手机数量、无敌时间和碰撞检测
/// </summary>
public class PlayerPhoneSystem : MonoBehaviour
{
    [Header("手机设置")]
    public float invincibleDuration = 5f; // 无敌时间（秒）
    
    [Header("音效设置")]
    [Tooltip("手机减少音效")]
    public AudioClip phoneLostSound;
    [Tooltip("游戏失败音效")]
    public AudioClip gameOverSound;
    
    private float currentPhoneCount = 4f; // 当前手机数量
    private bool isInvincible = false; // 是否无敌
    private float invincibleTimer = 0f; // 无敌计时器
    private GameUIController gameUIController;
    private GameOverUIController gameOverUI;
    private AudioSource audioSource;
    
    void Start()
    {
        // 从商店升级值（局外值）加载手机数量作为初始值
        // ShopItem_3_Value 是商店中升级的永久值，不会被局内扣手机影响
        float shopPhoneCount = PlayerPrefs.GetFloat("ShopItem_3_Value", 4.0f);
        currentPhoneCount = shopPhoneCount; // 局内手机数量从商店值开始
        
        Debug.Log($"PlayerPhoneSystem: Start() - 从商店加载手机数量（局外值）: {shopPhoneCount}，局内初始值: {currentPhoneCount}");
        
        // 只确保手机数量不为负数
        if (currentPhoneCount < 0f)
        {
            currentPhoneCount = 0f;
            Debug.LogWarning($"PlayerPhoneSystem: 检测到手机数量为负数，已修正为0");
        }
        
        // 如果PlayerPrefs中没有保存过值（首次运行），才使用默认值4
        if (!PlayerPrefs.HasKey("ShopItem_3_Value"))
        {
            currentPhoneCount = 4.0f;
            PlayerPrefs.SetFloat("ShopItem_3_Value", currentPhoneCount);
            PlayerPrefs.Save();
            Debug.Log($"PlayerPhoneSystem: 首次运行，初始化手机数量为4");
        }
        
        gameUIController = FindObjectOfType<GameUIController>();
        gameOverUI = FindObjectOfType<GameOverUIController>();
        
        // 确保有AudioSource组件（但不要和PlayerController的footstepAudioSource冲突）
        // 检查是否已经有其他AudioSource（可能是脚步声的）
        AudioSource[] allAudioSources = GetComponents<AudioSource>();
        if (allAudioSources.Length > 0)
        {
            // 如果已经有AudioSource，使用第一个
            audioSource = allAudioSources[0];
        }
        else
        {
            // 如果没有，创建一个新的
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }
        
        // 加载音效资源
        LoadAudioClips();
        
        // 更新UI显示
        UpdatePhoneDisplay();
    }
    
    void Update()
    {
        // 更新无敌时间
        if (isInvincible)
        {
            invincibleTimer -= Time.deltaTime;
            if (invincibleTimer <= 0f)
            {
                isInvincible = false;
            }
        }
    }
    
    /// <summary>
    /// 当NPC碰撞到玩家时调用（由NPCController调用）
    /// </summary>
    public void OnNPCCollision()
    {
        // 如果无敌，不扣手机
        if (isInvincible)
        {
            Debug.Log($"PlayerPhoneSystem: 玩家处于无敌状态，忽略碰撞。剩余无敌时间: {invincibleTimer:F2}秒");
            return;
        }
        
        float oldPhoneCount = currentPhoneCount;
        
        // 扣一部手机
        currentPhoneCount -= 1f;
        if (currentPhoneCount < 0f)
        {
            currentPhoneCount = 0f;
        }
        
        Debug.Log($"PlayerPhoneSystem: 被NPC碰撞，扣手机。之前: {oldPhoneCount:F0}，之后: {currentPhoneCount:F0}（局内值，不影响商店升级值）");
        
        // 播放手机减少音效
        if (audioSource != null && phoneLostSound != null)
        {
            audioSource.PlayOneShot(phoneLostSound);
            Debug.Log("PlayerPhoneSystem: 播放手机减少音效");
        }
        else
        {
            Debug.LogWarning($"PlayerPhoneSystem: 无法播放手机减少音效 - audioSource: {audioSource != null}, phoneLostSound: {phoneLostSound != null}");
        }
        
        // 注意：不保存到 ShopItem_3_Value！
        // ShopItem_3_Value 是商店升级的永久值，局内扣手机只影响内存中的 currentPhoneCount
        // 这样退出游戏后，商店中显示的还是原来的升级值
        
        // 更新UI显示
        UpdatePhoneDisplay();
        
        // 如果手机为0，游戏失败
        if (currentPhoneCount <= 0f)
        {
            OnGameOver();
        }
        else
        {
            // 开始无敌时间
            StartInvincible();
            Debug.Log($"PlayerPhoneSystem: 开始无敌时间 {invincibleDuration}秒");
        }
    }
    
    /// <summary>
    /// 开始无敌时间
    /// </summary>
    void StartInvincible()
    {
        isInvincible = true;
        invincibleTimer = invincibleDuration;
    }
    
    /// <summary>
    /// 更新手机数量显示
    /// </summary>
    void UpdatePhoneDisplay()
    {
        if (gameUIController != null)
        {
            gameUIController.UpdatePhoneDisplay();
        }
    }
    
    /// <summary>
    /// 游戏失败
    /// </summary>
    void OnGameOver()
    {
        // 播放游戏失败音效
        if (audioSource != null && gameOverSound != null)
        {
            audioSource.PlayOneShot(gameOverSound);
            Debug.Log("PlayerPhoneSystem: 播放游戏失败音效");
        }
        else
        {
            Debug.LogWarning($"PlayerPhoneSystem: 无法播放游戏失败音效 - audioSource: {audioSource != null}, gameOverSound: {gameOverSound != null}");
        }
        
        // 如果是联机模式，发送失败消息给另一方
        NetworkGameStateManager stateManager = NetworkGameStateManager.Instance;
        if (stateManager != null)
        {
            Debug.Log("PlayerPhoneSystem: 发送失败消息给另一方");
            stateManager.SendDefeat();
        }
        
        // 暂停游戏
        Time.timeScale = 0f;
        
        // 显示游戏失败UI
        if (gameOverUI != null)
        {
            gameOverUI.ShowGameOver();
        }
        else
        {
            Debug.LogError("GameOverUIController未找到！请确保场景中有GameOverUIController组件。");
        }
    }
    
    /// <summary>
    /// 加载音效资源（编辑器模式下自动加载）
    /// </summary>
    void LoadAudioClips()
    {
        // 检查音频文件是否已设置，如果未设置则输出警告
        if (phoneLostSound == null)
        {
            Debug.LogWarning("PlayerPhoneSystem: phoneLostSound 未设置！请在Inspector中为PlayerPhoneSystem组件分配音频文件。");
        }
        if (gameOverSound == null)
        {
            Debug.LogWarning("PlayerPhoneSystem: gameOverSound 未设置！请在Inspector中为PlayerPhoneSystem组件分配音频文件。");
        }
    }
    
    /// <summary>
    /// 获取当前手机数量
    /// </summary>
    public float GetPhoneCount()
    {
        return currentPhoneCount;
    }
    
    /// <summary>
    /// 是否无敌
    /// </summary>
    public bool IsInvincible()
    {
        return isInvincible;
    }
    
    /// <summary>
    /// 获取剩余无敌时间
    /// </summary>
    public float GetInvincibleTimeRemaining()
    {
        return isInvincible ? invincibleTimer : 0f;
    }
}

