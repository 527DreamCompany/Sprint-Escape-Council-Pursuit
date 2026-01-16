using UnityEngine;
using FusionGame;

/// <summary>
/// 本地NPC摄像头控制器 - 不依赖网络，让学生会玩家控制NPC视角
/// </summary>
public class LocalNPCCameraController : MonoBehaviour
{
    [Header("摄像头设置")]
    public Camera npcCamera;
    public KeyCode switchNPCKey = KeyCode.C;
    
    [Header("摄像头跟随")]
    public Vector3 cameraOffset = new Vector3(0, 2, -5);
    public float followSpeed = 5f;
    public float rotationSpeed = 5f;
    
    private GameObject[] availableNPCs;
    private int currentNPCIndex = 0;
    private GameObject currentNPC;
    private bool isStudentCouncil = false;
    public LocalNPCController npcController; // 引用本地NPC控制器（public以便外部设置）
    
    void Start()
    {
        // 延迟检查角色，确保 PlayerPrefs 已经保存
        StartCoroutine(InitializeWithDelay());
    }
    
    System.Collections.IEnumerator InitializeWithDelay()
    {
        // 等待几帧，确保 PlayerPrefs 已经保存
        yield return new WaitForSeconds(0.5f);
        
        // 多次尝试读取角色
        int maxAttempts = 10;
        int attempt = 0;
        string roleStr = "";
        
        while (attempt < maxAttempts && string.IsNullOrEmpty(roleStr))
        {
            roleStr = PlayerPrefs.GetString("PlayerRole", "");
            if (string.IsNullOrEmpty(roleStr))
            {
                roleStr = PlayerPrefs.GetString("Player1Role", "");
                if (string.IsNullOrEmpty(roleStr))
                {
                    roleStr = PlayerPrefs.GetString("Player2Role", "");
                }
            }
            
            if (string.IsNullOrEmpty(roleStr))
            {
                attempt++;
                yield return new WaitForSeconds(0.1f);
            }
        }
        
        // 如果还是找不到，尝试从 FusionPlayer 读取
        if (string.IsNullOrEmpty(roleStr))
        {
            FusionPlayer localPlayer = FindObjectOfType<FusionPlayer>();
            if (localPlayer != null && localPlayer.Object != null && localPlayer.Object.HasInputAuthority)
            {
                if (localPlayer.Role == FusionPlayer.PlayerRole.StudentCouncil)
                {
                    roleStr = "StudentCouncil";
                    Debug.Log("LocalNPCCameraController: 从 FusionPlayer 读取角色: StudentCouncil");
                }
                else
                {
                    roleStr = "Runner";
                    Debug.Log("LocalNPCCameraController: 从 FusionPlayer 读取角色: Runner");
                }
            }
        }
        
        isStudentCouncil = (roleStr == "StudentCouncil");
        
        Debug.Log($"LocalNPCCameraController: 角色检查完成 - roleStr: {roleStr}, isStudentCouncil: {isStudentCouncil}");
        
        if (!isStudentCouncil)
        {
            // 不是学生会角色，禁用此脚本
            enabled = false;
            yield break;
        }
        
        // 延迟初始化摄像头和NPC列表
        yield return new WaitForSeconds(0.2f);
        
        // 查找或创建NPC摄像头
        if (npcCamera == null)
        {
            GameObject npcCamObj = GameObject.Find("NPCCamera");
            if (npcCamObj == null)
            {
                npcCamObj = new GameObject("NPCCamera");
                npcCamera = npcCamObj.AddComponent<Camera>();
                npcCamObj.tag = "MainCamera";
                npcCamObj.AddComponent<AudioListener>();
                Debug.Log("LocalNPCCameraController: 创建了新的NPCCamera");
            }
            else
            {
                npcCamera = npcCamObj.GetComponent<Camera>();
                if (npcCamera == null)
                {
                    npcCamera = npcCamObj.AddComponent<Camera>();
                }
                Debug.Log("LocalNPCCameraController: 找到现有的NPCCamera");
            }
        }
        
        // 设置Display（多显示器时使用2/3/4）
        int displayCount = Display.displays.Length;
        if (displayCount > 1)
        {
            // 根据Player1Role/Player2Role确定Display
            string player1Role = PlayerPrefs.GetString("Player1Role", "");
            string player2Role = PlayerPrefs.GetString("Player2Role", "");
            
            int displayIndex = 2; // 默认Display 2
            
            // 核心修复：根据当前玩家是Player1还是Player2来确定Display
            // 如果roleStr匹配Player1Role，说明是Player1，使用Display 2
            // 如果roleStr匹配Player2Role，说明是Player2，使用Display 3
            if (roleStr == "StudentCouncil")
            {
                if (roleStr == player1Role)
                {
                    displayIndex = 2; // Player1且是学生会 -> Display 2
                }
                else if (roleStr == player2Role)
                {
                    displayIndex = 3; // Player2且是学生会 -> Display 3
                }
                else
                {
                    // 如果无法确定，尝试通过FusionPlayer判断
                    FusionPlayer localPlayer = FindObjectOfType<FusionPlayer>();
                    if (localPlayer != null && localPlayer.Object != null && localPlayer.Object.HasInputAuthority)
                    {
                        // 通过InputAuthority判断槽位
                        int slot = 0;
                        foreach (var p in localPlayer.Object.Runner.ActivePlayers)
                        {
                            if (p == localPlayer.Object.Runner.LocalPlayer)
                            {
                                break;
                            }
                            slot++;
                        }
                        displayIndex = slot == 0 ? 2 : 3; // slot 0 -> Display 2, slot 1 -> Display 3
                    }
                }
            }
            
            npcCamera.targetDisplay = displayIndex;
            Debug.Log($"LocalNPCCameraController: 学生会角色，设置摄像头到Display {displayIndex}");
        }
        else
        {
            // 单显示器，使用Display 1
            npcCamera.targetDisplay = 1;
            Debug.Log("LocalNPCCameraController: 单显示器，使用Display 1");
        }
        
        // 启用NPC摄像头，禁用其他摄像头
        Camera[] allCameras = FindObjectsOfType<Camera>();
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
        npcCamera.tag = "MainCamera";
        
        // 查找本地NPC控制器（可能在同一个GameObject上）
        if (npcController == null)
        {
            npcController = GetComponent<LocalNPCController>();
        }
        if (npcController == null)
        {
            npcController = FindObjectOfType<LocalNPCController>();
        }
        
        // 延迟初始化NPC列表（确保场景对象都已加载）
        yield return new WaitForSeconds(0.2f);
        
        // 初始化NPC列表（多次尝试）
        int npcAttempts = 0;
        while ((availableNPCs == null || availableNPCs.Length == 0) && npcAttempts < 10)
        {
            RefreshNPCList();
            if (availableNPCs == null || availableNPCs.Length == 0)
            {
                npcAttempts++;
                yield return new WaitForSeconds(0.2f);
            }
        }
        
        // 如果本地NPC控制器存在，使用它控制的NPC
        if (npcController != null)
        {
            // 等待一帧，让LocalNPCController初始化完成
            yield return StartCoroutine(WaitForNPCController());
        }
        else
        {
            // 立即切换到第一个NPC
            if (availableNPCs != null && availableNPCs.Length > 0)
            {
                SwitchToNPC(0);
                Debug.Log($"LocalNPCCameraController: 初始化完成，跟随NPC: {availableNPCs[0].name}");
            }
            else
            {
                Debug.LogError("LocalNPCCameraController: 初始化失败，未找到任何可用的NPC！");
            }
        }
    }
    
    void Update()
    {
        // 核心修改：添加本地玩家校验（确保只有本地StudentCouncil玩家的摄像头才跟随）
        if (!isStudentCouncil || npcCamera == null) return;
        
        // 检查是否是本地StudentCouncil玩家
        FusionPlayer localPlayer = FindObjectOfType<FusionPlayer>();
        if (localPlayer != null && localPlayer.Object != null)
        {
            // 只有本地玩家（HasInputAuthority）且是StudentCouncil角色才跟随
            if (!localPlayer.Object.HasInputAuthority || localPlayer.Role != FusionPlayer.PlayerRole.StudentCouncil)
            {
                return; // 不是本地StudentCouncil玩家，不跟随
            }
        }
        
        // 如果本地NPC控制器存在，使用它控制的NPC（不自己切换）
        if (npcController != null)
        {
            GameObject controlledNPC = npcController.GetCurrentNPC();
            if (controlledNPC != currentNPC)
            {
                currentNPC = controlledNPC;
                currentNPCIndex = npcController.GetCurrentNPCIndex();
            }
        }
        else
        {
            // 如果没有本地NPC控制器，自己处理切换
            if (Input.GetKeyDown(switchNPCKey))
            {
                SwitchToNextNPC();
            }
        }
        
        // 更新摄像头位置
        if (currentNPC != null)
        {
            UpdateCameraPosition();
        }
    }
    
    void RefreshNPCList()
    {
        // 查找所有Student Union NPC（使用多种方法）
        string[] npcNames = { "Student Union 1", "Student Union 2", "Student Union 3", "Student Union 4" };
        System.Collections.Generic.List<GameObject> npcList = new System.Collections.Generic.List<GameObject>();
        
        // 方法1：直接通过名称查找
        foreach (string npcName in npcNames)
        {
            GameObject npc = GameObject.Find(npcName);
            if (npc != null && npc.activeSelf)
            {
                if (!npcList.Contains(npc))
                {
                    npcList.Add(npc);
                    Debug.Log($"LocalNPCCameraController: 通过名称找到NPC: {npcName}");
                }
            }
        }
        
        // 方法2：如果没找到，尝试通过根对象查找
        if (npcList.Count == 0)
        {
            GameObject[] allObjects = FindObjectsOfType<GameObject>();
            foreach (GameObject obj in allObjects)
            {
                if (obj != null && obj.activeSelf)
                {
                    foreach (string npcName in npcNames)
                    {
                        if (obj.name.Contains(npcName) || obj.name == npcName)
                        {
                            if (!npcList.Contains(obj))
                            {
                                npcList.Add(obj);
                                Debug.Log($"LocalNPCCameraController: 通过搜索找到NPC: {obj.name}");
                            }
                        }
                    }
                }
            }
        }
        
        // 方法3：通过 FusionNPC 组件查找
        if (npcList.Count == 0)
        {
            FusionNPC[] fusionNPCs = FindObjectsOfType<FusionNPC>();
            foreach (FusionNPC fnpc in fusionNPCs)
            {
                if (fnpc != null && fnpc.gameObject != null && fnpc.gameObject.activeSelf)
                {
                    string objName = fnpc.gameObject.name;
                    foreach (string npcName in npcNames)
                    {
                        if (objName.Contains(npcName) || objName == npcName)
                        {
                            if (!npcList.Contains(fnpc.gameObject))
                            {
                                npcList.Add(fnpc.gameObject);
                                Debug.Log($"LocalNPCCameraController: 通过FusionNPC找到NPC: {objName}");
                            }
                        }
                    }
                }
            }
        }
        
        availableNPCs = npcList.ToArray();
        Debug.Log($"LocalNPCCameraController: 总共找到 {availableNPCs.Length} 个可用的NPC");
        
        // 如果还是没找到，输出调试信息
        if (availableNPCs.Length == 0)
        {
            Debug.LogWarning("LocalNPCCameraController: 未找到任何NPC，场景中可能还没有加载NPC对象");
        }
    }
    
    void SwitchToNextNPC()
    {
        if (availableNPCs == null || availableNPCs.Length == 0)
        {
            RefreshNPCList();
        }
        
        if (availableNPCs == null || availableNPCs.Length == 0)
        {
            Debug.LogWarning("LocalNPCCameraController: 没有可用的NPC");
            return;
        }
        
        currentNPCIndex = (currentNPCIndex + 1) % availableNPCs.Length;
        SwitchToNPC(currentNPCIndex);
    }
    
    void SwitchToNPC(int index)
    {
        if (availableNPCs == null || index < 0 || index >= availableNPCs.Length)
        {
            return;
        }
        
        currentNPC = availableNPCs[index];
        currentNPCIndex = index;
        
        if (currentNPC != null)
        {
            // 立即设置摄像头位置
            Vector3 npcPos = currentNPC.transform.position;
            Vector3 cameraPos = npcPos + currentNPC.transform.TransformDirection(cameraOffset);
            npcCamera.transform.position = cameraPos;
            npcCamera.transform.LookAt(npcPos + Vector3.up * 1.5f);
            
            Debug.Log($"LocalNPCCameraController: 切换到NPC: {currentNPC.name}");
        }
    }
    
    void UpdateCameraPosition()
    {
        if (currentNPC == null || npcCamera == null) return;
        
        // 计算目标位置
        Vector3 npcPos = currentNPC.transform.position;
        Vector3 offset = currentNPC.transform.TransformDirection(cameraOffset);
        Vector3 targetPosition = npcPos + offset;
        
        // 平滑移动摄像头
        npcCamera.transform.position = Vector3.Lerp(npcCamera.transform.position, targetPosition, Time.deltaTime * followSpeed);
        
        // 让摄像头看向NPC
        Vector3 lookTarget = npcPos + Vector3.up * 1.5f;
        Vector3 lookDirection = lookTarget - npcCamera.transform.position;
        if (lookDirection.magnitude > 0.1f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
            npcCamera.transform.rotation = Quaternion.Slerp(npcCamera.transform.rotation, targetRotation, Time.deltaTime * rotationSpeed);
        }
    }
    
    System.Collections.IEnumerator WaitForNPCController()
    {
        // 等待一帧，让LocalNPCController初始化完成
        yield return null;
        
        if (npcController != null)
        {
            currentNPC = npcController.GetCurrentNPC();
            if (currentNPC != null)
            {
                currentNPCIndex = npcController.GetCurrentNPCIndex();
                // 立即设置摄像头位置
                Vector3 npcPos = currentNPC.transform.position;
                Vector3 cameraPos = npcPos + currentNPC.transform.TransformDirection(cameraOffset);
                npcCamera.transform.position = cameraPos;
                npcCamera.transform.LookAt(npcPos + Vector3.up * 1.5f);
                Debug.Log($"LocalNPCCameraController: 已关联到LocalNPCController，跟随NPC: {currentNPC.name}");
            }
        }
    }
    
    // 当ControlledNPCIndex通过网络同步变化时调用
    public void OnControlledNPCChanged(int newIndex)
    {
        FileLogger.Log($"[关键] LocalNPCCameraController: ControlledNPCIndex变化={newIndex}");
        Debug.Log($"[关键] LocalNPCCameraController: ControlledNPCIndex变化={newIndex}");
        
        // 先刷新NPC列表（从FusionPlayer获取）
        RefreshNPCList();
        
        // 根据newIndex找到对应的NPC
        if (newIndex >= 0 && newIndex < availableNPCs.Length && availableNPCs[newIndex] != null)
        {
            currentNPC = availableNPCs[newIndex];
            currentNPCIndex = newIndex;
            FileLogger.Log($"[关键] 摄像头切换: 索引={newIndex}, NPC={currentNPC.name}");
            Debug.Log($"[关键] 摄像头切换: 索引={newIndex}, NPC={currentNPC.name}");
            
            // 更新摄像头位置
            UpdateCameraPosition();
        }
        else
        {
            FileLogger.Log($"[关键] 摄像头切换失败: 索引={newIndex}无效, NPC数量={availableNPCs?.Length ?? 0}");
            Debug.LogWarning($"[关键] 摄像头切换失败: 索引={newIndex}无效, NPC数量={availableNPCs?.Length ?? 0}");
        }
    }
}
