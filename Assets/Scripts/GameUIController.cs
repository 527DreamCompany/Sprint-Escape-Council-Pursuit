using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using FusionGame;

/// <summary>
/// 游戏UI控制器 - 管理游戏内UI显示
/// </summary>
public class GameUIController : MonoBehaviour
{
    [Header("UI引用")]
    public Text phoneCountText; // 手机数量文本
    public Image phoneImage; // 手机图片
    public Text coinText; // 金币文本
    public Image staminaFill; // 体力条填充
    public Transform progressBarContainer; // 进度条容器
    public Image progressBarFill; // 进度条填充
    public Text progressDistanceText; // 进度距离文本
    public Text difficultyText; // 难度文本
    
    [Header("节点设置")]
    public float distancePerNode = 400f; // 每个节点需要跑的距离（米）
    public int totalNodes = 4; // 总节点数
    
    [Header("音效设置")]
    [Tooltip("游戏胜利音效")]
    public AudioClip victorySound;
    [Tooltip("检查点解锁音效")]
    public AudioClip nodeUnlockSound;
    
    private CoinManager coinManager;
    private PlayerController playerController;
    private AudioSource audioSource;
    
    // 进度系统
    private float totalDistance = 0f; // 总跑步距离
    private float currentSegmentDistance = 0f; // 当前段已跑距离（0-400米）
    private int currentUnlockedNodes = 0; // 当前解锁的节点数
    private Vector3 lastPosition; // 上一帧的位置（用于计算距离）
    private bool[] nodeUnlocked; // 节点是否解锁
    private int nextNodeToUnlock = 0; // 下一个要解锁的节点索引
    private bool canProgress = true; // 是否可以继续进度（需要碰节点才能继续）
    
    // 难度系统
    private int gameDifficulty = 0; // 游戏难度（从0开始）
    private bool gameCompleted = false; // 游戏是否已完成
    
    // UI元素缓存
    private GameObject[] progressNodes;
    private Image[] nodeFills;
    private Image[] nodeBackgrounds;
    private Image[] progressLines;
    private Image[] segmentFills; // 每段进度条的填充
    
    void Start()
    {
        coinManager = CoinManager.Instance;
        playerController = FindObjectOfType<PlayerController>();
        
        // 确保有AudioSource组件
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }
        
        // 加载音效资源
        LoadAudioClips();
        
        // 播放游戏页面背景音乐
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.PlayGameBGM();
        }
        
        // 初始化节点数组
        nodeUnlocked = new bool[totalNodes];
        for (int i = 0; i < totalNodes; i++)
        {
            nodeUnlocked[i] = false;
        }
        
        // 初始化位置
        if (playerController != null)
        {
            lastPosition = playerController.transform.position;
        }
        
        // 初始化UI
        InitializeUI();
        
        // 加载难度
        LoadDifficulty();
        
        // 更新所有UI
        UpdateCoinDisplay();
        UpdatePhoneDisplay();
        UpdateStaminaBar();
        UpdateDifficultyDisplay();
        
        // 开始更新协程
        StartCoroutine(UpdateUI());
    }
    
    void InitializeUI()
    {
        // 查找进度条节点（新结构：ElementsContainer包含8个元素，交替排列：线段-圆圈-线段-圆圈...）
        if (progressBarContainer != null)
        {
            progressNodes = new GameObject[totalNodes];
            nodeFills = new Image[totalNodes];
            nodeBackgrounds = new Image[totalNodes];
            progressLines = new Image[totalNodes - 1];
            segmentFills = new Image[totalNodes]; // 每段进度条的填充
            
            // 查找距离文本（如果还没有设置）
            if (progressDistanceText == null)
            {
                Transform distanceText = progressBarContainer.Find("DistanceText");
                if (distanceText != null)
                {
                    progressDistanceText = distanceText.GetComponent<Text>();
                    Debug.Log("GameUIController: 找到距离文本");
                }
            }
            
            // 查找ElementsContainer（包含8个元素：线段-圆圈-线段-圆圈...）
            Transform elementsContainer = progressBarContainer.Find("ElementsContainer");
            if (elementsContainer != null)
            {
                for (int i = 0; i < totalNodes; i++)
                {
                    // 查找线段（Segment_X）
                    Transform segmentTransform = elementsContainer.Find($"Segment_{i}");
                    if (segmentTransform != null)
                    {
                        // 查找进度条填充（Segment_X -> ProgressBarContainer -> ProgressBackground -> ProgressFill）
                        Transform progressBarContainerTransform = segmentTransform.Find("ProgressBarContainer");
                        if (progressBarContainerTransform != null)
                        {
                            Transform progressBg = progressBarContainerTransform.Find("ProgressBackground");
                            if (progressBg != null)
                            {
                                Transform fillTransform = progressBg.Find("ProgressFill");
                                if (fillTransform != null)
                                {
                                    segmentFills[i] = fillTransform.GetComponent<Image>();
                                    Debug.Log($"GameUIController: 找到段 {i + 1} 的进度条填充");
                                }
                            }
                        }
                    }
                    
                    // 查找节点（Node_X）
                    Transform nodeContainerTransform = elementsContainer.Find($"Node_{i}");
                    if (nodeContainerTransform != null)
                    {
                        // 查找节点圆圈（Node_X -> NodeCircle）
                        Transform nodeCircleTransform = nodeContainerTransform.Find("NodeCircle");
                        if (nodeCircleTransform != null)
                        {
                            progressNodes[i] = nodeCircleTransform.gameObject;
                            
                            // 查找节点外圈（NodeCircle -> NodeOuter）作为背景
                            Transform outerTransform = nodeCircleTransform.Find("NodeOuter");
                            if (outerTransform != null)
                            {
                                nodeBackgrounds[i] = outerTransform.GetComponent<Image>();
                            }
                            
                            // 查找节点填充（NodeCircle -> NodeOuter -> NodeBackground -> NodeFill）
                            Transform fillNodeTransform = nodeCircleTransform.Find("NodeOuter/NodeBackground/NodeFill");
                            if (fillNodeTransform != null)
                            {
                                nodeFills[i] = fillNodeTransform.GetComponent<Image>();
                            }
                            
                            Debug.Log($"GameUIController: 找到节点 {i + 1}");
                        }
                    }
                }
            }
            else
            {
                Debug.LogWarning("GameUIController: 未找到ElementsContainer");
            }
        }
    }
    
    IEnumerator UpdateUI()
    {
        while (true)
        {
            UpdateCoinDisplay();
            UpdatePhoneDisplay();
            UpdateStaminaBar();
            UpdateProgress();
            UpdateDifficultyDisplay();
            
            yield return new WaitForSeconds(0.1f); // 每0.1秒更新一次
        }
    }
    
    /// <summary>
    /// 更新金币显示
    /// </summary>
    void UpdateCoinDisplay()
    {
        if (coinText != null && coinManager != null)
        {
            coinText.text = "金币: " + coinManager.GetCoins();
        }
    }
    
    /// <summary>
    /// 更新手机数量显示
    /// </summary>
    public void UpdatePhoneDisplay()
    {
        if (phoneCountText != null)
        {
            // 优先从PlayerPhoneSystem读取手机数量
            PlayerPhoneSystem phoneSystem = null;
            if (playerController != null)
            {
                phoneSystem = playerController.GetComponent<PlayerPhoneSystem>();
            }
            
            float phoneCount = 4.0f;
            if (phoneSystem != null)
            {
                phoneCount = phoneSystem.GetPhoneCount();
            }
            else
            {
                // 如果PlayerPhoneSystem不存在，从PlayerPrefs读取
                phoneCount = PlayerPrefs.GetFloat("ShopItem_3_Value", 4.0f);
                
                // 只确保不为负数，不强制设置为4（允许用户升级后的数量）
                if (phoneCount < 0f)
                {
                    phoneCount = 0f;
                }
                
                // 如果PlayerPrefs中没有保存过值（首次运行），才使用默认值4
                if (!PlayerPrefs.HasKey("ShopItem_3_Value"))
                {
                    phoneCount = 4.0f;
                    PlayerPrefs.SetFloat("ShopItem_3_Value", phoneCount);
                    PlayerPrefs.Save();
                }
            }
            
            phoneCountText.text = "×" + phoneCount.ToString("F0");
        }
    }
    
    /// <summary>
    /// 更新体力条
    /// </summary>
    void UpdateStaminaBar()
    {
        if (staminaFill == null)
        {
            // 尝试重新查找
            Transform staminaBar = GameObject.Find("GameUICanvas")?.transform.Find("StaminaBar");
            if (staminaBar != null)
            {
                Transform border = staminaBar.Find("Border");
                if (border != null)
                {
                    Transform background = border.Find("Background");
                    if (background != null)
                    {
                        Transform fill = background.Find("Fill");
                        if (fill != null)
                        {
                            staminaFill = fill.GetComponent<Image>();
                        }
                    }
                }
            }
            
            if (staminaFill == null)
            {
                return; // 如果还是找不到，直接返回
            }
        }
        
        if (playerController == null)
        {
            playerController = FindObjectOfType<PlayerController>();
            if (playerController == null)
            {
                return;
            }
        }
        
        float staminaPercent = playerController.GetStaminaPercentage();
        
        // 通过改变RectTransform的高度来实现柱子变短
        RectTransform fillRect = staminaFill.GetComponent<RectTransform>();
        if (fillRect != null)
        {
            // 设置anchorMax的Y值来控制高度（从底部开始）
            fillRect.anchorMax = new Vector2(1f, staminaPercent);
            fillRect.anchoredPosition = Vector2.zero; // 保持在底部
        }
        
        // 根据体力百分比改变颜色：绿色→黄色→红色
        if (staminaPercent > 0.5f)
        {
            // 绿色到黄色
            float t = (staminaPercent - 0.5f) / 0.5f;
            staminaFill.color = Color.Lerp(Color.yellow, Color.green, t);
        }
        else
        {
            // 黄色到红色
            float t = staminaPercent / 0.5f;
            staminaFill.color = Color.Lerp(Color.red, Color.yellow, t);
        }
    }
    
    /// <summary>
    /// 更新进度
    /// </summary>
    void UpdateProgress()
    {
        if (playerController == null) return;
        
        // 计算移动距离（总里程一直累加）
        Vector3 currentPosition = playerController.transform.position;
        float distance = Vector3.Distance(currentPosition, lastPosition);
        totalDistance += distance; // 总里程一直累加，不清空
        
        // 只有在可以继续进度时才累加当前段距离
        if (canProgress)
        {
            currentSegmentDistance += distance;
            
            // 检查是否达到400米（需要碰节点）
            if (currentSegmentDistance >= distancePerNode && nextNodeToUnlock < totalNodes)
            {
                // 达到400米，停止当前段进度，等待碰节点
                canProgress = false;
                currentSegmentDistance = distancePerNode; // 限制在400米
                HighlightNextNode(nextNodeToUnlock);
                Debug.Log($"已跑完400米，请前往节点 {nextNodeToUnlock + 1} 继续！总里程: {totalDistance:F1}m");
            }
        }
        
        lastPosition = currentPosition;
        
        // 更新进度条显示
        UpdateProgressBarDisplay();
    }
    
    /// <summary>
    /// 解锁节点（同一个检查点可以触发多次，每次代表一个阶段）
    /// </summary>
    public void UnlockNode(int nodeIndex)
    {
        // 检查是否还有未解锁的阶段
        if (nextNodeToUnlock >= totalNodes)
        {
            return;
        }
        
        // 检查是否已经跑够400米（大于等于即可）
        if (currentSegmentDistance < distancePerNode)
        {
            return;
        }
        
        // 解锁当前阶段（nextNodeToUnlock）- 必须按顺序解锁
        // 如果传入的nodeIndex不等于nextNodeToUnlock，说明碰错了检查点，但为了容错，我们还是解锁nextNodeToUnlock
        int stageToUnlock = nextNodeToUnlock;
        
        nodeUnlocked[stageToUnlock] = true;
        currentUnlockedNodes = stageToUnlock + 1;
        nextNodeToUnlock = stageToUnlock + 1; // 下一个阶段
        
        // 重置当前段距离为0，但总里程继续记录（不清空）
        float oldSegmentDistance = currentSegmentDistance;
        currentSegmentDistance = 0f;
        canProgress = true; // 允许继续进度
        
        Debug.Log($"阶段 {stageToUnlock + 1} 已解锁！当前段里程已清空（之前: {oldSegmentDistance:F1}m），总里程继续累加: {totalDistance:F1}m，下一个阶段: {nextNodeToUnlock}");
        
        // 更新UI
        if (stageToUnlock < nodeFills.Length && nodeFills[stageToUnlock] != null)
        {
            nodeFills[stageToUnlock].gameObject.SetActive(true);
            StartCoroutine(AnimateNodeUnlock(stageToUnlock));
        }
        
        if (stageToUnlock < nodeBackgrounds.Length && nodeBackgrounds[stageToUnlock] != null)
        {
            nodeBackgrounds[stageToUnlock].color = Color.green;
        }
        
        // 更新连接线（前一个阶段到当前阶段的线）
        if (stageToUnlock > 0 && stageToUnlock - 1 < progressLines.Length && progressLines[stageToUnlock - 1] != null)
        {
            progressLines[stageToUnlock - 1].color = Color.green;
        }
        
        // 立即更新进度条显示
        UpdateProgressBarDisplay();
        
        // 播放节点解锁音效
        if (audioSource != null && nodeUnlockSound != null)
        {
            audioSource.PlayOneShot(nodeUnlockSound);
        }
        else
        {
            Debug.LogWarning($"GameUIController: 无法播放节点解锁音效 - audioSource: {audioSource != null}, nodeUnlockSound: {nodeUnlockSound != null}");
        }
        
        Debug.Log($"阶段 {stageToUnlock + 1} 已解锁！可以继续跑步了！当前已完成 {currentUnlockedNodes}/{totalNodes} 个阶段");
        
        // 检查是否完成所有阶段
        if (currentUnlockedNodes >= totalNodes && !gameCompleted)
        {
            OnGameCompleted();
        }
    }
    
    /// <summary>
    /// 游戏完成时的处理
    /// </summary>
    void OnGameCompleted()
    {
        // 播放胜利音效
        if (audioSource != null && victorySound != null)
        {
            audioSource.PlayOneShot(victorySound);
            Debug.Log("GameUIController: 播放胜利音效");
        }
        else
        {
            Debug.LogWarning($"GameUIController: 无法播放胜利音效 - audioSource: {audioSource != null}, victorySound: {victorySound != null}");
        }
        
        gameCompleted = true;
        Debug.Log("游戏完成！增加难度和金币...");
        
        // 增加难度
        gameDifficulty++;
        SaveDifficulty();
        
        // 根据剩余手机数量计算金币（一部手机=10金币）
        int phoneCount = 0;
        PlayerPhoneSystem phoneSystem = FindObjectOfType<PlayerPhoneSystem>();
        if (phoneSystem != null)
        {
            phoneCount = Mathf.RoundToInt(phoneSystem.GetPhoneCount());
        }
        else
        {
            // 备用：从PlayerPrefs读取
            phoneCount = Mathf.RoundToInt(PlayerPrefs.GetFloat("ShopItem_3_Value", 4.0f));
        }
        
        int coinsToAdd = phoneCount * 10; // 一部手机=10金币
        
        // 增加金币
        if (coinManager != null)
        {
            coinManager.AddCoins(coinsToAdd);
        }
        
        // 通知NPCManager游戏已完成
        NPCManager npcManager = FindObjectOfType<NPCManager>();
        if (npcManager != null)
        {
            npcManager.OnGameCompleted();
        }
        
        Debug.Log($"游戏完成！当前难度: {gameDifficulty}, 剩余手机: {phoneCount}, 金币已增加: {coinsToAdd}");
        
        // 如果是联机模式，发送胜利消息给另一方
        NetworkGameStateManager stateManager = NetworkGameStateManager.Instance;
        if (stateManager != null)
        {
            Debug.Log("GameUIController: 发送胜利消息给另一方");
            stateManager.SendVictory();
        }
        
        // 暂停游戏
        Time.timeScale = 0f;
        
        // 显示游戏完成结算页面
        GameVictoryUIController victoryUI = FindObjectOfType<GameVictoryUIController>();
        if (victoryUI != null)
        {
            victoryUI.ShowVictory(phoneCount, coinsToAdd);
        }
        else
        {
            Debug.LogWarning("GameVictoryUIController未找到！无法显示游戏完成结算页面。");
            // 如果找不到UI，恢复时间
            Time.timeScale = 1f;
        }
    }
    
    /// <summary>
    /// 更新难度显示
    /// </summary>
    void UpdateDifficultyDisplay()
    {
        if (difficultyText != null)
        {
            difficultyText.text = "难度: " + gameDifficulty;
        }
    }
    
    /// <summary>
    /// 加载难度
    /// </summary>
    void LoadDifficulty()
    {
        // 如果已登录，从数据库加载
        if (UserDataManager.Instance != null && UserDataManager.Instance.IsLoggedIn())
        {
            int userId = UserDataManager.Instance.GetCurrentUserId();
            if (userId > 0 && DatabaseManager.Instance != null)
            {
                DatabaseManager.GameDataResult gameData = DatabaseManager.Instance.LoadGameData(userId);
                gameDifficulty = gameData.difficulty;
                Debug.Log($"GameUIController: 从数据库加载难度: {gameDifficulty}");
                return;
            }
        }
        
        // 未登录时使用PlayerPrefs（兼容）
        gameDifficulty = PlayerPrefs.GetInt("GameDifficulty", 0);
        Debug.Log($"GameUIController: 从PlayerPrefs加载难度: {gameDifficulty}");
    }
    
    /// <summary>
    /// 保存难度
    /// </summary>
    void SaveDifficulty()
    {
        // 如果已登录，保存到数据库
        if (UserDataManager.Instance != null && UserDataManager.Instance.IsLoggedIn())
        {
            int userId = UserDataManager.Instance.GetCurrentUserId();
            if (userId > 0 && DatabaseManager.Instance != null)
            {
                // 加载当前游戏数据
                DatabaseManager.GameDataResult gameData = DatabaseManager.Instance.LoadGameData(userId);
                // 更新难度
                gameData.difficulty = gameDifficulty;
                // 保存到数据库
                DatabaseManager.Instance.SaveGameData(userId, gameData.coins, gameData.difficulty, gameData.shopItems);
                Debug.Log($"GameUIController: 保存难度到数据库: {gameDifficulty}");
                return;
            }
        }
        
        // 未登录时使用PlayerPrefs（兼容）
        PlayerPrefs.SetInt("GameDifficulty", gameDifficulty);
        PlayerPrefs.Save();
        Debug.Log($"GameUIController: 保存难度到PlayerPrefs: {gameDifficulty}");
    }
    
    /// <summary>
    /// 获取当前难度
    /// </summary>
    public int GetDifficulty()
    {
        return gameDifficulty;
    }
    
    /// <summary>
    /// 获取当前圈数（0-3，对应第一圈到第四圈）
    /// </summary>
    public int GetCurrentLap()
    {
        return currentUnlockedNodes; // 0=第一圈，1=第二圈，2=第三圈，3=第四圈
    }
    
    /// <summary>
    /// 游戏是否已完成
    /// </summary>
    public bool IsGameCompleted()
    {
        return gameCompleted;
    }
    
    /// <summary>
    /// 高亮下一个节点（提示玩家去节点）
    /// </summary>
    void HighlightNextNode(int nodeIndex)
    {
        if (nodeIndex < 0 || nodeIndex >= totalNodes) return;
        
        // 闪烁提示效果
        if (progressNodes[nodeIndex] != null)
        {
            StartCoroutine(HighlightNodeAnimation(nodeIndex));
        }
    }
    
    /// <summary>
    /// 节点高亮动画
    /// </summary>
    IEnumerator HighlightNodeAnimation(int nodeIndex)
    {
        if (nodeBackgrounds[nodeIndex] == null) yield break;
        
        Color originalColor = nodeBackgrounds[nodeIndex].color;
        
        // 闪烁黄色提示
        for (int i = 0; i < 5; i++)
        {
            nodeBackgrounds[nodeIndex].color = Color.yellow;
            yield return new WaitForSeconds(0.2f);
            nodeBackgrounds[nodeIndex].color = originalColor;
            yield return new WaitForSeconds(0.2f);
        }
    }
    
    /// <summary>
    /// 节点解锁动画
    /// </summary>
    IEnumerator AnimateNodeUnlock(int nodeIndex)
    {
        if (nodeFills[nodeIndex] == null) yield break;
        
        // 闪烁效果
        for (int i = 0; i < 3; i++)
        {
            nodeFills[nodeIndex].color = Color.white;
            yield return new WaitForSeconds(0.1f);
            nodeFills[nodeIndex].color = Color.green;
            yield return new WaitForSeconds(0.1f);
        }
    }
    
    /// <summary>
    /// 更新进度条显示
    /// </summary>
    void UpdateProgressBarDisplay()
    {
        // 更新4段进度条
        // 逻辑：已完成的段全绿，当前段根据进度填充（左绿右红），未开始的段全红
        for (int i = 0; i < totalNodes; i++)
        {
            if (i < segmentFills.Length && segmentFills[i] != null)
            {
                if (i < nextNodeToUnlock)
                {
                    // 已完成的段：全绿（宽度100%）
                    RectTransform fillRect = segmentFills[i].GetComponent<RectTransform>();
                    if (fillRect != null)
                    {
                        RectTransform bgRect = fillRect.parent.GetComponent<RectTransform>();
                        if (bgRect != null)
                        {
                            float bgWidth = bgRect.rect.width;
                            fillRect.sizeDelta = new Vector2(bgWidth, 0);
                            fillRect.anchorMax = new Vector2(0f, 1f);
                        }
                    }
                    segmentFills[i].color = new Color(0.2f, 0.9f, 0.2f, 1f); // 绿色
                }
                else if (i == nextNodeToUnlock)
                {
                    // 当前段：根据进度填充（每走1米 = 1/400）
                    // 例如：200米 = 50%填充（左绿右红），400米 = 100%填充（全绿）
                    float segmentProgress = Mathf.Clamp01(currentSegmentDistance / distancePerNode);
                    
                    // 通过改变RectTransform的宽度来实现填充效果
                    RectTransform fillRect = segmentFills[i].GetComponent<RectTransform>();
                    if (fillRect != null)
                    {
                        // 获取背景的宽度
                        RectTransform bgRect = fillRect.parent.GetComponent<RectTransform>();
                        if (bgRect != null)
                        {
                            float bgWidth = bgRect.rect.width;
                            // 设置填充的宽度
                            fillRect.sizeDelta = new Vector2(bgWidth * segmentProgress, 0);
                            fillRect.anchorMax = new Vector2(0f, 1f); // 保持左边对齐
                        }
                    }
                    
                    // 进度条颜色：绿色从左往右填充
                    segmentFills[i].color = new Color(0.2f, 0.9f, 0.2f, 1f); // 绿色
                }
                else
                {
                    // 未开始的段：全红（宽度0，显示红色背景）
                    RectTransform fillRect = segmentFills[i].GetComponent<RectTransform>();
                    if (fillRect != null)
                    {
                        fillRect.sizeDelta = new Vector2(0, 0);
                        fillRect.anchorMax = new Vector2(0f, 1f);
                    }
                }
            }
        }
        
        // 更新距离文本（总里程一直记录，当前段里程显示）
        if (progressDistanceText != null)
        {
            progressDistanceText.text = $"里程: {totalDistance:F0}m / {currentSegmentDistance:F0}m";
        }
        
        // 更新节点显示（圆圈）
        // 圆圈按顺序变绿：通过第一个检查点，第一个圆圈变绿；通过第二个检查点，第二个圆圈变绿...
        for (int i = 0; i < totalNodes; i++)
        {
            if (i < nodeBackgrounds.Length && nodeBackgrounds[i] != null)
            {
                // 如果节点已解锁，显示绿色；否则显示红色
                nodeBackgrounds[i].color = nodeUnlocked[i] ? Color.green : Color.red;
            }
            
            if (i < nodeFills.Length && nodeFills[i] != null)
            {
                // 节点填充：已解锁显示，未解锁隐藏
                nodeFills[i].gameObject.SetActive(nodeUnlocked[i]);
            }
        }
        
        // 更新连接线（连接节点之间的线段）
        // 连接线[i]连接节点[i]和节点[i+1]
        // 如果节点[i+1]已解锁，说明这段路已走完，连接线变绿
        for (int i = 0; i < progressLines.Length; i++)
        {
            if (i < progressLines.Length && progressLines[i] != null)
            {
                // 如果下一个节点已解锁，说明这段路已走完，连接线变绿
                if (i + 1 < nodeUnlocked.Length && nodeUnlocked[i + 1])
                {
                    progressLines[i].color = new Color(0.2f, 0.9f, 0.2f, 0.8f); // 绿色
                }
                else
                {
                    progressLines[i].color = new Color(0.5f, 0.1f, 0.1f, 0.6f); // 半透明红色
                }
            }
        }
        
        // 更新节点外圈颜色
        for (int i = 0; i < totalNodes; i++)
        {
            if (progressNodes[i] != null)
            {
                Transform nodeOuter = progressNodes[i].transform.Find("NodeOuter");
                if (nodeOuter != null)
                {
                    Image outerImg = nodeOuter.GetComponent<Image>();
                    if (outerImg != null)
                    {
                        outerImg.color = nodeUnlocked[i] ? new Color(0.2f, 0.9f, 0.2f, 1f) : new Color(0.8f, 0.2f, 0.2f, 1f);
                    }
                }
            }
        }
    }
    
    /// <summary>
    /// 检测节点碰撞（由节点对象调用）
    /// </summary>
    public void OnNodeTriggered(int nodeIndex)
    {
        if (nodeIndex >= 0 && nodeIndex < totalNodes)
        {
            // 调用UnlockNode，它会检查里程和顺序
            UnlockNode(nodeIndex);
        }
        else
        {
            Debug.LogError($"GameUIController: 节点索引无效！nodeIndex={nodeIndex}, totalNodes={totalNodes}");
        }
    }
    
    /// <summary>
    /// 获取当前进度
    /// </summary>
    public float GetProgress()
    {
        return totalDistance;
    }
    
    /// <summary>
    /// 获取解锁的节点数
    /// </summary>
    public int GetUnlockedNodes()
    {
        return currentUnlockedNodes;
    }
    
    /// <summary>
    /// 检查音频资源是否已设置（打包后必须通过Inspector设置）
    /// </summary>
    void LoadAudioClips()
    {
        // 检查音频文件是否已设置，如果未设置则输出警告
        if (victorySound == null)
        {
            Debug.LogWarning("GameUIController: victorySound 未设置！请在Inspector中为GameUIController组件分配音频文件。");
        }
        if (nodeUnlockSound == null)
        {
            Debug.LogWarning("GameUIController: nodeUnlockSound 未设置！请在Inspector中为GameUIController组件分配音频文件。");
        }
    }
}

