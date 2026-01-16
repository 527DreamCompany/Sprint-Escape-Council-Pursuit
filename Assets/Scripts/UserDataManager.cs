using UnityEngine;

/// <summary>
/// 用户数据管理器 - 管理当前登录用户的数据
/// </summary>
public class UserDataManager : MonoBehaviour
{
    private static UserDataManager instance;
    
    private int currentUserId = -1;
    private string currentUsername = "";
    
    public static UserDataManager Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject userDataObj = new GameObject("UserDataManager");
                instance = userDataObj.AddComponent<UserDataManager>();
                DontDestroyOnLoad(userDataObj);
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
        }
        else if (instance != this)
        {
            Destroy(gameObject);
        }
    }
    
    /// <summary>
    /// 设置当前登录用户
    /// </summary>
    public void SetCurrentUser(int userId, string username)
    {
        currentUserId = userId;
        currentUsername = username;
        Debug.Log($"UserDataManager: 设置当前用户 - ID: {userId}, 用户名: {username}");
    }
    
    /// <summary>
    /// 获取当前用户ID
    /// </summary>
    public int GetCurrentUserId()
    {
        return currentUserId;
    }
    
    /// <summary>
    /// 获取当前用户名
    /// </summary>
    public string GetCurrentUsername()
    {
        return currentUsername;
    }
    
    /// <summary>
    /// 检查是否已登录
    /// </summary>
    public bool IsLoggedIn()
    {
        return currentUserId > 0;
    }
    
    /// <summary>
    /// 登出
    /// </summary>
    public void Logout()
    {
        currentUserId = -1;
        currentUsername = "";
        Debug.Log("UserDataManager: 用户已登出");
    }
}
