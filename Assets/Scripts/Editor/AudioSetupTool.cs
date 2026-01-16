using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// 音频设置工具 - 自动设置所有场景的音效和音乐
/// </summary>
public class AudioSetupTool : EditorWindow
{
    // 音频文件路径
    private const string BUTTON_CLICK_SOUND_PATH = "Assets/music/Casual Game Sounds U6/CasualGameSounds/DM-CGS-01.wav";
    private const string PAGE_SWITCH_SOUND_PATH = "Assets/music/Casual Game Sounds U6/CasualGameSounds/DM-CGS-26.wav";
    private const string UPGRADE_SOUND_PATH = "Assets/music/Casual Game Sounds U6/CasualGameSounds/DM-CGS-28.wav";
    private const string VICTORY_SOUND_PATH = "Assets/music/Casual Game Sounds U6/CasualGameSounds/DM-CGS-18.wav";
    private const string FAILURE_SOUND_PATH = "Assets/music/Casual Game Sounds U6/CasualGameSounds/DM-CGS-09.wav";
    private const string PHONE_LOST_SOUND_PATH = "Assets/music/HintsStarsLite/Marimba 3 Notes Descend.wav";
    private const string NODE_UNLOCK_SOUND_PATH = "Assets/music/HintsStarsLite/Bell Star 2.wav";
    
    // 背景音乐路径
    private const string MENU_BGM_PATH = "Assets/music/BGM1.mp3";
    private const string SHOP_BGM_PATH = "Assets/music/BGM2.mp3";
    private const string GAME_BGM_PATH = "Assets/music/BGM3.mp3";
    private const string CHASE_BGM_PATH = "Assets/music/BGM4.mp3";
    
    [MenuItem("Tools/音频工具/自动设置所有音频")]
    public static void ShowWindow()
    {
        GetWindow<AudioSetupTool>("音频设置工具");
    }
    
    void OnGUI()
    {
        GUILayout.Label("音频自动设置工具", EditorStyles.boldLabel);
        EditorGUILayout.Space();
        
        EditorGUILayout.HelpBox("此工具会自动为所有场景设置音效和音乐文件。\n确保音频文件路径正确。", MessageType.Info);
        
        EditorGUILayout.Space();
        
        if (GUILayout.Button("设置登录场景音频", GUILayout.Height(30)))
        {
            SetupLoginScene();
        }
        
        EditorGUILayout.Space();
        
        if (GUILayout.Button("设置注册场景音频", GUILayout.Height(30)))
        {
            SetupRegisterScene();
        }
        
        EditorGUILayout.Space();
        
        if (GUILayout.Button("设置主菜单场景音频", GUILayout.Height(30)))
        {
            SetupMenuScene();
        }
        
        EditorGUILayout.Space();
        
        if (GUILayout.Button("设置联机选择场景音频", GUILayout.Height(30)))
        {
            SetupMultiplayerMenuScene();
        }
        
        EditorGUILayout.Space();
        
        if (GUILayout.Button("设置联机大厅场景音频", GUILayout.Height(30)))
        {
            SetupMultiplayerLobbyScene();
        }
        
        EditorGUILayout.Space();
        
        if (GUILayout.Button("设置所有场景音频", GUILayout.Height(30)))
        {
            SetupAllScenes();
        }
        
        EditorGUILayout.Space();
        EditorGUILayout.Space();
        
        EditorGUILayout.LabelField("MusicManager设置", EditorStyles.boldLabel);
        
        if (GUILayout.Button("设置MusicManager背景音乐", GUILayout.Height(30)))
        {
            SetupMusicManager();
        }
    }
    
    /// <summary>
    /// 设置登录场景音频
    /// </summary>
    void SetupLoginScene()
    {
        string scenePath = "Assets/Olympic_Stadium/login.unity";
        if (!System.IO.File.Exists(scenePath))
        {
            EditorUtility.DisplayDialog("错误", $"场景文件不存在: {scenePath}", "确定");
            return;
        }
        
        EditorSceneManager.OpenScene(scenePath);
        SetupAudioForScene("LoginController");
        
        // 确保场景中有MusicManager并设置了音乐
        EnsureMusicManagerInScene();
        
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        
        EditorUtility.DisplayDialog("完成", "登录场景音频设置完成！", "确定");
    }
    
    /// <summary>
    /// 设置注册场景音频
    /// </summary>
    void SetupRegisterScene()
    {
        string scenePath = "Assets/Olympic_Stadium/Register.unity";
        if (!System.IO.File.Exists(scenePath))
        {
            EditorUtility.DisplayDialog("错误", $"场景文件不存在: {scenePath}", "确定");
            return;
        }
        
        EditorSceneManager.OpenScene(scenePath);
        SetupAudioForScene("RegisterController");
        
        // 确保场景中有MusicManager并设置了音乐
        EnsureMusicManagerInScene();
        
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        
        EditorUtility.DisplayDialog("完成", "注册场景音频设置完成！", "确定");
    }
    
    /// <summary>
    /// 设置主菜单场景音频
    /// </summary>
    void SetupMenuScene()
    {
        // 尝试多个可能的路径
        string[] possiblePaths = {
            "Assets/Olympic_Stadium/start.unity",
            "Assets/Scenes/start.unity",
            "Assets/start.unity"
        };
        
        string scenePath = null;
        foreach (string path in possiblePaths)
        {
            if (System.IO.File.Exists(path))
            {
                scenePath = path;
                break;
            }
        }
        
        if (scenePath == null)
        {
            EditorUtility.DisplayDialog("错误", "找不到主菜单场景文件，请手动指定路径", "确定");
            return;
        }
        
        EditorSceneManager.OpenScene(scenePath);
        SetupAudioForScene("MenuController");
        
        // 确保场景中有MusicManager并设置了音乐
        EnsureMusicManagerInScene();
        
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        
        EditorUtility.DisplayDialog("完成", "主菜单场景音频设置完成！", "确定");
    }
    
    /// <summary>
    /// 设置联机选择场景音频
    /// </summary>
    void SetupMultiplayerMenuScene()
    {
        string scenePath = "Assets/Olympic_Stadium/choice.unity";
        if (!System.IO.File.Exists(scenePath))
        {
            EditorUtility.DisplayDialog("错误", $"场景文件不存在: {scenePath}", "确定");
            return;
        }
        
        EditorSceneManager.OpenScene(scenePath);
        SetupAudioForScene("MultiplayerMenuController");
        
        // 确保场景中有MusicManager并设置了音乐
        EnsureMusicManagerInScene();
        
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        
        EditorUtility.DisplayDialog("完成", "联机选择场景音频设置完成！", "确定");
    }
    
    /// <summary>
    /// 设置联机大厅场景音频
    /// </summary>
    void SetupMultiplayerLobbyScene()
    {
        string scenePath = "Assets/Olympic_Stadium/online.unity";
        if (!System.IO.File.Exists(scenePath))
        {
            EditorUtility.DisplayDialog("错误", $"场景文件不存在: {scenePath}", "确定");
            return;
        }
        
        EditorSceneManager.OpenScene(scenePath);
        SetupAudioForScene("MultiplayerLobbyController");
        
        // 确保场景中有MusicManager并设置了音乐
        EnsureMusicManagerInScene();
        
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        
        EditorUtility.DisplayDialog("完成", "联机大厅场景音频设置完成！", "确定");
    }
    
    /// <summary>
    /// 设置所有场景音频
    /// </summary>
    void SetupAllScenes()
    {
        SetupLoginScene();
        SetupRegisterScene();
        SetupMenuScene();
        SetupMultiplayerMenuScene();
        SetupMultiplayerLobbyScene();
        SetupMusicManager();
        
        EditorUtility.DisplayDialog("完成", "所有场景音频设置完成！", "确定");
    }
    
    /// <summary>
    /// 为场景设置音频
    /// </summary>
    void SetupAudioForScene(string controllerName)
    {
        GameObject controllerObj = GameObject.Find(controllerName);
        if (controllerObj == null)
        {
            Debug.LogWarning($"未找到 {controllerName} 对象");
            return;
        }
        
        // 加载音频文件
        AudioClip buttonClickSound = AssetDatabase.LoadAssetAtPath<AudioClip>(BUTTON_CLICK_SOUND_PATH);
        AudioClip pageSwitchSound = AssetDatabase.LoadAssetAtPath<AudioClip>(PAGE_SWITCH_SOUND_PATH);
        
        if (controllerName == "LoginController")
        {
            LoginController controller = controllerObj.GetComponent<LoginController>();
            if (controller != null)
            {
                SerializedObject so = new SerializedObject(controller);
                if (buttonClickSound != null)
                {
                    so.FindProperty("buttonClickSound").objectReferenceValue = buttonClickSound;
                    Debug.Log($"设置 LoginController.buttonClickSound: {BUTTON_CLICK_SOUND_PATH}");
                }
                if (pageSwitchSound != null)
                {
                    so.FindProperty("pageSwitchSound").objectReferenceValue = pageSwitchSound;
                    Debug.Log($"设置 LoginController.pageSwitchSound: {PAGE_SWITCH_SOUND_PATH}");
                }
                so.ApplyModifiedProperties();
            }
        }
        else if (controllerName == "RegisterController")
        {
            RegisterController controller = controllerObj.GetComponent<RegisterController>();
            if (controller != null)
            {
                SerializedObject so = new SerializedObject(controller);
                if (buttonClickSound != null)
                {
                    so.FindProperty("buttonClickSound").objectReferenceValue = buttonClickSound;
                    Debug.Log($"设置 RegisterController.buttonClickSound: {BUTTON_CLICK_SOUND_PATH}");
                }
                if (pageSwitchSound != null)
                {
                    so.FindProperty("pageSwitchSound").objectReferenceValue = pageSwitchSound;
                    Debug.Log($"设置 RegisterController.pageSwitchSound: {PAGE_SWITCH_SOUND_PATH}");
                }
                so.ApplyModifiedProperties();
            }
        }
        else if (controllerName == "MenuController")
        {
            MenuController controller = controllerObj.GetComponent<MenuController>();
            if (controller != null)
            {
                SerializedObject so = new SerializedObject(controller);
                if (buttonClickSound != null)
                {
                    so.FindProperty("buttonClickSound").objectReferenceValue = buttonClickSound;
                    Debug.Log($"设置 MenuController.buttonClickSound: {BUTTON_CLICK_SOUND_PATH}");
                }
                if (pageSwitchSound != null)
                {
                    so.FindProperty("pageSwitchSound").objectReferenceValue = pageSwitchSound;
                    Debug.Log($"设置 MenuController.pageSwitchSound: {PAGE_SWITCH_SOUND_PATH}");
                }
                so.ApplyModifiedProperties();
            }
        }
        else if (controllerName == "MultiplayerMenuController")
        {
            MultiplayerMenuController controller = controllerObj.GetComponent<MultiplayerMenuController>();
            if (controller != null)
            {
                SerializedObject so = new SerializedObject(controller);
                if (buttonClickSound != null)
                {
                    so.FindProperty("buttonClickSound").objectReferenceValue = buttonClickSound;
                    Debug.Log($"设置 MultiplayerMenuController.buttonClickSound: {BUTTON_CLICK_SOUND_PATH}");
                }
                if (pageSwitchSound != null)
                {
                    so.FindProperty("pageSwitchSound").objectReferenceValue = pageSwitchSound;
                    Debug.Log($"设置 MultiplayerMenuController.pageSwitchSound: {PAGE_SWITCH_SOUND_PATH}");
                }
                so.ApplyModifiedProperties();
            }
        }
        else if (controllerName == "MultiplayerLobbyController")
        {
            MultiplayerLobbyController controller = controllerObj.GetComponent<MultiplayerLobbyController>();
            if (controller != null)
            {
                SerializedObject so = new SerializedObject(controller);
                if (buttonClickSound != null)
                {
                    so.FindProperty("buttonClickSound").objectReferenceValue = buttonClickSound;
                    Debug.Log($"设置 MultiplayerLobbyController.buttonClickSound: {BUTTON_CLICK_SOUND_PATH}");
                }
                if (pageSwitchSound != null)
                {
                    so.FindProperty("pageSwitchSound").objectReferenceValue = pageSwitchSound;
                    Debug.Log($"设置 MultiplayerLobbyController.pageSwitchSound: {PAGE_SWITCH_SOUND_PATH}");
                }
                so.ApplyModifiedProperties();
            }
        }
    }
    
    /// <summary>
    /// 设置MusicManager背景音乐
    /// </summary>
    void SetupMusicManager()
    {
        // 查找所有场景中的MusicManager，或者创建一个
        MusicManager musicManager = FindObjectOfType<MusicManager>();
        
        if (musicManager == null)
        {
            // 尝试在所有场景中查找
            string[] scenePaths = {
                "Assets/Olympic_Stadium/login.unity",
                "Assets/Olympic_Stadium/Register.unity",
                "Assets/Olympic_Stadium/start.unity",
                "Assets/Scenes/start.unity",
                "Assets/start.unity"
            };
            
            foreach (string scenePath in scenePaths)
            {
                if (System.IO.File.Exists(scenePath))
                {
                    EditorSceneManager.OpenScene(scenePath);
                    musicManager = FindObjectOfType<MusicManager>();
                    if (musicManager != null)
                    {
                        break;
                    }
                }
            }
        }
        
        if (musicManager == null)
        {
            // 如果找不到，在主菜单场景中创建一个
            string[] possiblePaths = {
                "Assets/Olympic_Stadium/start.unity",
                "Assets/Scenes/start.unity",
                "Assets/start.unity"
            };
            
            string menuScenePath = null;
            foreach (string path in possiblePaths)
            {
                if (System.IO.File.Exists(path))
                {
                    menuScenePath = path;
                    break;
                }
            }
            
            if (menuScenePath != null)
            {
                EditorSceneManager.OpenScene(menuScenePath);
                GameObject musicManagerObj = new GameObject("MusicManager");
                musicManager = musicManagerObj.AddComponent<MusicManager>();
            }
            else
            {
                EditorUtility.DisplayDialog("错误", "找不到主菜单场景，无法创建MusicManager", "确定");
                return;
            }
        }
        
        // 加载背景音乐
        AudioClip menuBGM = AssetDatabase.LoadAssetAtPath<AudioClip>(MENU_BGM_PATH);
        AudioClip shopBGM = AssetDatabase.LoadAssetAtPath<AudioClip>(SHOP_BGM_PATH);
        AudioClip gameBGM = AssetDatabase.LoadAssetAtPath<AudioClip>(GAME_BGM_PATH);
        AudioClip chaseBGM = AssetDatabase.LoadAssetAtPath<AudioClip>(CHASE_BGM_PATH);
        
        SerializedObject so = new SerializedObject(musicManager);
        
        if (menuBGM != null)
        {
            so.FindProperty("menuBGM").objectReferenceValue = menuBGM;
            Debug.Log($"设置 MusicManager.menuBGM: {MENU_BGM_PATH}");
        }
        
        if (shopBGM != null)
        {
            so.FindProperty("shopBGM").objectReferenceValue = shopBGM;
            Debug.Log($"设置 MusicManager.shopBGM: {SHOP_BGM_PATH}");
        }
        
        if (gameBGM != null)
        {
            so.FindProperty("gameBGM").objectReferenceValue = gameBGM;
            Debug.Log($"设置 MusicManager.gameBGM: {GAME_BGM_PATH}");
        }
        
        if (chaseBGM != null)
        {
            so.FindProperty("chaseBGM").objectReferenceValue = chaseBGM;
            Debug.Log($"设置 MusicManager.chaseBGM: {CHASE_BGM_PATH}");
        }
        
        so.ApplyModifiedProperties();
        
        // 保存场景
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        
        EditorUtility.DisplayDialog("完成", "MusicManager背景音乐设置完成！", "确定");
    }
    
    /// <summary>
    /// 确保当前场景中有MusicManager并设置了音乐
    /// </summary>
    void EnsureMusicManagerInScene()
    {
        MusicManager musicManager = FindObjectOfType<MusicManager>();
        
        if (musicManager == null)
        {
            // 如果场景中没有MusicManager，创建一个
            GameObject musicManagerObj = new GameObject("MusicManager");
            musicManager = musicManagerObj.AddComponent<MusicManager>();
            Debug.Log("在场景中创建了 MusicManager");
        }
        
        // 加载背景音乐
        AudioClip menuBGM = AssetDatabase.LoadAssetAtPath<AudioClip>(MENU_BGM_PATH);
        AudioClip shopBGM = AssetDatabase.LoadAssetAtPath<AudioClip>(SHOP_BGM_PATH);
        AudioClip gameBGM = AssetDatabase.LoadAssetAtPath<AudioClip>(GAME_BGM_PATH);
        AudioClip chaseBGM = AssetDatabase.LoadAssetAtPath<AudioClip>(CHASE_BGM_PATH);
        
        SerializedObject so = new SerializedObject(musicManager);
        
        if (menuBGM != null)
        {
            so.FindProperty("menuBGM").objectReferenceValue = menuBGM;
            Debug.Log($"设置 MusicManager.menuBGM: {MENU_BGM_PATH}");
        }
        
        if (shopBGM != null)
        {
            so.FindProperty("shopBGM").objectReferenceValue = shopBGM;
            Debug.Log($"设置 MusicManager.shopBGM: {SHOP_BGM_PATH}");
        }
        
        if (gameBGM != null)
        {
            so.FindProperty("gameBGM").objectReferenceValue = gameBGM;
            Debug.Log($"设置 MusicManager.gameBGM: {GAME_BGM_PATH}");
        }
        
        if (chaseBGM != null)
        {
            so.FindProperty("chaseBGM").objectReferenceValue = chaseBGM;
            Debug.Log($"设置 MusicManager.chaseBGM: {CHASE_BGM_PATH}");
        }
        
        so.ApplyModifiedProperties();
    }
}
