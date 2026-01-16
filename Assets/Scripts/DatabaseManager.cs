using UnityEngine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

/// <summary>
/// 数据库管理器 - 使用JSON文件管理账号和游戏数据
/// </summary>
public class DatabaseManager : MonoBehaviour
{
    private static DatabaseManager instance;
    private string dataDirectory;
    private string usersFilePath;
    private string gameDataFilePath;
    
    [System.Serializable]
    public class UserData
    {
        public int id;
        public string username;
        public string password;
        public string created_at;
    }
    
    [System.Serializable]
    public class GameData
    {
        public int id;
        public int user_id;
        public int coins = 10;
        public int difficulty = 0;
        public float shop_item_0 = 1.0f;
        public float shop_item_1 = 1.0f;
        public float shop_item_2 = 1.0f;
        public float shop_item_3 = 4.0f;
        public float shop_item_4 = 1.0f;
    public float shop_item_5 = 1.0f;
        public float shop_item_6 = 1.0f;
        public float shop_item_7 = 1.0f;
        public float shop_item_8 = 1.0f;
        public float shop_item_9 = 1.0f;
        public string updated_at;
    }
    
    [System.Serializable]
    public class UsersData
    {
        public List<UserData> users = new List<UserData>();
        public int nextUserId = 1;
    }
    
    [System.Serializable]
    public class GameDataList
    {
        public List<GameData> gameDataList = new List<GameData>();
        public int nextDataId = 1;
    }
    
    public static DatabaseManager Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject dbManagerObj = new GameObject("DatabaseManager");
                instance = dbManagerObj.AddComponent<DatabaseManager>();
                DontDestroyOnLoad(dbManagerObj);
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
            InitializeDatabase();
        }
        else if (instance != this)
        {
            Destroy(gameObject);
        }
    }
    
    /// <summary>
    /// 初始化数据库
    /// </summary>
    void InitializeDatabase()
    {
        // 数据文件路径（保存在Application.persistentDataPath）
        dataDirectory = Application.persistentDataPath;
        usersFilePath = Path.Combine(dataDirectory, "users.json");
        gameDataFilePath = Path.Combine(dataDirectory, "game_data.json");
        
        Debug.Log($"DatabaseManager: 数据目录: {dataDirectory}");
        
        // 如果文件不存在，创建它们
        if (!File.Exists(usersFilePath))
        {
            CreateUsersFile();
        }
        
        if (!File.Exists(gameDataFilePath))
        {
            CreateGameDataFile();
        }
    }
    
    /// <summary>
    /// 创建用户数据文件
    /// </summary>
    void CreateUsersFile()
    {
        try
        {
            UsersData usersData = new UsersData();
            string json = JsonUtility.ToJson(usersData, true);
            File.WriteAllText(usersFilePath, json, Encoding.UTF8);
            Debug.Log("DatabaseManager: 用户数据文件创建成功！");
        }
        catch (Exception e)
        {
            Debug.LogError($"DatabaseManager: 创建用户数据文件失败: {e.Message}");
        }
    }
    
    /// <summary>
    /// 创建游戏数据文件
    /// </summary>
    void CreateGameDataFile()
    {
        try
        {
            GameDataList gameDataList = new GameDataList();
            string json = JsonUtility.ToJson(gameDataList, true);
            File.WriteAllText(gameDataFilePath, json, Encoding.UTF8);
            Debug.Log("DatabaseManager: 游戏数据文件创建成功！");
        }
        catch (Exception e)
        {
            Debug.LogError($"DatabaseManager: 创建游戏数据文件失败: {e.Message}");
        }
    }
    
    /// <summary>
    /// 加载用户数据
    /// </summary>
    UsersData LoadUsersData()
    {
        try
        {
            if (File.Exists(usersFilePath))
            {
                string json = File.ReadAllText(usersFilePath, Encoding.UTF8);
                UsersData data = JsonUtility.FromJson<UsersData>(json);
                if (data == null)
                {
                    data = new UsersData();
                }
                if (data.users == null)
                {
                    data.users = new List<UserData>();
                }
                return data;
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"DatabaseManager: 加载用户数据失败: {e.Message}");
        }
        return new UsersData();
    }
    
    /// <summary>
    /// 保存用户数据
    /// </summary>
    void SaveUsersData(UsersData data)
    {
        try
        {
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(usersFilePath, json, Encoding.UTF8);
        }
        catch (Exception e)
        {
            Debug.LogError($"DatabaseManager: 保存用户数据失败: {e.Message}");
        }
    }
    
    /// <summary>
    /// 加载游戏数据列表
    /// </summary>
    GameDataList LoadGameDataList()
    {
        try
        {
            if (File.Exists(gameDataFilePath))
            {
                string json = File.ReadAllText(gameDataFilePath, Encoding.UTF8);
                GameDataList data = JsonUtility.FromJson<GameDataList>(json);
                if (data == null)
                {
                    data = new GameDataList();
                }
                if (data.gameDataList == null)
                {
                    data.gameDataList = new List<GameData>();
                }
                return data;
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"DatabaseManager: 加载游戏数据失败: {e.Message}");
        }
        return new GameDataList();
    }
    
    /// <summary>
    /// 保存游戏数据列表
    /// </summary>
    void SaveGameDataList(GameDataList data)
    {
        try
        {
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(gameDataFilePath, json, Encoding.UTF8);
        }
        catch (Exception e)
        {
            Debug.LogError($"DatabaseManager: 保存游戏数据失败: {e.Message}");
        }
    }
    
    /// <summary>
    /// 注册新用户
    /// </summary>
    public bool RegisterUser(string username, string password)
    {
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            Debug.LogWarning("DatabaseManager: 用户名或密码为空");
            return false;
        }
        
        try
        {
            UsersData usersData = LoadUsersData();
            
            // 检查用户名是否已存在
            if (usersData.users.Any(u => u.username == username))
            {
                Debug.LogWarning($"DatabaseManager: 用户名 {username} 已存在");
                return false;
            }
            
            // 创建新用户
            UserData newUser = new UserData
            {
                id = usersData.nextUserId++,
                username = username,
                password = HashPassword(password),
                created_at = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            };
            
            usersData.users.Add(newUser);
            SaveUsersData(usersData);
            
            // 为新用户创建初始游戏数据
            CreateInitialGameData(newUser.id);
            
            Debug.Log($"DatabaseManager: 用户 {username} 注册成功，ID: {newUser.id}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"DatabaseManager: 注册用户失败: {e.Message}");
            return false;
        }
    }
    
    /// <summary>
    /// 验证用户登录
    /// </summary>
    public bool LoginUser(string username, string password)
    {
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            Debug.LogWarning("DatabaseManager: 用户名或密码为空");
            return false;
        }
        
        try
        {
            UsersData usersData = LoadUsersData();
            string hashedPassword = HashPassword(password);
            
            UserData user = usersData.users.FirstOrDefault(u => u.username == username && u.password == hashedPassword);
            return user != null;
        }
        catch (Exception e)
        {
            Debug.LogError($"DatabaseManager: 登录验证失败: {e.Message}");
            return false;
        }
    }
    
    /// <summary>
    /// 获取用户ID
    /// </summary>
    public int GetUserId(string username)
    {
        try
        {
            UsersData usersData = LoadUsersData();
            UserData user = usersData.users.FirstOrDefault(u => u.username == username);
            if (user != null)
            {
                return user.id;
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"DatabaseManager: 获取用户ID失败: {e.Message}");
        }
        return -1;
    }
    
    /// <summary>
    /// 创建初始游戏数据
    /// </summary>
    void CreateInitialGameData(int userId)
    {
        try
        {
            GameDataList gameDataList = LoadGameDataList();
            
            GameData newData = new GameData
            {
                id = gameDataList.nextDataId++,
                user_id = userId,
                coins = 10,
                difficulty = 0,
                shop_item_0 = 1.0f,
                shop_item_1 = 1.0f,
                shop_item_2 = 1.0f,
                shop_item_3 = 4.0f,
                shop_item_4 = 1.0f,
                shop_item_5 = 1.0f,
                shop_item_6 = 1.0f,
                shop_item_7 = 1.0f,
                shop_item_8 = 1.0f,
                shop_item_9 = 1.0f,
                updated_at = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            };
            
            gameDataList.gameDataList.Add(newData);
            SaveGameDataList(gameDataList);
            
            Debug.Log($"DatabaseManager: 为用户ID {userId} 创建初始游戏数据");
        }
        catch (Exception e)
        {
            Debug.LogError($"DatabaseManager: 创建初始游戏数据失败: {e.Message}");
        }
    }
    
    /// <summary>
    /// 保存游戏数据
    /// </summary>
    public void SaveGameData(int userId, int coins, int difficulty, float[] shopItems)
    {
        try
        {
            GameDataList gameDataList = LoadGameDataList();
            
            GameData data = gameDataList.gameDataList.FirstOrDefault(g => g.user_id == userId);
            if (data == null)
            {
                // 如果不存在，创建新数据
                data = new GameData
                {
                    id = gameDataList.nextDataId++,
                    user_id = userId
                };
                gameDataList.gameDataList.Add(data);
            }
            
            // 更新数据
            data.coins = coins;
            data.difficulty = difficulty;
            data.shop_item_0 = (shopItems.Length > 0) ? shopItems[0] : 1.0f;
            data.shop_item_1 = (shopItems.Length > 1) ? shopItems[1] : 1.0f;
            data.shop_item_2 = (shopItems.Length > 2) ? shopItems[2] : 1.0f;
            data.shop_item_3 = (shopItems.Length > 3) ? shopItems[3] : 4.0f;
            data.shop_item_4 = (shopItems.Length > 4) ? shopItems[4] : 1.0f;
            data.shop_item_5 = (shopItems.Length > 5) ? shopItems[5] : 1.0f;
            data.shop_item_6 = (shopItems.Length > 6) ? shopItems[6] : 1.0f;
            data.shop_item_7 = (shopItems.Length > 7) ? shopItems[7] : 1.0f;
            data.shop_item_8 = (shopItems.Length > 8) ? shopItems[8] : 1.0f;
            data.shop_item_9 = (shopItems.Length > 9) ? shopItems[9] : 1.0f;
            data.updated_at = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            
            SaveGameDataList(gameDataList);
            
            Debug.Log($"DatabaseManager: 保存用户ID {userId} 的游戏数据成功");
        }
        catch (Exception e)
        {
            Debug.LogError($"DatabaseManager: 保存游戏数据失败: {e.Message}");
        }
    }
    
    /// <summary>
    /// 加载游戏数据
    /// </summary>
    public GameDataResult LoadGameData(int userId)
    {
        try
        {
            GameDataList gameDataList = LoadGameDataList();
            GameData data = gameDataList.gameDataList.FirstOrDefault(g => g.user_id == userId);
            
            if (data != null)
            {
                Debug.Log($"DatabaseManager: 加载用户ID {userId} 的游戏数据成功");
                
                // 转换为返回格式
                GameDataResult result = new GameDataResult
                {
                    coins = data.coins,
                    difficulty = data.difficulty,
                    shopItems = new float[]
                    {
                        data.shop_item_0, data.shop_item_1, data.shop_item_2, data.shop_item_3, data.shop_item_4,
                        data.shop_item_5, data.shop_item_6, data.shop_item_7, data.shop_item_8, data.shop_item_9
                    }
                };
                return result;
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"DatabaseManager: 加载游戏数据失败: {e.Message}");
        }
        
        // 如果加载失败，返回默认数据
        return new GameDataResult
        {
            coins = 10,
            difficulty = 0,
            shopItems = new float[] { 1.0f, 1.0f, 1.0f, 4.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f }
        };
    }
    
    /// <summary>
    /// 简单密码哈希（实际项目中应使用更安全的方法）
    /// </summary>
    string HashPassword(string password)
    {
        // 简单哈希，实际项目中应使用SHA256等安全算法
        return password.GetHashCode().ToString();
    }
    
    /// <summary>
    /// 游戏数据结构（用于返回给其他脚本）
    /// </summary>
    public class GameDataResult
    {
        public int coins;
        public int difficulty;
        public float[] shopItems;
    }
}
