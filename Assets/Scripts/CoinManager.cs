using UnityEngine;

/// <summary>
/// 金币管理器 - 管理游戏中的金币数量
/// </summary>
public class CoinManager : MonoBehaviour
{
    private static CoinManager instance;
    
    [Header("金币设置")]
    public int initialCoins = 10; // 初始金币数量（编辑器中的值，但实际初始值固定为10）
    
    private int currentCoins;
    private const int DEFAULT_INITIAL_COINS = 10; // 真正的初始金币数量（固定为10）
    
    public static CoinManager Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject coinManagerObj = new GameObject("CoinManager");
                instance = coinManagerObj.AddComponent<CoinManager>();
                DontDestroyOnLoad(coinManagerObj);
            }
            return instance;
        }
    }
    
    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            
            // 每次游戏启动时重置所有数据为初始值
            ResetAllGameData();
            
            LoadCoins();
        }
        else if (instance != this)
        {
            Destroy(gameObject);
        }
    }
    
    /// <summary>
    /// 重置所有游戏数据为初始值（每次游戏启动时调用）
    /// </summary>
    void ResetAllGameData()
    {
        // 注意：现在使用数据库系统，不再自动重置数据
        // 只有在未登录时才重置PlayerPrefs（兼容旧系统）
        if (UserDataManager.Instance == null || !UserDataManager.Instance.IsLoggedIn())
        {
            Debug.Log("游戏启动 - 未登录，重置PlayerPrefs数据为初始值...");
            
            // 重置金币为10
            PlayerPrefs.SetInt("PlayerCoins", 10);
            
            // 重置难度为0
            PlayerPrefs.SetInt("GameDifficulty", 0);
            
            // 重置商店物品数据为初始值
            // 速度（索引0）：1.0
            PlayerPrefs.SetFloat("ShopItem_0_Value", 1.0f);
            // 耐力（索引1）：1.0
            PlayerPrefs.SetFloat("ShopItem_1_Value", 1.0f);
            // 回复速度（索引2）：1.0
            PlayerPrefs.SetFloat("ShopItem_2_Value", 1.0f);
            // 手机数量（索引3）：4.0
            PlayerPrefs.SetFloat("ShopItem_3_Value", 4.0f);
            // 跳跃高度（索引4）：1.0
            PlayerPrefs.SetFloat("ShopItem_4_Value", 1.0f);
            // 其他物品（索引5-9）：1.0
            for (int i = 5; i < 10; i++)
            {
                PlayerPrefs.SetFloat($"ShopItem_{i}_Value", 1.0f);
            }
            
            PlayerPrefs.Save();
            Debug.Log("所有游戏数据已重置为初始值（金币10，难度0，手机4，其他1）");
        }
        else
        {
            Debug.Log("游戏启动 - 已登录，使用数据库数据，不重置");
        }
    }
    
    void Start()
    {
        // 如果金币为0，初始化金币（使用固定值10）
        if (currentCoins == 0)
        {
            currentCoins = DEFAULT_INITIAL_COINS; // 强制使用10
            SaveCoins();
            Debug.Log($"CoinManager: Start()检测到金币为0，重置为 {DEFAULT_INITIAL_COINS}");
        }
        else
        {
            Debug.Log($"CoinManager: Start()当前金币: {currentCoins}");
        }
    }
    
    /// <summary>
    /// 获取当前金币数量
    /// </summary>
    public int GetCoins()
    {
        return currentCoins;
    }
    
    /// <summary>
    /// 添加金币
    /// </summary>
    public void AddCoins(int amount)
    {
        currentCoins += amount;
        SaveCoins();
    }
    
    /// <summary>
    /// 消费金币
    /// </summary>
    public bool SpendCoins(int amount)
    {
        if (currentCoins >= amount)
        {
            currentCoins -= amount;
            Debug.Log($"CoinManager: 消费 {amount} 金币，剩余: {currentCoins}");
            SaveCoins();
            return true;
        }
        Debug.Log($"CoinManager: 金币不足！当前: {currentCoins}，需要: {amount}");
        return false;
    }
    
    /// <summary>
    /// 保存金币数量
    /// </summary>
    void SaveCoins()
    {
        // 如果已登录，保存到数据库
        if (UserDataManager.Instance != null && UserDataManager.Instance.IsLoggedIn())
        {
            int userId = UserDataManager.Instance.GetCurrentUserId();
            if (userId > 0 && DatabaseManager.Instance != null)
            {
                // 加载当前游戏数据
                DatabaseManager.GameDataResult gameData = DatabaseManager.Instance.LoadGameData(userId);
                // 更新金币
                gameData.coins = currentCoins;
                // 保存到数据库
                DatabaseManager.Instance.SaveGameData(userId, gameData.coins, gameData.difficulty, gameData.shopItems);
                Debug.Log($"CoinManager: 保存金币到数据库: {currentCoins}");
                return;
            }
        }
        
        // 未登录时使用PlayerPrefs（兼容）
        PlayerPrefs.SetInt("PlayerCoins", currentCoins);
        PlayerPrefs.Save();
        Debug.Log($"CoinManager: 保存金币到PlayerPrefs: {currentCoins}");
    }
    
    /// <summary>
    /// 加载金币数量
    /// </summary>
    void LoadCoins()
    {
        // 如果已登录，从数据库加载
        if (UserDataManager.Instance != null && UserDataManager.Instance.IsLoggedIn())
        {
            int userId = UserDataManager.Instance.GetCurrentUserId();
            if (userId > 0 && DatabaseManager.Instance != null)
            {
                DatabaseManager.GameDataResult gameData = DatabaseManager.Instance.LoadGameData(userId);
                currentCoins = gameData.coins;
                Debug.Log($"CoinManager: 从数据库加载金币: {currentCoins}");
                return;
            }
        }
        
        // 未登录时使用PlayerPrefs（兼容）
        if (!PlayerPrefs.HasKey("PlayerCoins"))
        {
            currentCoins = DEFAULT_INITIAL_COINS; // 强制使用10，而不是编辑器中的initialCoins
            SaveCoins();
            Debug.Log($"CoinManager: 首次运行，初始化金币为 {DEFAULT_INITIAL_COINS} (编辑器中的initialCoins={initialCoins})");
        }
        else
        {
            int savedCoins = PlayerPrefs.GetInt("PlayerCoins", DEFAULT_INITIAL_COINS);
            currentCoins = savedCoins;
            Debug.Log($"CoinManager: 从PlayerPrefs加载金币: {savedCoins} (默认初始值: {DEFAULT_INITIAL_COINS})");
        }
    }
    
    /// <summary>
    /// 重置金币为初始值（用于测试或重置游戏）
    /// </summary>
    public void ResetCoins()
    {
        // 先删除PlayerPrefs中的键
        PlayerPrefs.DeleteKey("PlayerCoins");
        PlayerPrefs.Save();
        
        // 然后设置内存中的值为固定的初始值10
        currentCoins = DEFAULT_INITIAL_COINS;
        
        Debug.Log($"CoinManager: ResetCoins() - 重置金币为 {DEFAULT_INITIAL_COINS}");
        
        // 注意：这里不调用SaveCoins()，因为我们想清除数据
        // 这样下次LoadCoins()时会检测到没有键，然后使用初始值并保存
    }
    
    /// <summary>
    /// 强制重新加载金币（清除内存中的值，重新从PlayerPrefs加载）
    /// </summary>
    public void ReloadCoins()
    {
        LoadCoins();
    }
}

