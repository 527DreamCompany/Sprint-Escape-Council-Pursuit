using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 商店控制器 - 管理商店页面的UI和逻辑
/// </summary>
public class ShopController : MonoBehaviour
{
    [Header("UI引用")]
    public Text coinText; // 金币显示文本
    public Button backButton; // 返回按钮
    public Transform shopItemsContainer; // 商店物品容器
    
    [Header("场景设置")]
    public string menuSceneName = "start"; // 开始菜单场景名称
    
    [Header("音效设置")]
    [Tooltip("商店加点音效")]
    public AudioClip upgradeSound;
    [Tooltip("页面按钮音效（返回等）")]
    public AudioClip buttonClickSound;
    [Tooltip("切换页面音效")]
    public AudioClip pageSwitchSound;
    
    [Header("商店物品设置")]
    public GameObject shopItemPrefab; // 商店物品预制体（如果使用预制体）
    public List<ShopItem> shopItems = new List<ShopItem>(); // 商店物品列表
    
    [Header("打赏设置")]
    public GameObject dashangImage; // 打赏图片对象（可在Inspector中直接拖拽）
    
    [Header("广告设置")]
    public VideoClip adVideoClip; // 广告视频文件（可在Inspector中设置，优先使用）
    public string adVideoPath = "Assets/Olympic_Stadium/c45bc849aab6446efb2a98c4b86e3296_raw.mp4"; // 广告视频文件路径（备用）
    public RawImage videoDisplayImage; // 视频显示用的RawImage（可在Inspector中设置）
    public GameObject videoPanel; // 视频播放面板（可在Inspector中设置）
    
    private CoinManager coinManager;
    private List<GameObject> shopItemObjects = new List<GameObject>();
    private Color originalCoinTextColor; // 保存原始金币文字颜色
    private Coroutine coinFlashCoroutine; // 闪烁协程引用
    private AudioSource audioSource;
    private GameObject dashangObj; // 打赏图片对象缓存
    private VideoPlayer videoPlayer; // 视频播放器
    private GameObject videoPlayerObj; // 视频播放器对象
    private bool isVideoPlaying = false; // 视频是否正在播放
    private bool videoRewardGiven = false; // 是否已给奖励
    
    void Awake()
    {
        // 在Awake中修复金币文本锚点，确保在Canvas布局更新前设置
        FixCoinTextAnchor();
    }
    
    void Start()
    {
        coinManager = CoinManager.Instance;
        
        // 确保有AudioSource组件
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }
        
        // 加载音效资源
        LoadAudioClips();
        
        // 播放商店页面背景音乐
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.PlayShopBGM();
        }
        
        // 保存原始金币文字颜色
        if (coinText != null)
        {
            originalCoinTextColor = coinText.color;
        }
        
        // 再次确保锚点正确（在Start中再次修复，以防Canvas布局更新）
        FixCoinTextAnchor();
        
        // 初始化按钮事件
        if (backButton != null)
        {
            backButton.onClick.AddListener(OnBackButtonClicked);
        }
        
        // 如果物品列表为空，初始化默认的10个（但UI应该在编辑器中已经创建好了）
        if (shopItems.Count == 0)
        {
            InitializeDefaultShopItems();
            // 如果UI容器存在但物品为空，创建UI
            if (shopItemsContainer != null && shopItemsContainer.childCount == 0)
            {
                CreateShopItemsUI();
            }
        }
        else
        {
            // 如果shopItems列表不为空，加载保存的数据
            LoadShopItems();
        }
        
        // 确保shopItems列表数量与UI容器子对象数量匹配（UI已经在编辑器中创建好了）
        if (shopItemsContainer != null && shopItemsContainer.childCount > 0)
        {
            int uiCount = shopItemsContainer.childCount;
            // 如果shopItems数量少于UI数量，补充默认物品
            while (shopItems.Count < uiCount)
            {
                shopItems.Add(new ShopItem("物品" + (shopItems.Count + 1), 1.0f, 0.2f, 1));
            }
            // 如果shopItems数量多于UI数量，截断（理论上不应该发生）
            if (shopItems.Count > uiCount)
            {
                shopItems.RemoveRange(uiCount, shopItems.Count - uiCount);
            }
            // 加载保存的数据（覆盖默认值）
            LoadShopItems();
        }
        
        // 更新UI显示（确保UI显示的是最新的数据）
        UpdateShopItemsUI();
        
        // 无论物品列表是否为空，都要绑定按钮事件（UI已经在编辑器中创建好了）
        BindShopItemButtons();
        
        // 更新金币显示
        UpdateCoinDisplay();
        
        // 初始化查找dashang对象
        InitializeDashangObject();
    }
    
    /// <summary>
    /// 初始化查找dashang对象
    /// </summary>
    void InitializeDashangObject()
    {
        // 优先使用Inspector中设置的引用
        if (dashangImage != null)
        {
            dashangObj = dashangImage;
            Debug.Log("打赏：在Start中使用Inspector中设置的dashangImage引用");
        }
        else
        {
            // 尝试通过名称查找
            dashangObj = GameObject.Find("dashang");
            if (dashangObj == null)
            {
                // 尝试在Canvas下查找
                Canvas canvas = FindObjectOfType<Canvas>();
                if (canvas != null)
                {
                    Transform dashangTransform = canvas.transform.Find("dashang");
                    if (dashangTransform != null)
                    {
                        dashangObj = dashangTransform.gameObject;
                        Debug.Log("打赏：在Start中在Canvas下找到dashang对象");
                    }
                }
            }
            else
            {
                Debug.Log("打赏：在Start中通过GameObject.Find找到dashang对象");
            }
        }
        
        if (dashangObj == null)
        {
            Debug.LogWarning("打赏：在Start中未找到dashang对象！请确保场景中有名为'dashang'的GameObject，或在Inspector中设置dashangImage引用");
        }
        else
        {
            Debug.Log($"打赏：在Start中找到dashang对象，当前状态：{(dashangObj.activeSelf ? "激活" : "未激活")}");
        }
        
        // 初始化视频播放器
        InitializeVideoPlayer();
    }
    
    /// <summary>
    /// 初始化视频播放器
    /// </summary>
    void InitializeVideoPlayer()
    {
        // 如果videoPanel存在，确保它初始是隐藏的
        if (videoPanel != null)
        {
            videoPanel.SetActive(false);
        }
        
        // 如果没有设置videoDisplayImage，尝试查找或创建
        if (videoDisplayImage == null)
        {
            if (videoPanel != null)
            {
                videoDisplayImage = videoPanel.GetComponentInChildren<RawImage>();
            }
        }
        
        // 如果没有RawImage，创建一个
        if (videoDisplayImage == null && videoPanel != null)
        {
            GameObject rawImageObj = new GameObject("VideoRawImage");
            rawImageObj.transform.SetParent(videoPanel.transform, false);
            videoDisplayImage = rawImageObj.AddComponent<RawImage>();
            RectTransform rect = videoDisplayImage.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            Debug.Log("广告：已创建VideoRawImage");
        }
    }
    
    /// <summary>
    /// 播放广告视频
    /// </summary>
    void PlayAdVideo()
    {
        // 检查视频源
        bool hasVideoSource = (adVideoClip != null) || !string.IsNullOrEmpty(adVideoPath);
        if (!hasVideoSource)
        {
            Debug.LogError("广告：未设置视频源！请在Inspector中设置adVideoClip或adVideoPath");
            return;
        }
        
        // 如果没有videoPanel，创建一个
        if (videoPanel == null)
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("广告：未找到Canvas！");
                return;
            }
            
            // 创建视频面板
            GameObject panelObj = new GameObject("VideoPanel");
            panelObj.transform.SetParent(canvas.transform, false);
            videoPanel = panelObj;
            
            // 添加Image组件作为背景（全屏黑色半透明）
            Image panelImage = panelObj.AddComponent<Image>();
            panelImage.color = new Color(0, 0, 0, 0.8f);
            RectTransform panelRect = panelObj.GetComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.sizeDelta = Vector2.zero;
            panelRect.anchoredPosition = Vector2.zero;
            
            // 创建RawImage用于显示视频
            GameObject rawImageObj = new GameObject("VideoRawImage");
            rawImageObj.transform.SetParent(panelObj.transform, false);
            videoDisplayImage = rawImageObj.AddComponent<RawImage>();
            RectTransform rawImageRect = rawImageObj.GetComponent<RectTransform>();
            rawImageRect.anchorMin = new Vector2(0.1f, 0.1f);
            rawImageRect.anchorMax = new Vector2(0.9f, 0.9f);
            rawImageRect.sizeDelta = Vector2.zero;
            rawImageRect.anchoredPosition = Vector2.zero;
            
            Debug.Log("广告：已创建VideoPanel和VideoRawImage");
        }
        
        // 创建或重新配置VideoPlayer
        if (videoPlayer == null)
        {
            videoPlayerObj = new GameObject("VideoPlayer");
            videoPlayerObj.transform.SetParent(videoPanel.transform, false);
            videoPlayer = videoPlayerObj.AddComponent<VideoPlayer>();
            
            // 设置渲染目标为RawImage
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            RenderTexture renderTexture = new RenderTexture(1920, 1080, 0);
            videoPlayer.targetTexture = renderTexture;
            if (videoDisplayImage != null)
            {
                videoDisplayImage.texture = renderTexture;
            }
            
            // 设置播放属性
            videoPlayer.playOnAwake = false;
            videoPlayer.isLooping = false;
            
            // 监听播放完成事件
            videoPlayer.loopPointReached += OnVideoFinished;
            
            Debug.Log("广告：已创建VideoPlayer");
        }
        
        // 设置视频源
        if (adVideoClip != null)
        {
            videoPlayer.source = VideoSource.VideoClip;
            videoPlayer.clip = adVideoClip;
            Debug.Log("广告：使用VideoClip作为视频源");
        }
        else if (!string.IsNullOrEmpty(adVideoPath))
        {
            videoPlayer.source = VideoSource.Url;
            string fullPath = "";
            
            // 处理路径
            if (adVideoPath.StartsWith("Assets/"))
            {
                // 如果是Assets路径，尝试转换为StreamingAssets路径
                string streamingPath = adVideoPath.Replace("Assets/", "");
                fullPath = System.IO.Path.Combine(Application.streamingAssetsPath, streamingPath);
                
                // 如果StreamingAssets中不存在，尝试使用Assets路径（仅编辑器）
                if (!System.IO.File.Exists(fullPath) && Application.isEditor)
                {
                    fullPath = System.IO.Path.Combine(Application.dataPath, streamingPath);
                }
            }
            else
            {
                // 直接使用提供的路径
                fullPath = adVideoPath;
            }
            
            // 转换为URL格式
            if (Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor)
            {
                fullPath = "file:///" + fullPath.Replace("\\", "/");
            }
            else
            {
                fullPath = "file://" + fullPath;
            }
            
            videoPlayer.url = fullPath;
            Debug.Log($"广告：使用文件路径作为视频源: {fullPath}");
        }
        
        // 显示视频面板
        videoPanel.SetActive(true);
        isVideoPlaying = true;
        videoRewardGiven = false;
        
        // 播放视频
        videoPlayer.Play();
        Debug.Log("广告：开始播放广告视频");
    }
    
    /// <summary>
    /// 停止广告视频
    /// </summary>
    void StopAdVideo()
    {
        if (videoPlayer != null && videoPlayer.isPlaying)
        {
            videoPlayer.Stop();
        }
        
        if (videoPanel != null)
        {
            videoPanel.SetActive(false);
        }
        
        isVideoPlaying = false;
        Debug.Log("广告：已停止播放广告视频");
    }
    
    /// <summary>
    /// 视频播放完成回调
    /// </summary>
    void OnVideoFinished(VideoPlayer vp = null)
    {
        if (videoRewardGiven)
        {
            return; // 已经给过奖励了
        }
        
        // 给5金币
        if (coinManager != null)
        {
            coinManager.AddCoins(5);
            UpdateCoinDisplay();
            Debug.Log("广告：视频播放完成，已添加5金币！");
        }
        
        videoRewardGiven = true;
        
        // 延迟关闭视频（给用户看到奖励提示的时间）
        StartCoroutine(CloseVideoAfterDelay(1f));
    }
    
    /// <summary>
    /// 延迟关闭视频
    /// </summary>
    IEnumerator CloseVideoAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        StopAdVideo();
    }
    
    /// <summary>
    /// 初始化默认商店物品（10个）
    /// </summary>
    void InitializeDefaultShopItems()
    {
        shopItems.Clear();
        
        // 创建10个默认商店物品，名称可以后续修改
        shopItems.Add(new ShopItem("速度", 1.0f, 0.2f, 1)); // 第一个：速度倍数
        shopItems.Add(new ShopItem("耐力", 1.0f, 0.2f, 1)); // 第二个：耐力，1点=100体力值
        shopItems.Add(new ShopItem("回复速度", 1.0f, 0.2f, 1)); // 第三个：回复速度，1点=每秒回复10体力值
        shopItems.Add(new ShopItem("手机数量", 4.0f, 1.0f, 1)); // 第四个：手机数量，初始4个
        shopItems.Add(new ShopItem("跳跃高度", 1.0f, 0.2f, 1)); // 第五个：跳跃高度倍数
        shopItems.Add(new ShopItem("防御力", 5.0f, 1.0f, 1));
        shopItems.Add(new ShopItem("敏捷", 1.0f, 0.15f, 1));
        shopItems.Add(new ShopItem("幸运", 1.0f, 0.1f, 1));
        shopItems.Add(new ShopItem("经验值", 1.0f, 0.25f, 1));
        shopItems.Add(new ShopItem("测试金币", 0f, 0f, 0)); // 第十个：测试用，点击加100金币
        
        // 加载保存的值
        LoadShopItems();
    }
    
    /// <summary>
    /// 创建商店物品UI
    /// </summary>
    void CreateShopItemsUI()
    {
        if (shopItemsContainer == null)
        {
            Debug.LogError("商店物品容器未设置！");
            return;
        }
        
        // 清除现有的物品
        foreach (GameObject obj in shopItemObjects)
        {
            if (obj != null)
            {
                DestroyImmediate(obj);
            }
        }
        shopItemObjects.Clear();
        
        // 确保有10个物品
        while (shopItems.Count < 10)
        {
            shopItems.Add(new ShopItem("物品" + (shopItems.Count + 1), 1.0f, 0.2f, 1));
        }
        
        // 为每个商店物品创建UI
        for (int i = 0; i < shopItems.Count; i++)
        {
            GameObject itemObj = CreateShopItemUI(shopItems[i], i);
            if (itemObj != null)
            {
                shopItemObjects.Add(itemObj);
            }
        }
    }
    
    /// <summary>
    /// 创建单个商店物品UI
    /// </summary>
    GameObject CreateShopItemUI(ShopItem item, int index)
    {
        if (shopItemsContainer == null)
        {
            Debug.LogError("shopItemsContainer is null!");
            return null;
        }
        
        // 创建物品容器
        GameObject itemContainer = new GameObject("ShopItem_" + index);
        itemContainer.transform.SetParent(shopItemsContainer, false);
        
        RectTransform containerRect = itemContainer.AddComponent<RectTransform>();
        containerRect.sizeDelta = new Vector2(800, 60);
        containerRect.anchoredPosition = new Vector2(0, -index * 70); // 垂直排列，间距70
        
        // 创建名称文本
        GameObject nameObj = CreateText(itemContainer.transform, "NameText", item.itemName, 24);
        if (nameObj != null)
        {
            RectTransform nameRect = nameObj.GetComponent<RectTransform>();
            if (nameRect != null)
            {
                nameRect.anchorMin = new Vector2(0, 0.5f);
                nameRect.anchorMax = new Vector2(0, 0.5f);
                nameRect.sizeDelta = new Vector2(200, 40);
                nameRect.anchoredPosition = new Vector2(100, 0);
            }
            Text nameText = nameObj.GetComponent<Text>();
            if (nameText != null)
            {
                nameText.alignment = TextAnchor.MiddleLeft;
                nameText.fontStyle = FontStyle.Bold;
            }
        }
        
        // 创建当前值文本
        GameObject valueObj = CreateText(itemContainer.transform, "ValueText", item.currentValue.ToString("F1"), 24);
        Text valueText = null;
        if (valueObj != null)
        {
            RectTransform valueRect = valueObj.GetComponent<RectTransform>();
            if (valueRect != null)
            {
                valueRect.anchorMin = new Vector2(0.4f, 0.5f);
                valueRect.anchorMax = new Vector2(0.4f, 0.5f);
                valueRect.sizeDelta = new Vector2(150, 40);
                valueRect.anchoredPosition = new Vector2(75, 0);
            }
            valueText = valueObj.GetComponent<Text>();
            if (valueText != null)
            {
                valueText.alignment = TextAnchor.MiddleCenter;
                valueText.color = new Color(0.2f, 0.8f, 0.2f); // 绿色
            }
        }
        
        // 创建升级按钮
        // 物品6（索引5）显示"谢谢"，物品7（索引6）显示"广告"，其他显示增量值
        string buttonText;
        if (index == 5)
        {
            buttonText = "谢谢";
        }
        else if (index == 6)
        {
            buttonText = "广告";
        }
        else
        {
            buttonText = "+" + item.incrementValue.ToString("F1");
        }
        GameObject buttonObj = CreateUpgradeButton(itemContainer.transform, buttonText, item, valueText);
        if (buttonObj != null)
        {
            RectTransform buttonRect = buttonObj.GetComponent<RectTransform>();
            if (buttonRect != null)
            {
                buttonRect.anchorMin = new Vector2(0.7f, 0.5f);
                buttonRect.anchorMax = new Vector2(0.7f, 0.5f);
                buttonRect.sizeDelta = new Vector2(120, 50);
                buttonRect.anchoredPosition = new Vector2(60, 0);
            }
        }
        
        return itemContainer;
    }
    
    /// <summary>
    /// 创建文本对象
    /// </summary>
    GameObject CreateText(Transform parent, string name, string text, int fontSize)
    {
        if (parent == null)
        {
            Debug.LogError("CreateText: parent is null!");
            return null;
        }
        
        // 使用Unity的DefaultControls创建Text
        DefaultControls.Resources resources = new DefaultControls.Resources();
        GameObject textObj = DefaultControls.CreateText(resources);
        textObj.name = name;
        textObj.transform.SetParent(parent, false);
        
        Text textComponent = textObj.GetComponent<Text>();
        if (textComponent != null)
        {
            textComponent.text = text;
            textComponent.fontSize = fontSize;
            textComponent.color = Color.white;
        }
        
        RectTransform rect = textObj.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.sizeDelta = new Vector2(200, 40);
        }
        
        return textObj;
    }
    
    /// <summary>
    /// 创建升级按钮
    /// </summary>
    GameObject CreateUpgradeButton(Transform parent, string buttonText, ShopItem item, Text valueText)
    {
        // 使用Unity的DefaultControls创建按钮
        UnityEngine.UI.DefaultControls.Resources resources = new UnityEngine.UI.DefaultControls.Resources();
        GameObject buttonObj = UnityEngine.UI.DefaultControls.CreateButton(resources);
        buttonObj.name = "UpgradeButton";
        buttonObj.transform.SetParent(parent, false);
        
        // 设置按钮颜色
        Image image = buttonObj.GetComponent<Image>();
        if (image != null)
        {
            image.color = new Color(0.2f, 0.6f, 0.9f); // 蓝色
        }
        
        Button button = buttonObj.GetComponent<Button>();
        if (button != null)
        {
            // 设置按钮颜色过渡
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.2f, 0.6f, 0.9f);
            colors.highlightedColor = new Color(0.3f, 0.7f, 1f);
            colors.pressedColor = new Color(0.1f, 0.5f, 0.8f);
            button.colors = colors;
        }
        
        // 设置按钮文本
        Transform textTransform = buttonObj.transform.Find("Text");
        if (textTransform != null)
        {
            Text textComponent = textTransform.GetComponent<Text>();
            if (textComponent != null)
            {
                textComponent.text = buttonText;
                textComponent.fontSize = 20;
                textComponent.alignment = TextAnchor.MiddleCenter;
                textComponent.fontStyle = FontStyle.Bold;
                textComponent.color = Color.white;
            }
        }
        
        // 添加点击事件
        button.onClick.AddListener(() => OnUpgradeButtonClicked(item, valueText));
        
        return buttonObj;
    }
    
    /// <summary>
    /// 升级按钮点击事件
    /// </summary>
    void OnUpgradeButtonClicked(ShopItem item, Text valueText)
    {
        if (item == null)
        {
            Debug.LogError("ShopItem为null！");
            return;
        }
        
        if (valueText == null)
        {
            Debug.LogError($"ValueText为null！物品名称: {item.itemName}");
            return;
        }
        
        if (coinManager == null)
        {
            Debug.LogError("CoinManager为null！");
            return;
        }
        
        // 检查物品索引
        int itemIndex = shopItems.IndexOf(item);
        
        // 检查是否是物品7（广告功能，索引6）
        if (itemIndex == 6) // 第七个物品（索引6）
        {
            // 播放广告视频
            PlayAdVideo();
            return;
        }
        
        // 检查是否是物品6（打赏功能，索引5）
        if (itemIndex == 5) // 第六个物品（索引5）
        {
            // 查找并显示打赏图片
            // 优先使用Inspector中设置的引用
            if (dashangObj == null)
            {
                if (dashangImage != null)
                {
                    dashangObj = dashangImage;
                    Debug.Log("打赏：使用Inspector中设置的dashangImage引用");
                }
                else
                {
                    // 尝试通过名称查找
                    dashangObj = GameObject.Find("dashang");
                    if (dashangObj == null)
                    {
                        // 尝试在Canvas下查找
                        Canvas canvas = FindObjectOfType<Canvas>();
                        if (canvas != null)
                        {
                            Transform dashangTransform = canvas.transform.Find("dashang");
                            if (dashangTransform != null)
                            {
                                dashangObj = dashangTransform.gameObject;
                                Debug.Log("打赏：在Canvas下找到dashang对象");
                            }
                        }
                    }
                    else
                    {
                        Debug.Log("打赏：通过GameObject.Find找到dashang对象");
                    }
                }
            }
            
            if (dashangObj != null)
            {
                // 显示图片
                dashangObj.SetActive(true);
                Debug.Log("打赏：已显示打赏图片");
            }
            else
            {
                Debug.LogError("打赏：未找到dashang对象！请确保场景中有名为'dashang'的GameObject，或在Inspector中设置dashangImage引用");
            }
            
            // 加一金币
            coinManager.AddCoins(1);
            UpdateCoinDisplay();
            Debug.Log("打赏：已添加1金币！");
            
            // 播放加点音效
            if (audioSource != null && upgradeSound != null)
            {
                audioSource.PlayOneShot(upgradeSound);
            }
            
            return;
        }
        
        // 检查是否是第十个物品（测试金币）
        if (itemIndex == 9) // 第十个物品（索引9）
        {
            // 直接加100金币，不需要消耗金币
            coinManager.AddCoins(100);
            UpdateCoinDisplay();
            Debug.Log("测试：已添加100金币！");
            return;
        }
        
        // 检查金币是否足够
        if (coinManager.SpendCoins(item.costPerUpgrade))
        {
            // 播放加点音效
            if (audioSource != null && upgradeSound != null)
            {
                audioSource.PlayOneShot(upgradeSound);
                Debug.Log("ShopController: 播放加点音效");
            }
            else
            {
                Debug.LogWarning($"ShopController: 无法播放加点音效 - audioSource: {audioSource != null}, upgradeSound: {upgradeSound != null}");
            }
            
            // 升级物品
            item.currentValue += item.incrementValue;
            
            // 更新显示
            if (valueText != null)
            {
                valueText.text = item.currentValue.ToString("F1");
            }
            
            // 更新金币显示
            UpdateCoinDisplay();
            
            // 保存数据
            SaveShopItems();
            
            // 如果是跳跃高度（第五个物品，索引4），需要更新玩家属性
            if (itemIndex == 4)
            {
                PlayerController playerController = FindObjectOfType<PlayerController>();
                if (playerController != null)
                {
                    playerController.RefreshJumpHeight();
                }
            }
        }
        else
        {
            // 触发金币文字红色闪烁效果
            FlashCoinTextRed();
        }
    }
    
    /// <summary>
    /// 修复金币文本的锚点，确保在不同分辨率下固定在右上角
    /// </summary>
    void FixCoinTextAnchor()
    {
        if (coinText == null) return;
        
        RectTransform coinRect = coinText.GetComponent<RectTransform>();
        if (coinRect == null) return;
        
        // 强制设置锚点为右上角
        coinRect.anchorMin = new Vector2(1f, 1f);
        coinRect.anchorMax = new Vector2(1f, 1f);
        
        // 设置pivot为右上角
        coinRect.pivot = new Vector2(1f, 1f);
        
        // 直接设置位置偏移（距离右上角 -20, -20 像素）
        // 使用协程延迟一帧设置，确保Canvas布局已更新
        StartCoroutine(SetCoinPositionDelayed(coinRect));
    }
    
    /// <summary>
    /// 延迟设置金币位置（确保Canvas布局已更新）
    /// </summary>
    System.Collections.IEnumerator SetCoinPositionDelayed(RectTransform coinRect)
    {
        // 等待一帧，确保Canvas布局已更新
        yield return null;
        
        // 设置位置偏移（X=-120给金币图片留空间，Y=-50往下移一点）
        coinRect.anchoredPosition = new Vector2(-120f, -50f);
        
        // 强制更新布局
        LayoutRebuilder.ForceRebuildLayoutImmediate(coinRect);
        
        Debug.Log("ShopController: 已修复金币文本锚点，固定在右上角");
    }
    
    /// <summary>
    /// 更新金币显示
    /// </summary>
    public void UpdateCoinDisplay()
    {
        if (coinText != null)
        {
            coinText.text = "金币: " + coinManager.GetCoins();
        }
    }
    
    /// <summary>
    /// 金币文字红色闪烁效果（金币不足时触发）
    /// </summary>
    void FlashCoinTextRed()
    {
        if (coinText == null) return;
        
        // 如果已经有闪烁协程在运行，先停止它
        if (coinFlashCoroutine != null)
        {
            StopCoroutine(coinFlashCoroutine);
        }
        
        // 启动新的闪烁协程
        coinFlashCoroutine = StartCoroutine(FlashCoinTextRedCoroutine());
    }
    
    /// <summary>
    /// 金币文字红色闪烁协程
    /// </summary>
    IEnumerator FlashCoinTextRedCoroutine()
    {
        if (coinText == null) yield break;
        
        // 确保原始颜色已保存
        if (originalCoinTextColor == Color.clear)
        {
            originalCoinTextColor = coinText.color;
        }
        
        // 变为红色
        coinText.color = Color.red;
        
        // 等待0.5秒
        yield return new WaitForSeconds(0.5f);
        
        // 变回原始颜色
        coinText.color = originalCoinTextColor;
        
        // 清空协程引用
        coinFlashCoroutine = null;
    }
    
    /// <summary>
    /// 返回按钮点击事件
    /// </summary>
    void OnBackButtonClicked()
    {
        // 播放按钮点击音效
        if (audioSource != null && buttonClickSound != null)
        {
            audioSource.PlayOneShot(buttonClickSound);
        }
        
        // 播放切换页面音效
        if (audioSource != null && pageSwitchSound != null)
        {
            // 延迟播放，让按钮音效先播放
            StartCoroutine(PlayPageSwitchSoundDelayed());
        }
        
        Debug.Log("返回开始菜单 - 加载场景: " + menuSceneName);
        
        // 检查场景名称是否设置
        if (string.IsNullOrEmpty(menuSceneName))
        {
            Debug.LogError("开始菜单场景名称未设置！请在ShopController中设置menuSceneName。");
            return;
        }
        
        // 延迟加载场景，让音效播放
        StartCoroutine(LoadSceneDelayed(menuSceneName));
    }
    
    /// <summary>
    /// 延迟播放切换页面音效
    /// </summary>
    IEnumerator PlayPageSwitchSoundDelayed()
    {
        yield return new WaitForSeconds(0.1f);
        if (audioSource != null && pageSwitchSound != null)
        {
            audioSource.PlayOneShot(pageSwitchSound);
        }
    }
    
    /// <summary>
    /// 延迟加载场景
    /// </summary>
    IEnumerator LoadSceneDelayed(string sceneName)
    {
        yield return new WaitForSeconds(0.2f);
        SceneManager.LoadScene(sceneName);
    }
    
    void Update()
    {
        // 检测点击任意处隐藏打赏图片
        // 确保dashangObj已找到
        if (dashangObj == null)
        {
            if (dashangImage != null)
            {
                dashangObj = dashangImage;
            }
            else
            {
                dashangObj = GameObject.Find("dashang");
                if (dashangObj == null)
                {
                    Canvas canvas = FindObjectOfType<Canvas>();
                    if (canvas != null)
                    {
                        Transform dashangTransform = canvas.transform.Find("dashang");
                        if (dashangTransform != null)
                        {
                            dashangObj = dashangTransform.gameObject;
                        }
                    }
                }
            }
        }
        
        // 如果图片已显示，检测点击隐藏
        if (dashangObj != null && dashangObj.activeSelf)
        {
            // 检测鼠标左键点击或触摸
            if (Input.GetMouseButtonDown(0))
            {
                dashangObj.SetActive(false);
                Debug.Log("打赏：点击任意处，已隐藏打赏图片");
            }
        }
        
        // 检测点击任意处关闭视频
        if (isVideoPlaying && Input.GetMouseButtonDown(0))
        {
            StopAdVideo();
        }
        
        // 检测视频播放完成
        if (isVideoPlaying && videoPlayer != null && !videoPlayer.isPlaying)
        {
            // 视频播放完成
            if (videoPlayer.frame >= (long)videoPlayer.frameCount - 1)
            {
                OnVideoFinished();
            }
        }
    }
    
    /// <summary>
    /// 检查音频资源是否已设置（打包后必须通过Inspector设置）
    /// </summary>
    void LoadAudioClips()
    {
        // 检查音频文件是否已设置，如果未设置则输出警告
        if (upgradeSound == null)
        {
            Debug.LogWarning("ShopController: upgradeSound 未设置！请在Inspector中为ShopController组件分配音频文件。");
        }
        if (buttonClickSound == null)
        {
            Debug.LogWarning("ShopController: buttonClickSound 未设置！请在Inspector中为ShopController组件分配音频文件。");
        }
        if (pageSwitchSound == null)
        {
            Debug.LogWarning("ShopController: pageSwitchSound 未设置！请在Inspector中为ShopController组件分配音频文件。");
        }
    }
    
    /// <summary>
    /// 绑定商店物品按钮事件（当UI在编辑器中已创建时使用）
    /// </summary>
    void BindShopItemButtons()
    {
        if (shopItemsContainer == null)
        {
            Debug.LogError("shopItemsContainer为null！无法绑定按钮事件。");
            return;
        }
        
        if (shopItems == null || shopItems.Count == 0)
        {
            Debug.LogError("shopItems列表为空！无法绑定按钮事件。");
            return;
        }
        
        // 遍历所有已创建的物品UI
        for (int i = 0; i < shopItemsContainer.childCount && i < shopItems.Count; i++)
        {
            Transform itemTransform = shopItemsContainer.GetChild(i);
            if (itemTransform == null)
            {
                Debug.LogWarning($"物品 {i} 的Transform为null");
                continue;
            }
            
            // 找到升级按钮
            Transform buttonTransform = itemTransform.Find("UpgradeButton");
            if (buttonTransform != null)
            {
                Button button = buttonTransform.GetComponent<Button>();
                if (button != null)
                {
                    // 找到当前值文本（尝试多种方式）
                    Transform valueTextTransform = itemTransform.Find("ValueText");
                    Text valueText = null;
                    
                    if (valueTextTransform != null)
                    {
                        valueText = valueTextTransform.GetComponent<Text>();
                    }
                    else
                    {
                        // 如果直接Find找不到，尝试在所有子对象中查找
                        Text[] allTexts = itemTransform.GetComponentsInChildren<Text>(true);
                        foreach (Text txt in allTexts)
                        {
                            if (txt.name == "ValueText" || txt.name.Contains("Value"))
                            {
                                valueText = txt;
                                break;
                            }
                        }
                    }
                    
                    // 获取对应的物品数据（先获取，以便在错误信息中使用）
                    ShopItem item = shopItems[i];
                    
                    if (item == null)
                    {
                        Debug.LogWarning($"物品 {i} 的数据为null");
                        continue;
                    }
                    
                    if (valueText == null)
                    {
                        Debug.LogError($"物品 {i} ({item.itemName}) 的ValueText找不到！无法绑定按钮事件。");
                        Debug.LogError($"物品Transform名称: {itemTransform.name}, 子对象数: {itemTransform.childCount}");
                        // 列出所有子对象名称以便调试
                        for (int j = 0; j < itemTransform.childCount; j++)
                        {
                            Transform child = itemTransform.GetChild(j);
                            Debug.LogError($"  子对象 {j}: {child.name}");
                        }
                        continue; // 跳过这个物品，不绑定按钮
                    }
                    
                    // 检查按钮的Image组件，确保Raycast Target启用
                    Image buttonImage = button.GetComponent<Image>();
                    if (buttonImage != null)
                    {
                        buttonImage.raycastTarget = true;
                    }
                    
                    // 清除旧的事件监听器
                    button.onClick.RemoveAllListeners();
                    
                    // 添加新的事件监听器（使用局部变量避免闭包问题）
                    int index = i; // 使用局部变量
                    ShopItem localItem = item;
                    Text localValueText = valueText;
                    
                    // 添加按钮点击事件（使用局部变量避免闭包问题）
                    button.onClick.AddListener(() => {
                        OnUpgradeButtonClicked(localItem, localValueText);
                    });
                    
                    // 确保按钮可交互
                    if (!button.interactable)
                    {
                        button.interactable = true;
                    }
                }
                else
                {
                    Debug.LogWarning($"物品 {i} 的Button组件为null");
                }
            }
                else
                {
                    Debug.LogWarning($"物品 {i} 找不到UpgradeButton");
                }
        }
    }
    
    /// <summary>
    /// 保存商店物品数据
    /// </summary>
    void SaveShopItems()
    {
        // 如果已登录，保存到数据库
        if (UserDataManager.Instance != null && UserDataManager.Instance.IsLoggedIn())
        {
            int userId = UserDataManager.Instance.GetCurrentUserId();
            if (userId > 0 && DatabaseManager.Instance != null)
            {
                // 加载当前游戏数据
                DatabaseManager.GameDataResult gameData = DatabaseManager.Instance.LoadGameData(userId);
                
                // 更新商店物品数据
                for (int i = 0; i < shopItems.Count && i < 10; i++)
                {
                    gameData.shopItems[i] = shopItems[i].currentValue;
                }
                
                // 保存到数据库
                DatabaseManager.Instance.SaveGameData(userId, gameData.coins, gameData.difficulty, gameData.shopItems);
                Debug.Log($"ShopController: 保存商店数据到数据库");
                return;
            }
        }
        
        // 未登录时使用PlayerPrefs（兼容）
        for (int i = 0; i < shopItems.Count; i++)
        {
            PlayerPrefs.SetFloat("ShopItem_" + i + "_Value", shopItems[i].currentValue);
        }
        PlayerPrefs.Save();
        Debug.Log($"ShopController: 保存商店数据到PlayerPrefs");
    }
    
    /// <summary>
    /// 加载商店物品数据
    /// </summary>
    void LoadShopItems()
    {
        // 如果已登录，从数据库加载
        if (UserDataManager.Instance != null && UserDataManager.Instance.IsLoggedIn())
        {
            int userId = UserDataManager.Instance.GetCurrentUserId();
            if (userId > 0 && DatabaseManager.Instance != null)
            {
                DatabaseManager.GameDataResult gameData = DatabaseManager.Instance.LoadGameData(userId);
                
                for (int i = 0; i < shopItems.Count && i < gameData.shopItems.Length; i++)
                {
                    shopItems[i].currentValue = gameData.shopItems[i];
                }
                
                Debug.Log($"ShopController: 从数据库加载商店数据");
                return;
            }
        }
        
        // 未登录时使用PlayerPrefs（兼容）
        for (int i = 0; i < shopItems.Count; i++)
        {
            float defaultValue = shopItems[i].currentValue;
            // 第四个物品（索引3）手机数量，默认值为4
            if (i == 3)
            {
                defaultValue = 4.0f;
            }
            float savedValue = PlayerPrefs.GetFloat("ShopItem_" + i + "_Value", defaultValue);
            shopItems[i].currentValue = savedValue;
            
            // 对于手机数量（索引3），只在首次运行时设置默认值，不强制重置已升级的值
            if (i == 3)
            {
                // 如果PlayerPrefs中没有保存过值（首次运行），才使用默认值4
                if (!PlayerPrefs.HasKey("ShopItem_3_Value"))
                {
                    shopItems[i].currentValue = 4.0f;
                    PlayerPrefs.SetFloat("ShopItem_3_Value", 4.0f);
                    PlayerPrefs.Save();
                }
                // 只确保不为负数
                else if (shopItems[i].currentValue < 0f)
                {
                    shopItems[i].currentValue = 0f;
                }
            }
        }
    }
    
    /// <summary>
    /// 更新商店物品UI显示（将shopItems数据同步到UI）
    /// </summary>
    void UpdateShopItemsUI()
    {
        if (shopItemsContainer == null)
        {
            Debug.LogWarning("shopItemsContainer为null，无法更新UI显示");
            return;
        }
        
        if (shopItems == null || shopItems.Count == 0)
        {
            Debug.LogWarning("shopItems列表为空，无法更新UI显示");
            return;
        }
        
        // 遍历所有已创建的物品UI，更新显示
        for (int i = 0; i < shopItemsContainer.childCount && i < shopItems.Count; i++)
        {
            Transform itemTransform = shopItemsContainer.GetChild(i);
            if (itemTransform == null) continue;
            
            ShopItem item = shopItems[i];
            if (item == null) continue;
            
            // 更新名称文本
            Transform nameTextTransform = itemTransform.Find("NameText");
            if (nameTextTransform != null)
            {
                Text nameText = nameTextTransform.GetComponent<Text>();
                if (nameText != null)
                {
                    nameText.text = item.itemName;
                }
            }
            
            // 更新当前值文本
            Transform valueTextTransform = itemTransform.Find("ValueText");
            if (valueTextTransform != null)
            {
                Text valueText = valueTextTransform.GetComponent<Text>();
                if (valueText != null)
                {
                    valueText.text = item.currentValue.ToString("F1");
                }
            }
            
            // 更新按钮文本（显示增量值，物品6显示"谢谢"，物品7显示"广告"）
            Transform buttonTransform = itemTransform.Find("UpgradeButton");
            if (buttonTransform != null)
            {
                Button button = buttonTransform.GetComponent<Button>();
                if (button != null)
                {
                    Text buttonText = button.GetComponentInChildren<Text>();
                    if (buttonText != null)
                    {
                        // 物品6（索引5）显示"谢谢"，物品7（索引6）显示"广告"，其他显示增量值
                        if (i == 5)
                        {
                            buttonText.text = "谢谢";
                        }
                        else if (i == 6)
                        {
                            buttonText.text = "广告";
                        }
                        else
                        {
                            buttonText.text = "+" + item.incrementValue.ToString("F1");
                        }
                    }
                }
            }
        }
    }
}

