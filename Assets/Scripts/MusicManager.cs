using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 音乐管理器 - 单例模式，统一管理背景音乐
/// </summary>
public class MusicManager : MonoBehaviour
{
    private static MusicManager instance;
    public static MusicManager Instance
    {
        get
        {
            if (instance == null)
            {
                // 首先尝试在场景中查找已存在的MusicManager
                instance = FindObjectOfType<MusicManager>();
                
                // 如果场景中没有，则创建一个新的
                if (instance == null)
                {
                    GameObject go = new GameObject("MusicManager");
                    instance = go.AddComponent<MusicManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return instance;
        }
    }
    
    [Header("背景音乐设置")]
    [Tooltip("开始页面背景音乐")]
    public AudioClip menuBGM;
    [Tooltip("商店页面背景音乐")]
    public AudioClip shopBGM;
    [Tooltip("游戏页面背景音乐")]
    public AudioClip gameBGM;
    [Tooltip("追逐音乐")]
    public AudioClip chaseBGM;
    
    [Header("音量设置")]
    [Range(0f, 1f)]
    [Tooltip("背景音乐音量（包括菜单、商店、游戏和追逐音乐）")]
    public float bgmVolume = 0.12f; // 背景音乐音量（所有BGM统一使用此音量）
    
    private AudioSource audioSource;
    private AudioClip currentBGM;
    private bool isPaused = false;
    private float pausedTime = 0f; // 暂停时的时间位置
    
    // 为每首音乐保存独立的播放位置
    private Dictionary<AudioClip, float> musicPositions = new Dictionary<AudioClip, float>();
    
    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeAudioSource();
            LoadAudioClips();
        }
        else if (instance != this)
        {
            Destroy(gameObject);
        }
    }
    
    void InitializeAudioSource()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.volume = bgmVolume;
    }
    
    /// <summary>
    /// 检查音频资源是否已设置（打包后必须通过Inspector设置）
    /// </summary>
    void LoadAudioClips()
    {
        // 检查音频文件是否已设置，如果未设置则输出警告
        if (menuBGM == null)
        {
            Debug.LogWarning("MusicManager: menuBGM 未设置！请在Inspector中为MusicManager组件分配音频文件。");
        }
        if (shopBGM == null)
        {
            Debug.LogWarning("MusicManager: shopBGM 未设置！请在Inspector中为MusicManager组件分配音频文件。");
        }
        if (gameBGM == null)
        {
            Debug.LogWarning("MusicManager: gameBGM 未设置！请在Inspector中为MusicManager组件分配音频文件。");
        }
        if (chaseBGM == null)
        {
            Debug.LogWarning("MusicManager: chaseBGM 未设置！请在Inspector中为MusicManager组件分配音频文件。");
        }
    }
    
    /// <summary>
    /// 播放开始页面背景音乐
    /// </summary>
    public void PlayMenuBGM()
    {
        PlayBGM(menuBGM);
    }
    
    /// <summary>
    /// 播放商店页面背景音乐
    /// </summary>
    public void PlayShopBGM()
    {
        PlayBGM(shopBGM);
    }
    
    /// <summary>
    /// 播放游戏页面背景音乐
    /// </summary>
    public void PlayGameBGM()
    {
        PlayBGM(gameBGM);
    }
    
    /// <summary>
    /// 播放追逐音乐
    /// </summary>
    public void PlayChaseBGM()
    {
        PlayBGM(chaseBGM);
    }
    
    /// <summary>
    /// 播放指定的背景音乐
    /// </summary>
    private void PlayBGM(AudioClip bgm)
    {
        if (bgm == null)
        {
            Debug.LogWarning("MusicManager: 背景音乐未设置！");
            return;
        }
        
        // 如果已经在播放相同的音乐，不重复播放
        if (audioSource.isPlaying && currentBGM == bgm && !isPaused)
        {
            return;
        }
        
        // 如果切换的是不同的音乐，保存当前音乐的播放位置
        bool isSwitchingMusic = (currentBGM != null && currentBGM != bgm);
        if (isSwitchingMusic && audioSource.isPlaying)
        {
            // 保存当前音乐的播放位置
            if (currentBGM != null)
            {
                musicPositions[currentBGM] = audioSource.time;
                Debug.Log($"MusicManager: 保存音乐 {currentBGM.name} 的播放位置: {audioSource.time:F2}秒");
            }
        }
        
        // 如果之前暂停了且是同一首音乐，保存暂停位置
        if (isPaused && !isSwitchingMusic && pausedTime > 0f)
        {
            if (currentBGM != null)
            {
                musicPositions[currentBGM] = pausedTime;
            }
        }
        
        currentBGM = bgm;
        audioSource.clip = bgm;
        audioSource.volume = bgmVolume;
        
        // 从保存的位置继续播放（如果存在），否则从头播放
        if (musicPositions.ContainsKey(bgm))
        {
            audioSource.time = musicPositions[bgm];
            Debug.Log($"MusicManager: 从保存位置继续播放 {bgm.name}，位置: {audioSource.time:F2}秒");
        }
        else
        {
            audioSource.time = 0f;
            musicPositions[bgm] = 0f;
        }
        
        audioSource.Play();
        isPaused = false;
        pausedTime = 0f;
        
        Debug.Log($"MusicManager: 播放背景音乐 - {bgm.name}");
    }
    
    /// <summary>
    /// 暂停音乐（保存当前位置，以便恢复时继续播放）
    /// </summary>
    public void PauseMusic()
    {
        if (audioSource != null && audioSource.isPlaying && currentBGM != null)
        {
            pausedTime = audioSource.time;
            // 同时保存到字典中
            musicPositions[currentBGM] = pausedTime;
            audioSource.Pause();
            isPaused = true;
            Debug.Log($"MusicManager: 暂停音乐 {currentBGM.name}，当前位置: {pausedTime:F2}秒");
        }
    }
    
    /// <summary>
    /// 恢复音乐（从暂停位置继续播放）
    /// </summary>
    public void ResumeMusic()
    {
        if (audioSource != null && isPaused && currentBGM != null)
        {
            // 优先使用字典中保存的位置（更准确）
            if (musicPositions.ContainsKey(currentBGM))
            {
                audioSource.time = musicPositions[currentBGM];
            }
            else if (pausedTime > 0f)
            {
                audioSource.time = pausedTime;
            }
            audioSource.UnPause();
            isPaused = false;
            Debug.Log($"MusicManager: 恢复音乐 {currentBGM.name}，从位置: {audioSource.time:F2}秒继续播放");
        }
    }
    
    /// <summary>
    /// 检查音乐是否正在播放
    /// </summary>
    public bool IsPlaying()
    {
        return audioSource != null && audioSource.isPlaying && !isPaused;
    }
    
    /// <summary>
    /// 停止音乐
    /// </summary>
    public void StopMusic()
    {
        if (audioSource != null)
        {
            audioSource.Stop();
            currentBGM = null;
            pausedTime = 0f;
            isPaused = false;
            Debug.Log("MusicManager: 停止音乐");
        }
    }
    
    /// <summary>
    /// 检查是否有NPC在追逐状态
    /// </summary>
    public bool IsAnyNPCChasing()
    {
        NPCController[] npcs = FindObjectsOfType<NPCController>();
        foreach (NPCController npc in npcs)
        {
            if (npc != null && npc.GetCurrentState() == NPCController.NPCState.Chase)
            {
                return true;
            }
        }
        return false;
    }
    
    void Update()
    {
        // 持续更新当前播放音乐的播放位置（用于无缝切换）
        if (audioSource != null && audioSource.isPlaying && currentBGM != null && !isPaused)
        {
            musicPositions[currentBGM] = audioSource.time;
        }
        
        // 在游戏场景中，检测NPC追逐状态并切换音乐
        // 只有当正在播放游戏背景音乐或追逐音乐时才检测
        if ((currentBGM == gameBGM || currentBGM == chaseBGM) && audioSource != null && audioSource.isPlaying && !isPaused)
        {
            bool isChasing = IsAnyNPCChasing();
            if (isChasing && currentBGM != chaseBGM)
            {
                // 切换到追逐音乐
                PlayChaseBGM();
            }
            else if (!isChasing && currentBGM == chaseBGM)
            {
                // 切换回游戏背景音乐
                PlayGameBGM();
            }
        }
    }
}

