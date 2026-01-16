using UnityEngine;
using FusionGame;

/// <summary>
/// 本地手机同步 - 同步手机数量到网络，并从网络读取其他玩家的手机数量
/// </summary>
public class LocalPhoneSync : MonoBehaviour
{
    private PlayerPhoneSystem localPhoneSystem;
    private NetworkDataSync networkDataSync;
    private int lastLocalPhoneCount = -1;
    
    void Start()
    {
        // 延迟初始化，确保对象都已加载
        StartCoroutine(InitializeWithDelay());
    }
    
    System.Collections.IEnumerator InitializeWithDelay()
    {
        // 等待几帧，确保场景对象都已加载
        yield return new WaitForSeconds(0.5f);
        
        // 查找本地手机系统
        GameObject playerObj = GameObject.Find("npc_csl_00_character_01m_01");
        if (playerObj != null)
        {
            localPhoneSystem = playerObj.GetComponent<PlayerPhoneSystem>();
            Debug.Log($"LocalPhoneSync: 找到玩家对象和PlayerPhoneSystem");
        }
        else
        {
            Debug.LogWarning("LocalPhoneSync: 未找到玩家对象");
        }
        
        // 查找网络数据同步对象（多次尝试）
        int attempts = 0;
        while (networkDataSync == null && attempts < 10)
        {
            networkDataSync = FindObjectOfType<NetworkDataSync>();
            if (networkDataSync == null)
            {
                attempts++;
                yield return new WaitForSeconds(0.2f);
            }
        }
        
        if (networkDataSync == null)
        {
            Debug.LogError("LocalPhoneSync: 未找到NetworkDataSync对象！数据同步将失败");
        }
        else
        {
            Debug.Log($"LocalPhoneSync: 找到NetworkDataSync对象，HasStateAuthority: {networkDataSync.Object?.HasStateAuthority ?? false}");
        }
    }
    
    void Update()
    {
        // 同步本地手机数量到网络
        if (localPhoneSystem != null && networkDataSync != null)
        {
            int currentPhoneCount = Mathf.RoundToInt(localPhoneSystem.GetPhoneCount());
            if (currentPhoneCount != lastLocalPhoneCount)
            {
                // 手机数量变化，同步到网络
                if (networkDataSync.Object != null && networkDataSync.Object.HasStateAuthority)
                {
                    networkDataSync.SyncedPhoneCount = currentPhoneCount;
                }
                lastLocalPhoneCount = currentPhoneCount;
            }
        }
        
        // 从网络读取其他玩家的手机数量（如果需要显示）
        // 这里可以根据需要实现UI更新逻辑
    }
    
    /// <summary>
    /// 获取同步的手机数量（从网络读取）
    /// </summary>
    public int GetSyncedPhoneCount()
    {
        if (networkDataSync != null)
        {
            return networkDataSync.GetSyncedPhoneCount();
        }
        return -1;
    }
}
