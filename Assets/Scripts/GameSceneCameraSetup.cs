using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 游戏场景摄像机设置 - 在场景加载时立即根据角色设置摄像机
/// </summary>
public class GameSceneCameraSetup : MonoBehaviour
{
    private bool hasSetup = false; // 防止重复设置

    void Start()
    {
        // 延迟设置摄像机，确保 PlayerPrefs 已经保存
        StartCoroutine(SetupCameraWithDelay());
    }
    
    System.Collections.IEnumerator SetupCameraWithDelay()
    {
        // 等待几帧，确保 PlayerPrefs 已经保存（从 FusionLobbyManager 或 FusionNetworkManager）
        yield return new WaitForSeconds(0.5f);
        
        // 立即设置摄像机（不等待网络）
        SetupCamera();
        
        // 延迟检查一次，确保网络对象生成后也能正确设置（只调用一次）
        yield return new WaitForSeconds(1f);
        
        // 如果已经设置过，不再重复设置
        if (!hasSetup)
        {
            SetupCamera();
        }
    }

    void SetupCamera()
    {
        // 防止重复设置
        if (hasSetup) return;

        // 从 PlayerPrefs 读取角色
        string roleStr = PlayerPrefs.GetString("PlayerRole", "");
        
        if (string.IsNullOrEmpty(roleStr))
        {
            // 尝试从 Player1Role 或 Player2Role 读取
            roleStr = PlayerPrefs.GetString("Player1Role", "");
            if (string.IsNullOrEmpty(roleStr))
            {
                roleStr = PlayerPrefs.GetString("Player2Role", "");
            }
        }

        // 如果角色还未确定，延迟设置
        if (string.IsNullOrEmpty(roleStr))
        {
            return;
        }

        // 查找玩家对象和摄像机
        GameObject playerObj = GameObject.Find("npc_csl_00_character_01m_01");
        Camera playerCamera = null;
        Camera npcCamera = null;

        if (playerObj != null)
        {
            // 查找玩家对象的摄像机
            playerCamera = playerObj.GetComponentInChildren<Camera>();
        }

        // 查找所有摄像机
        Camera[] allCameras = FindObjectsOfType<Camera>();
        foreach (var cam in allCameras)
        {
            if (cam.name.Contains("NPC") || cam.name.Contains("npc") || cam.name.Contains("NPCCamera"))
            {
                npcCamera = cam;
                break;
            }
        }
        
        // 如果找不到 NPC 摄像头，创建一个（学生会玩家需要）
        if (npcCamera == null && roleStr == "StudentCouncil")
        {
            GameObject npcCameraObj = new GameObject("NPCCamera");
            npcCamera = npcCameraObj.AddComponent<Camera>();
            npcCameraObj.tag = "MainCamera";
            npcCameraObj.AddComponent<AudioListener>();
            
            // 设置初始位置（在场景中心上方）
            npcCameraObj.transform.position = new Vector3(0, 5, -10);
            npcCameraObj.transform.LookAt(Vector3.zero);
            
            Debug.Log("GameSceneCameraSetup: 创建了 NPC 摄像头（因为找不到）");
        }

        // 计算显示器编号
        // 重要：在Unity Editor或单显示器情况下，所有摄像头都使用Display 1
        // 只有在多显示器实际部署时才使用不同的Display
        int displayIndex = 1; // 默认使用Display 1，确保在Unity Editor中能看到
        
        // 检查是否有多个显示器（仅在Build中有效，Editor中总是返回1）
        int displayCount = Display.displays.Length;
        
        if (displayCount > 1)
        {
            // 多显示器情况：Runner是1，其他角色依次往后（2, 3, 4...）
            if (roleStr == "Runner")
            {
                displayIndex = 1; // Runner使用Display 1
            }
            else
            {
                // 其他角色：根据Player1Role/Player2Role确定显示器编号
                string player1Role = PlayerPrefs.GetString("Player1Role", "");
                string player2Role = PlayerPrefs.GetString("Player2Role", "");
                
                if (roleStr == PlayerPrefs.GetString("Player1Role", ""))
                {
                    // 如果是Player1且不是Runner，使用Display 2
                    displayIndex = 2;
                }
                else if (roleStr == PlayerPrefs.GetString("Player2Role", ""))
                {
                    // 如果是Player2且不是Runner，使用Display 3
                    displayIndex = 3;
                }
                else
                {
                    // 默认使用Display 2
                    displayIndex = 2;
                }
            }
        }
        else
        {
            // 单显示器或Unity Editor：所有角色都使用Display 1
            displayIndex = 1;
            Debug.Log($"GameSceneCameraSetup: 检测到 {displayCount} 个显示器，所有摄像头使用Display 1");
        }

        // 根据角色设置摄像机
        if (roleStr == "Runner")
        {
            // 玩家角色：启用玩家摄像机
            if (playerCamera != null)
            {
                // 先禁用所有摄像机
                foreach (var cam in allCameras)
                {
                    if (cam != playerCamera) // 不要禁用玩家摄像机
                    {
                        cam.enabled = false;
                        cam.gameObject.SetActive(false);
                    }
                }
                
                // 启用玩家摄像机
                playerCamera.enabled = true;
                playerCamera.gameObject.SetActive(true);
                playerCamera.tag = "MainCamera";
                // 设置显示器：Runner使用Display 1
                playerCamera.targetDisplay = displayIndex;
                
                // 核心修复：确保PlayerController能找到摄像机
                PlayerController playerController = FindObjectOfType<PlayerController>();
                if (playerController != null)
                {
                    // 确保PlayerController的cameraTransform正确设置
                    if (playerController.cameraTransform == null)
                    {
                        playerController.cameraTransform = playerCamera.transform;
                        Debug.Log("[关键] GameSceneCameraSetup: 已为PlayerController设置cameraTransform");
                    }
                }
                
                FileLogger.Log($"[关键] Runner摄像机设置: {playerCamera.name}, Display={displayIndex}, enabled={playerCamera.enabled}");
                Debug.Log($"[关键] Runner摄像机设置: {playerCamera.name}, Display={displayIndex}, enabled={playerCamera.enabled}");
                hasSetup = true;
            }
            else
            {
                FileLogger.Log("[关键] Runner摄像机未找到！");
                Debug.LogWarning("[关键] Runner摄像机未找到！");
            }
        }
        else if (roleStr == "StudentCouncil")
        {
            // 学生会角色：启用NPC摄像机，并添加本地NPC控制脚本
            if (npcCamera == null)
            {
                // 如果还是找不到，创建一个
                GameObject npcCameraObj = new GameObject("NPCCamera");
                npcCamera = npcCameraObj.AddComponent<Camera>();
                npcCameraObj.tag = "MainCamera";
                npcCameraObj.AddComponent<AudioListener>();
                npcCameraObj.transform.position = new Vector3(0, 5, -10);
                npcCameraObj.transform.LookAt(Vector3.zero);
            }
            
            if (npcCamera != null)
            {
                // 先禁用所有摄像机
                foreach (var cam in allCameras)
                {
                    if (cam != npcCamera)
                    {
                        cam.enabled = false;
                        cam.gameObject.SetActive(false);
                    }
                }
                
                // 启用NPC摄像机
                npcCamera.enabled = true;
                npcCamera.gameObject.SetActive(true);
                npcCamera.tag = "MainCamera";
                npcCamera.targetDisplay = displayIndex;
                
                // 添加本地NPC系统（不依赖网络）
                GameObject controllerObj = new GameObject("LocalNPCSystem");
                
                // 先添加NPC控制器
                LocalNPCController localNPCController = controllerObj.AddComponent<LocalNPCController>();
                
                // 再添加摄像头控制器，并关联NPC控制器
                LocalNPCCameraController localCameraController = controllerObj.AddComponent<LocalNPCCameraController>();
                localCameraController.npcCamera = npcCamera;
                localCameraController.npcController = localNPCController;
                
                Debug.Log($"GameSceneCameraSetup: 学生会角色 - 启用NPC摄像机: {npcCamera.name}, Display: {displayIndex}, 已添加本地控制器");
                hasSetup = true;
            }
            else
            {
                Debug.LogError("GameSceneCameraSetup: 学生会角色但找不到NPC摄像机！");
            }
        }
        else
        {
            // 角色未确定，但不打印警告（避免日志过多）
        }
    }
    
    System.Collections.IEnumerator SetupNPCCameraPosition(Camera npcCamera)
    {
        // 等待一帧，确保场景对象都已初始化
        yield return null;
        
        // 查找Student Union NPC
        string[] knownNPCNames = { "Student Union 1", "Student Union 2", "Student Union 3", "Student Union 4" };
        GameObject targetNPC = null;
        
        foreach (string npcName in knownNPCNames)
        {
            GameObject npcObj = GameObject.Find(npcName);
            if (npcObj != null && npcObj.activeSelf)
            {
                targetNPC = npcObj;
                break;
            }
        }
        
        if (targetNPC != null && npcCamera != null)
        {
            // 立即设置摄像头位置，跟随第一个找到的NPC
            Vector3 npcPos = targetNPC.transform.position;
            Vector3 cameraPos = npcPos + new Vector3(0, 2, -5);
            npcCamera.transform.position = cameraPos;
            npcCamera.transform.LookAt(npcPos + Vector3.up * 1.5f);
            
            Debug.Log($"GameSceneCameraSetup: NPC摄像头已定位到 {targetNPC.name}，位置: {cameraPos}");
        }
        else
        {
            // 如果找不到NPC，至少确保摄像头在合理的位置
            if (npcCamera != null)
            {
                npcCamera.transform.position = new Vector3(0, 5, -10);
                npcCamera.transform.LookAt(Vector3.zero);
                Debug.Log("GameSceneCameraSetup: 未找到NPC，摄像头使用默认位置");
            }
        }
    }
}
