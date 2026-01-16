using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 自动链接联机大厅UI引用
/// </summary>
public class AutoLinkMultiplayerUI
{
    [MenuItem("Tools/自动设置/自动链接联机大厅UI引用")]
    public static void LinkMultiplayerLobbyUI()
    {
        // 检查是否在场景中
        if (EditorSceneManager.GetActiveScene().name == null)
        {
            EditorUtility.DisplayDialog("错误", "请先打开联机大厅场景（online.unity）", "确定");
            return;
        }
        
        // 查找MultiplayerLobbyController
        MultiplayerLobbyController controller = Object.FindObjectOfType<MultiplayerLobbyController>();
        if (controller == null)
        {
            EditorUtility.DisplayDialog("错误", "未找到MultiplayerLobbyController组件！", "确定");
            return;
        }
        
        SerializedObject so = new SerializedObject(controller);
        int linkedCount = 0;
        
        // 查找并设置状态文字
        Text statusText = GameObject.Find("StatusText")?.GetComponent<Text>();
        if (statusText != null)
        {
            so.FindProperty("statusText").objectReferenceValue = statusText;
            linkedCount++;
            Debug.Log("已链接 statusText");
        }
        
        // 查找并设置代跑者按钮
        Button runnerButton = GameObject.Find("RunnerButton")?.GetComponent<Button>();
        if (runnerButton == null)
        {
            // 尝试在LeftPlayerPanel中查找
            Transform leftPanel = GameObject.Find("LeftPlayerPanel")?.transform;
            if (leftPanel != null)
            {
                runnerButton = leftPanel.Find("RunnerButton")?.GetComponent<Button>();
            }
        }
        if (runnerButton != null)
        {
            so.FindProperty("runnerButton").objectReferenceValue = runnerButton;
            linkedCount++;
            Debug.Log("已链接 runnerButton");
        }
        
        // 查找并设置学生会按钮
        Button studentCouncilButton = GameObject.Find("StudentCouncilButton")?.GetComponent<Button>();
        if (studentCouncilButton == null)
        {
            // 尝试在RightPlayerPanel中查找
            Transform rightPanel = GameObject.Find("RightPlayerPanel")?.transform;
            if (rightPanel != null)
            {
                studentCouncilButton = rightPanel.Find("StudentCouncilButton")?.GetComponent<Button>();
            }
        }
        if (studentCouncilButton != null)
        {
            so.FindProperty("studentCouncilButton").objectReferenceValue = studentCouncilButton;
            linkedCount++;
            Debug.Log("已链接 studentCouncilButton");
        }
        
        // 查找并设置代跑者用户名
        Text runnerUsername = GameObject.Find("RunnerUsernameText")?.GetComponent<Text>();
        if (runnerUsername == null)
        {
            Transform leftPanel = GameObject.Find("LeftPlayerPanel")?.transform;
            if (leftPanel != null)
            {
                runnerUsername = leftPanel.Find("RunnerUsernameText")?.GetComponent<Text>();
            }
        }
        if (runnerUsername != null)
        {
            so.FindProperty("runnerUsernameText").objectReferenceValue = runnerUsername;
            linkedCount++;
            Debug.Log("已链接 runnerUsernameText");
        }
        
        // 查找并设置学生会用户名
        Text studentCouncilUsername = GameObject.Find("StudentCouncilUsernameText")?.GetComponent<Text>();
        if (studentCouncilUsername == null)
        {
            Transform rightPanel = GameObject.Find("RightPlayerPanel")?.transform;
            if (rightPanel != null)
            {
                studentCouncilUsername = rightPanel.Find("StudentCouncilUsernameText")?.GetComponent<Text>();
            }
        }
        if (studentCouncilUsername != null)
        {
            so.FindProperty("studentCouncilUsernameText").objectReferenceValue = studentCouncilUsername;
            linkedCount++;
            Debug.Log("已链接 studentCouncilUsernameText");
        }
        
        // 查找并设置代跑者图片占位符
        Image runnerImage = GameObject.Find("RunnerImagePlaceholder")?.GetComponent<Image>();
        if (runnerImage == null)
        {
            Transform leftPanel = GameObject.Find("LeftPlayerPanel")?.transform;
            if (leftPanel != null)
            {
                runnerImage = leftPanel.Find("RunnerImagePlaceholder")?.GetComponent<Image>();
            }
        }
        if (runnerImage != null)
        {
            so.FindProperty("runnerImagePlaceholder").objectReferenceValue = runnerImage;
            linkedCount++;
            Debug.Log("已链接 runnerImagePlaceholder");
        }
        
        // 查找并设置学生会图片占位符
        Image studentCouncilImage = GameObject.Find("StudentCouncilImagePlaceholder")?.GetComponent<Image>();
        if (studentCouncilImage == null)
        {
            Transform rightPanel = GameObject.Find("RightPlayerPanel")?.transform;
            if (rightPanel != null)
            {
                studentCouncilImage = rightPanel.Find("StudentCouncilImagePlaceholder")?.GetComponent<Image>();
            }
        }
        if (studentCouncilImage != null)
        {
            so.FindProperty("studentCouncilImagePlaceholder").objectReferenceValue = studentCouncilImage;
            linkedCount++;
            Debug.Log("已链接 studentCouncilImagePlaceholder");
        }
        
        // 查找并设置开始游戏按钮
        Button startGameButton = GameObject.Find("StartGameButton")?.GetComponent<Button>();
        if (startGameButton == null)
        {
            Transform bottomPanel = GameObject.Find("BottomPanel")?.transform;
            if (bottomPanel != null)
            {
                startGameButton = bottomPanel.Find("StartGameButton")?.GetComponent<Button>();
            }
        }
        if (startGameButton != null)
        {
            so.FindProperty("startGameButton").objectReferenceValue = startGameButton;
            linkedCount++;
            Debug.Log("已链接 startGameButton");
        }
        
        // 查找并设置返回按钮
        Button returnButton = GameObject.Find("ReturnButton")?.GetComponent<Button>();
        if (returnButton == null)
        {
            Transform bottomPanel = GameObject.Find("BottomPanel")?.transform;
            if (bottomPanel != null)
            {
                returnButton = bottomPanel.Find("ReturnButton")?.GetComponent<Button>();
            }
        }
        if (returnButton != null)
        {
            so.FindProperty("returnButton").objectReferenceValue = returnButton;
            linkedCount++;
            Debug.Log("已链接 returnButton");
        }
        
        so.ApplyModifiedProperties();
        
        // 保存场景
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        
        EditorUtility.DisplayDialog("完成", $"已自动链接 {linkedCount} 个UI引用！\n\n请检查Inspector确认所有引用都已正确设置。", "确定");
        Debug.Log($"自动链接完成，共链接 {linkedCount} 个UI引用");
    }
    
    [MenuItem("Tools/自动设置/自动链接联机选择UI引用")]
    public static void LinkMultiplayerMenuUI()
    {
        // 检查是否在场景中
        if (EditorSceneManager.GetActiveScene().name == null)
        {
            EditorUtility.DisplayDialog("错误", "请先打开联机选择场景（choice.unity）", "确定");
            return;
        }
        
        // 查找MultiplayerMenuController
        MultiplayerMenuController controller = Object.FindObjectOfType<MultiplayerMenuController>();
        if (controller == null)
        {
            EditorUtility.DisplayDialog("错误", "未找到MultiplayerMenuController组件！", "确定");
            return;
        }
        
        SerializedObject so = new SerializedObject(controller);
        int linkedCount = 0;
        
        // 查找并设置房间号输入框
        InputField roomCodeInput = GameObject.Find("RoomCodeInput")?.GetComponent<InputField>();
        if (roomCodeInput == null)
        {
            Transform panel = GameObject.Find("MultiplayerPanel")?.transform;
            if (panel != null)
            {
                roomCodeInput = panel.Find("RoomCodeInput")?.GetComponent<InputField>();
            }
        }
        if (roomCodeInput != null)
        {
            so.FindProperty("roomCodeInput").objectReferenceValue = roomCodeInput;
            linkedCount++;
            Debug.Log("已链接 roomCodeInput");
        }
        
        // 查找并设置创建房间按钮
        Button createRoomButton = GameObject.Find("CreateRoomButton")?.GetComponent<Button>();
        if (createRoomButton == null)
        {
            Transform panel = GameObject.Find("MultiplayerPanel")?.transform;
            if (panel != null)
            {
                createRoomButton = panel.Find("CreateRoomButton")?.GetComponent<Button>();
            }
        }
        if (createRoomButton != null)
        {
            so.FindProperty("createRoomButton").objectReferenceValue = createRoomButton;
            linkedCount++;
            Debug.Log("已链接 createRoomButton");
        }
        
        // 查找并设置加入房间按钮
        Button joinRoomButton = GameObject.Find("JoinRoomButton")?.GetComponent<Button>();
        if (joinRoomButton == null)
        {
            Transform panel = GameObject.Find("MultiplayerPanel")?.transform;
            if (panel != null)
            {
                joinRoomButton = panel.Find("JoinRoomButton")?.GetComponent<Button>();
            }
        }
        if (joinRoomButton != null)
        {
            so.FindProperty("joinRoomButton").objectReferenceValue = joinRoomButton;
            linkedCount++;
            Debug.Log("已链接 joinRoomButton");
        }
        
        // 查找并设置返回按钮
        Button returnButton = GameObject.Find("ReturnButton")?.GetComponent<Button>();
        if (returnButton == null)
        {
            Transform panel = GameObject.Find("MultiplayerPanel")?.transform;
            if (panel != null)
            {
                returnButton = panel.Find("ReturnButton")?.GetComponent<Button>();
            }
        }
        if (returnButton != null)
        {
            so.FindProperty("returnButton").objectReferenceValue = returnButton;
            linkedCount++;
            Debug.Log("已链接 returnButton");
        }
        
        // 查找并设置消息文本
        Text messageText = GameObject.Find("MessageText")?.GetComponent<Text>();
        if (messageText == null)
        {
            Transform panel = GameObject.Find("MultiplayerPanel")?.transform;
            if (panel != null)
            {
                messageText = panel.Find("MessageText")?.GetComponent<Text>();
            }
        }
        if (messageText != null)
        {
            so.FindProperty("messageText").objectReferenceValue = messageText;
            linkedCount++;
            Debug.Log("已链接 messageText");
        }
        
        so.ApplyModifiedProperties();
        
        // 保存场景
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        
        EditorUtility.DisplayDialog("完成", $"已自动链接 {linkedCount} 个UI引用！\n\n请检查Inspector确认所有引用都已正确设置。", "确定");
        Debug.Log($"自动链接完成，共链接 {linkedCount} 个UI引用");
    }
}
