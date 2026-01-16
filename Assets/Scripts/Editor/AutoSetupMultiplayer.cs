using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// 自动设置联机功能的所有配置
/// </summary>
public class AutoSetupMultiplayer
{
    // 音频文件路径
    private const string BUTTON_CLICK_SOUND_PATH = "Assets/music/Casual Game Sounds U6/CasualGameSounds/DM-CGS-01.wav";
    private const string PAGE_SWITCH_SOUND_PATH = "Assets/music/Casual Game Sounds U6/CasualGameSounds/DM-CGS-26.wav";
    private const string MENU_BGM_PATH = "Assets/music/BGM1.mp3";
    
    [MenuItem("Tools/自动设置/一键设置联机功能")]
    public static void SetupAllMultiplayer()
    {
        Debug.Log("开始自动设置联机功能...");
        
        // 1. 设置主菜单场景
        SetupMainMenuScene();
        
        // 2. 设置联机选择场景
        SetupChoiceScene();
        
        // 3. 设置联机大厅场景
        SetupOnlineScene();
        
        // 4. 设置MusicManager
        SetupMusicManager();
        
        EditorUtility.DisplayDialog("完成", "联机功能设置完成！\n\n已设置：\n1. 主菜单多人游戏按钮\n2. 联机选择场景音频\n3. 联机大厅场景音频\n4. MusicManager背景音乐", "确定");
        
        Debug.Log("联机功能设置完成！");
    }
    
    /// <summary>
    /// 设置主菜单场景
    /// </summary>
    static void SetupMainMenuScene()
    {
        string scenePath = "Assets/Olympic_Stadium/start.unity";
        if (!System.IO.File.Exists(scenePath))
        {
            Debug.LogWarning($"主菜单场景不存在: {scenePath}");
            return;
        }
        
        EditorSceneManager.OpenScene(scenePath);
        Debug.Log("已打开主菜单场景");
        
        // 查找MenuController
        MenuController menuController = Object.FindObjectOfType<MenuController>();
        if (menuController == null)
        {
            Debug.LogWarning("未找到MenuController，跳过主菜单设置");
            return;
        }
        
        // 设置场景名称
        SerializedObject so = new SerializedObject(menuController);
        so.FindProperty("multiplayerSceneName").stringValue = "choice";
        so.ApplyModifiedProperties();
        Debug.Log("已设置主菜单场景的multiplayerSceneName = choice");
        
        // 查找多人游戏按钮（SettingsButton (1)）
        GameObject multiplayerButtonObj = GameObject.Find("SettingsButton (1)");
        if (multiplayerButtonObj != null)
        {
            UnityEngine.UI.Button multiplayerButton = multiplayerButtonObj.GetComponent<UnityEngine.UI.Button>();
            if (multiplayerButton != null)
            {
                so.FindProperty("multiplayerButton").objectReferenceValue = multiplayerButton;
                so.ApplyModifiedProperties();
                Debug.Log("已设置主菜单的多人游戏按钮引用");
            }
        }
        else
        {
            Debug.LogWarning("未找到SettingsButton (1)，请在Inspector中手动设置");
        }
        
        // 设置音频
        AudioClip buttonClickSound = AssetDatabase.LoadAssetAtPath<AudioClip>(BUTTON_CLICK_SOUND_PATH);
        AudioClip pageSwitchSound = AssetDatabase.LoadAssetAtPath<AudioClip>(PAGE_SWITCH_SOUND_PATH);
        
        if (buttonClickSound != null)
        {
            so.FindProperty("buttonClickSound").objectReferenceValue = buttonClickSound;
        }
        if (pageSwitchSound != null)
        {
            so.FindProperty("pageSwitchSound").objectReferenceValue = pageSwitchSound;
        }
        so.ApplyModifiedProperties();
        Debug.Log("已设置主菜单音频");
        
        // 确保MusicManager存在
        EnsureMusicManagerInScene();
        
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("主菜单场景设置完成并已保存");
    }
    
    /// <summary>
    /// 设置联机选择场景
    /// </summary>
    static void SetupChoiceScene()
    {
        string scenePath = "Assets/Olympic_Stadium/choice.unity";
        if (!System.IO.File.Exists(scenePath))
        {
            Debug.LogWarning($"联机选择场景不存在: {scenePath}");
            return;
        }
        
        EditorSceneManager.OpenScene(scenePath);
        Debug.Log("已打开联机选择场景");
        
        // 查找MultiplayerMenuController
        MultiplayerMenuController controller = Object.FindObjectOfType<MultiplayerMenuController>();
        if (controller == null)
        {
            Debug.LogWarning("未找到MultiplayerMenuController，跳过联机选择场景设置");
            return;
        }
        
        // 设置场景名称
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("menuSceneName").stringValue = "start";
        so.FindProperty("lobbySceneName").stringValue = "online";
        so.ApplyModifiedProperties();
        Debug.Log("已设置联机选择场景的场景名称");
        
        // 设置音频
        AudioClip buttonClickSound = AssetDatabase.LoadAssetAtPath<AudioClip>(BUTTON_CLICK_SOUND_PATH);
        AudioClip pageSwitchSound = AssetDatabase.LoadAssetAtPath<AudioClip>(PAGE_SWITCH_SOUND_PATH);
        
        if (buttonClickSound != null)
        {
            so.FindProperty("buttonClickSound").objectReferenceValue = buttonClickSound;
        }
        if (pageSwitchSound != null)
        {
            so.FindProperty("pageSwitchSound").objectReferenceValue = pageSwitchSound;
        }
        so.ApplyModifiedProperties();
        Debug.Log("已设置联机选择场景音频");
        
        // 确保MusicManager存在
        EnsureMusicManagerInScene();
        
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("联机选择场景设置完成并已保存");
    }
    
    /// <summary>
    /// 设置联机大厅场景
    /// </summary>
    static void SetupOnlineScene()
    {
        string scenePath = "Assets/Olympic_Stadium/online.unity";
        if (!System.IO.File.Exists(scenePath))
        {
            Debug.LogWarning($"联机大厅场景不存在: {scenePath}");
            return;
        }
        
        EditorSceneManager.OpenScene(scenePath);
        Debug.Log("已打开联机大厅场景");
        
        // 查找MultiplayerLobbyController
        MultiplayerLobbyController controller = Object.FindObjectOfType<MultiplayerLobbyController>();
        if (controller == null)
        {
            Debug.LogWarning("未找到MultiplayerLobbyController，跳过联机大厅场景设置");
            return;
        }
        
        // 设置场景名称
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("menuSceneName").stringValue = "start";
        so.FindProperty("gameSceneName").stringValue = "GameScene";
        so.ApplyModifiedProperties();
        Debug.Log("已设置联机大厅场景的场景名称");
        
        // 设置音频
        AudioClip buttonClickSound = AssetDatabase.LoadAssetAtPath<AudioClip>(BUTTON_CLICK_SOUND_PATH);
        AudioClip pageSwitchSound = AssetDatabase.LoadAssetAtPath<AudioClip>(PAGE_SWITCH_SOUND_PATH);
        
        if (buttonClickSound != null)
        {
            so.FindProperty("buttonClickSound").objectReferenceValue = buttonClickSound;
        }
        if (pageSwitchSound != null)
        {
            so.FindProperty("pageSwitchSound").objectReferenceValue = pageSwitchSound;
        }
        so.ApplyModifiedProperties();
        Debug.Log("已设置联机大厅场景音频");
        
        // 确保MusicManager存在
        EnsureMusicManagerInScene();
        
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("联机大厅场景设置完成并已保存");
    }
    
    /// <summary>
    /// 设置MusicManager
    /// </summary>
    static void SetupMusicManager()
    {
        // 尝试在主菜单场景中设置
        string scenePath = "Assets/Olympic_Stadium/start.unity";
        if (System.IO.File.Exists(scenePath))
        {
            EditorSceneManager.OpenScene(scenePath);
            
            MusicManager musicManager = Object.FindObjectOfType<MusicManager>();
            if (musicManager == null)
            {
                // 创建MusicManager
                GameObject musicManagerObj = new GameObject("MusicManager");
                musicManager = musicManagerObj.AddComponent<MusicManager>();
                Debug.Log("已创建MusicManager");
            }
            
            // 设置背景音乐
            AudioClip menuBGM = AssetDatabase.LoadAssetAtPath<AudioClip>(MENU_BGM_PATH);
            if (menuBGM != null)
            {
                SerializedObject so = new SerializedObject(musicManager);
                SerializedProperty menuBGMProp = so.FindProperty("menuBGM");
                if (menuBGMProp != null)
                {
                    menuBGMProp.objectReferenceValue = menuBGM;
                    so.ApplyModifiedProperties();
                    Debug.Log("已设置MusicManager的menuBGM");
                }
            }
            
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }
    }
    
    /// <summary>
    /// 确保场景中有MusicManager
    /// </summary>
    static void EnsureMusicManagerInScene()
    {
        MusicManager musicManager = Object.FindObjectOfType<MusicManager>();
        if (musicManager == null)
        {
            GameObject musicManagerObj = new GameObject("MusicManager");
            musicManagerObj.AddComponent<MusicManager>();
            Debug.Log("已在场景中创建MusicManager");
        }
    }
}
