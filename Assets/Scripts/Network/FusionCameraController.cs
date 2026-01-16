using UnityEngine;
using Fusion;
using FusionGame;

namespace FusionGame
{
/// <summary>
/// Fusion 摄像机控制器 - 根据角色分配正确的摄像机
/// </summary>
public class FusionCameraController : MonoBehaviour
{
    [Header("摄像机引用")]
    public Camera playerCamera; // 玩家摄像机
    public Camera npcCamera; // NPC/学生会摄像机

    [Header("自动查找设置")]
    public bool autoFindCameras = true;
    public string playerCameraTag = "MainCamera";
    public string npcCameraTag = "NPCCamera";

    private NetworkRunner runner;
    private FusionPlayer localPlayer;
    private FusionNPC currentControlledNPC; // 当前控制的NPC
    private Vector3 cameraOffset = new Vector3(0, 2, -5); // 摄像机相对NPC的偏移

    void Start()
    {
        // 延迟初始化，等待网络对象生成
        Invoke(nameof(InitializeCameras), 0.5f);
    }

    void InitializeCameras()
    {
        // 获取 NetworkRunner
        runner = FusionNetworkManager.Instance?.Runner;
        if (runner == null)
        {
            Debug.LogWarning("FusionCameraController: 未找到 NetworkRunner，延迟重试");
            Invoke(nameof(InitializeCameras), 0.5f);
            return;
        }

        // 自动查找摄像机
        if (autoFindCameras)
        {
            FindCameras();
        }

        // 查找本地玩家
        FindLocalPlayer();

        // 根据角色设置摄像机
        SetupCameraForRole();
    }

    void FindCameras()
    {
        // 首先查找玩家对象 npc_csl_00_character_01m_01 的摄像机
        GameObject playerObj = GameObject.Find("npc_csl_00_character_01m_01");
        if (playerObj != null)
        {
            // 查找玩家对象子对象中的摄像机
            Camera playerCam = playerObj.GetComponentInChildren<Camera>();
            if (playerCam != null)
            {
                playerCamera = playerCam;
                Debug.Log($"FusionCameraController: 从玩家对象找到摄像机: {playerCam.name}");
            }
        }

        // 如果还没找到玩家摄像机，尝试其他方法
        if (playerCamera == null)
        {
            GameObject playerCamObj = GameObject.FindGameObjectWithTag(playerCameraTag);
            if (playerCamObj != null)
            {
                playerCamera = playerCamObj.GetComponent<Camera>();
                Debug.Log($"FusionCameraController: 通过标签找到玩家摄像机: {playerCameraTag}");
            }
            else
            {
                // 尝试查找名为 "PlayerCamera" 或包含 "Player" 的摄像机
                Camera[] allCameras = FindObjectsOfType<Camera>();
                foreach (var cam in allCameras)
                {
                    // 排除NPC摄像机
                    if ((cam.name.Contains("Player") || cam.name.Contains("player")) && 
                        !cam.name.Contains("NPC") && !cam.name.Contains("npc"))
                    {
                        playerCamera = cam;
                        Debug.Log($"FusionCameraController: 通过名称找到玩家摄像机: {cam.name}");
                        break;
                    }
                }
            }
        }

        // 查找NPC摄像机
        if (npcCamera == null)
        {
            GameObject npcCamObj = GameObject.FindGameObjectWithTag(npcCameraTag);
            if (npcCamObj != null)
            {
                npcCamera = npcCamObj.GetComponent<Camera>();
                Debug.Log($"FusionCameraController: 通过标签找到NPC摄像机: {npcCameraTag}");
            }
            else
            {
                // 尝试查找名为 "NPCCamera" 或包含 "NPC" 的摄像机
                Camera[] allCameras = FindObjectsOfType<Camera>();
                foreach (var cam in allCameras)
                {
                    if (cam.name.Contains("NPC") || cam.name.Contains("npc") || cam.name.Contains("NPCCamera"))
                    {
                        npcCamera = cam;
                        Debug.Log($"FusionCameraController: 通过名称找到NPC摄像机: {cam.name}");
                        break;
                    }
                }
            }
        }
        
        // 如果还是找不到 NPC 摄像头，且是学生会角色，创建一个
        if (npcCamera == null)
        {
            string roleStr = PlayerPrefs.GetString("PlayerRole", "");
            if (string.IsNullOrEmpty(roleStr))
            {
                roleStr = PlayerPrefs.GetString("Player1Role", "");
                if (string.IsNullOrEmpty(roleStr))
                {
                    roleStr = PlayerPrefs.GetString("Player2Role", "");
                }
            }
            
            if (roleStr == "StudentCouncil" || (localPlayer != null && localPlayer.Role == FusionPlayer.PlayerRole.StudentCouncil))
            {
                GameObject npcCameraObj = new GameObject("NPCCamera");
                npcCamera = npcCameraObj.AddComponent<Camera>();
                npcCameraObj.tag = "MainCamera";
                npcCameraObj.AddComponent<AudioListener>();
                
                // 设置初始位置（在场景中心上方）
                npcCameraObj.transform.position = new Vector3(0, 5, -10);
                npcCameraObj.transform.LookAt(Vector3.zero);
                
                Debug.Log("FusionCameraController: 创建了 NPC 摄像头（因为找不到）");
            }
        }

        Debug.Log($"FusionCameraController: 找到玩家摄像机: {playerCamera != null} ({playerCamera?.name}), NPC摄像机: {npcCamera != null} ({npcCamera?.name})");
    }

    void FindLocalPlayer()
    {
        // 方法1：查找本地玩家的 FusionPlayer
        FusionPlayer[] allPlayers = FindObjectsOfType<FusionPlayer>();
        foreach (var player in allPlayers)
        {
            if (player.Object != null && player.Object.HasInputAuthority)
            {
                localPlayer = player;
                Debug.Log($"FusionCameraController: 找到本地玩家 FusionPlayer，角色: {player.Role}");
                return;
            }
        }

        // 方法2：如果没找到 FusionPlayer，根据 PlayerPrefs 和玩家对象名称查找
        // 玩家对象名称是 npc_csl_00_character_01m_01
        string roleStr = PlayerPrefs.GetString("Player1Role", "");
        if (string.IsNullOrEmpty(roleStr))
        {
            roleStr = PlayerPrefs.GetString("Player2Role", "");
        }
        
        if (string.IsNullOrEmpty(roleStr))
        {
            roleStr = PlayerPrefs.GetString("PlayerRole", "Runner");
        }

        // 查找玩家对象
        GameObject playerObj = GameObject.Find("npc_csl_00_character_01m_01");
        if (playerObj != null)
        {
            // 检查这个对象是否有 PlayerController
            PlayerController pc = playerObj.GetComponent<PlayerController>();
            if (pc != null)
            {
                // 如果角色是 Runner，这个对象应该是玩家
                if (roleStr == "Runner")
                {
                    Debug.Log($"FusionCameraController: 找到玩家对象 {playerObj.name}，角色: Runner");
                    // 玩家摄像机应该在这个对象或其子对象中
                    if (playerCamera == null)
                    {
                        Camera playerCam = playerObj.GetComponentInChildren<Camera>();
                        if (playerCam != null)
                        {
                            playerCamera = playerCam;
                            Debug.Log($"FusionCameraController: 找到玩家摄像机: {playerCam.name}");
                        }
                    }
                }
            }
        }

        // 如果还是没找到，延迟重试
        if (localPlayer == null)
        {
            Debug.LogWarning("FusionCameraController: 未找到本地玩家，延迟重试");
            Invoke(nameof(FindLocalPlayer), 0.5f);
        }
    }

    void SetupCameraForRole()
    {
        // 从 PlayerPrefs 读取角色（优先使用 PlayerRole，这是每个客户端自己的角色）
        string roleStr = PlayerPrefs.GetString("PlayerRole", "");
        
        // 如果 PlayerRole 为空，尝试从 Player1Role 或 Player2Role 读取
        if (string.IsNullOrEmpty(roleStr))
        {
            // 尝试根据本地玩家槽位确定角色
            if (runner != null && runner.LocalPlayer != null)
            {
                int slot = 0;
                foreach (var p in runner.ActivePlayers)
                {
                    if (p == runner.LocalPlayer)
                    {
                        break;
                    }
                    slot++;
                }
                
                if (slot == 0)
                {
                    roleStr = PlayerPrefs.GetString("Player1Role", "");
                }
                else
                {
                    roleStr = PlayerPrefs.GetString("Player2Role", "");
                }
            }
        }
        
        // 如果还是为空，使用默认值
        if (string.IsNullOrEmpty(roleStr))
        {
            roleStr = "Runner";
        }

        // 如果找到了 FusionPlayer，使用它的角色（优先级最高）
        if (localPlayer != null)
        {
            if (localPlayer.Role == FusionPlayer.PlayerRole.Runner)
            {
                roleStr = "Runner";
            }
            else if (localPlayer.Role == FusionPlayer.PlayerRole.StudentCouncil)
            {
                roleStr = "StudentCouncil";
            }
        }

        Debug.Log($"FusionCameraController: 设置摄像机，角色: {roleStr}, PlayerPrefs PlayerRole: {PlayerPrefs.GetString("PlayerRole", "空")}, Player1Role: {PlayerPrefs.GetString("Player1Role", "空")}, Player2Role: {PlayerPrefs.GetString("Player2Role", "空")}");

        // 先禁用所有摄像机
        Camera[] allCameras = FindObjectsOfType<Camera>();
        foreach (var cam in allCameras)
        {
            if (cam != playerCamera && cam != npcCamera)
            {
                cam.enabled = false;
            }
        }

        // 计算显示器编号
        // 重要：在Unity Editor或单显示器情况下，所有摄像头都使用Display 1
        int displayIndex = 1; // 默认使用Display 1
        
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
                // 其他角色：根据玩家槽位确定显示器编号
                if (runner != null && runner.LocalPlayer != null)
                {
                    int slot = 0;
                    foreach (var p in runner.ActivePlayers)
                    {
                        if (p == runner.LocalPlayer)
                        {
                            break;
                        }
                        slot++;
                    }
                    // 非Runner角色：slot + 2 (slot=0 -> Display 2, slot=1 -> Display 3)
                    displayIndex = slot + 2;
                }
                else
                {
                    // 如果无法确定槽位，默认使用Display 2
                    displayIndex = 2;
                }
            }
        }
        else
        {
            // 单显示器或Unity Editor：所有角色都使用Display 1
            displayIndex = 1;
            Debug.Log($"FusionCameraController: 检测到 {displayCount} 个显示器，所有摄像头使用Display 1");
        }

        // 根据角色启用/禁用摄像机
        if (roleStr == "Runner")
        {
            // 玩家角色：启用玩家摄像机，禁用NPC摄像机
            if (playerCamera != null)
            {
                playerCamera.enabled = true;
                playerCamera.gameObject.SetActive(true);
                // 设置为 MainCamera
                playerCamera.tag = "MainCamera";
                // 设置显示器：Runner使用Display 1
                playerCamera.targetDisplay = displayIndex;
                Debug.Log($"FusionCameraController: 启用玩家摄像机: {playerCamera.name}, 显示器: {displayIndex}");
            }
            else
            {
                Debug.LogError("FusionCameraController: 玩家摄像机未找到！");
            }
            
            if (npcCamera != null)
            {
                npcCamera.enabled = false;
                npcCamera.gameObject.SetActive(false);
                Debug.Log($"FusionCameraController: 禁用NPC摄像机: {npcCamera.name}");
            }
        }
        else if (roleStr == "StudentCouncil")
        {
            // 学生会角色：启用NPC摄像机，禁用玩家摄像机
            if (npcCamera != null)
            {
                // 先禁用所有其他摄像机（重用之前声明的 allCameras）
                foreach (var cam in allCameras)
                {
                    if (cam != npcCamera)
                    {
                        cam.enabled = false;
                        cam.gameObject.SetActive(false);
                    }
                }
                
                npcCamera.enabled = true;
                npcCamera.gameObject.SetActive(true);
                // 设置为 MainCamera
                npcCamera.tag = "MainCamera";
                // 设置显示器：其他角色依次往后（2, 3, 4...）
                npcCamera.targetDisplay = displayIndex;
                Debug.Log($"FusionCameraController: 启用NPC摄像机: {npcCamera.name}, 显示器: {displayIndex}");
            }
            else
            {
                Debug.LogError("FusionCameraController: NPC摄像机未找到！学生会玩家将没有视角！");
            }
            
            if (playerCamera != null)
            {
                playerCamera.enabled = false;
                playerCamera.gameObject.SetActive(false);
                Debug.Log($"FusionCameraController: 禁用玩家摄像机: {playerCamera.name}");
            }
        }
        else
        {
            Debug.LogWarning($"FusionCameraController: 未知角色: {roleStr}，默认启用玩家摄像机");
            if (playerCamera != null)
            {
                playerCamera.enabled = true;
                playerCamera.gameObject.SetActive(true);
                playerCamera.tag = "MainCamera";
                playerCamera.targetDisplay = displayIndex;
                Debug.Log($"FusionCameraController: 启用玩家摄像机: {playerCamera.name}, 显示器: {displayIndex}");
            }
        }
    }

    void Update()
    {
        // 定期检查本地玩家是否已找到
        if (localPlayer == null)
        {
            FindLocalPlayer();
            if (localPlayer != null)
            {
                SetupCameraForRole();
            }
        }
        
        // 如果是学生会角色，让NPC摄像机跟随当前控制的NPC
        if (localPlayer != null && localPlayer.Role == FusionPlayer.PlayerRole.StudentCouncil)
        {
            UpdateNPCCameraFollow();
        }
    }
    
    void UpdateNPCCameraFollow()
    {
        if (npcCamera == null || localPlayer == null) return;
        
        // 确保摄像头是激活的
        if (!npcCamera.enabled || !npcCamera.gameObject.activeSelf)
        {
            npcCamera.enabled = true;
            npcCamera.gameObject.SetActive(true);
            npcCamera.tag = "MainCamera";
            Debug.Log("FusionCameraController: 重新启用NPC摄像头");
        }
        
        FusionNPC targetNPC = null;
        
        // 方法1：使用 localPlayer 的缓存 NPC 列表（更可靠）
        if (localPlayer.ControlledNPCIndex >= 0)
        {
            // 通过反射或直接访问 cachedNPCs（如果可能）
            // 或者通过名称查找
            string[] knownNPCNames = { "Student Union 1", "Student Union 2", "Student Union 3", "Student Union 4" };
            if (localPlayer.ControlledNPCIndex < knownNPCNames.Length)
            {
                string targetNPCName = knownNPCNames[localPlayer.ControlledNPCIndex];
                GameObject npcObj = GameObject.Find(targetNPCName);
                if (npcObj != null)
                {
                    targetNPC = npcObj.GetComponent<FusionNPC>();
                }
            }
        }
        
        // 方法2：如果方法1失败，查找所有 NPC 并过滤
        if (targetNPC == null)
        {
            FusionNPC[] npcs = FindObjectsOfType<FusionNPC>();
            foreach (var npc in npcs)
            {
                if (npc != null && npc.gameObject != null && npc.gameObject.activeSelf)
                {
                    string objName = npc.gameObject.name;
                    // 过滤掉 NPCManager
                    if (objName.Contains("NPCManager")) continue;
                    
                    // 优先选择名称包含 "Student Union" 的 NPC
                    if (objName.Contains("Student Union") || objName.Contains("StudentUnion"))
                    {
                        targetNPC = npc;
                        break;
                    }
                }
            }
            
            // 如果还是没找到，使用第一个非 NPCManager 的 NPC
            if (targetNPC == null)
            {
                FusionNPC[] allNPCs = FindObjectsOfType<FusionNPC>();
                foreach (var npc in allNPCs)
                {
                    if (npc != null && npc.gameObject != null && npc.gameObject.activeSelf)
                    {
                        if (!npc.gameObject.name.Contains("NPCManager"))
                        {
                            targetNPC = npc;
                            break;
                        }
                    }
                }
            }
        }
        
        if (targetNPC != null && targetNPC.gameObject != null && targetNPC.gameObject.activeSelf)
        {
            // 如果切换了NPC，更新currentControlledNPC
            if (currentControlledNPC != targetNPC)
            {
                currentControlledNPC = targetNPC;
                Debug.Log($"FusionCameraController: 切换跟随NPC: {targetNPC.gameObject.name}");
            }
            
            // 计算摄像机位置（跟随NPC，保持一定偏移）
            // 使用NPC的forward方向作为参考，摄像机在NPC后方
            Vector3 offset = targetNPC.transform.TransformDirection(cameraOffset);
            Vector3 targetPosition = targetNPC.transform.position + offset;
            
            // 平滑移动摄像机
            npcCamera.transform.position = Vector3.Lerp(npcCamera.transform.position, targetPosition, Time.deltaTime * 5f);
            
            // 让摄像机看向NPC（稍微向上看，避免视角太低）
            Vector3 lookTarget = targetNPC.transform.position + Vector3.up * 1.5f;
            Vector3 lookDirection = lookTarget - npcCamera.transform.position;
            if (lookDirection.magnitude > 0.1f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
                npcCamera.transform.rotation = Quaternion.Slerp(npcCamera.transform.rotation, targetRotation, Time.deltaTime * 5f);
            }
        }
        else
        {
            // 如果找不到 NPC，至少确保摄像头在场景中心上方
            if (npcCamera.transform.position == Vector3.zero || npcCamera.transform.position.y < 1f)
            {
                npcCamera.transform.position = new Vector3(0, 5, -10);
                npcCamera.transform.LookAt(Vector3.zero);
                Debug.Log("FusionCameraController: 未找到NPC，设置摄像头到默认位置");
            }
        }
    }
}
}
