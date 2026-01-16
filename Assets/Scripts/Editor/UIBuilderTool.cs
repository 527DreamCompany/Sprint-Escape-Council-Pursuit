using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using System.IO;
using System.Linq;
using System.Collections.Generic;

/// <summary>
/// UI创建工具 - 自动创建登录和注册页面的UI
/// </summary>
public class UIBuilderTool : EditorWindow
{
    private string loginSceneName = "login";
    private string registerSceneName = "Register";
    private string menuSceneName = "start";
    
    private Color backgroundColor = new Color(0.96f, 0.96f, 0.92f); // 浅米色背景
    private Color panelColor = new Color(0.98f, 0.98f, 0.98f); // 浅白色面板
    private Color loginButtonColor = new Color(0.2f, 0.8f, 0.2f); // 绿色登录按钮
    private Color registerButtonColor = new Color(0.2f, 0.6f, 0.9f); // 蓝色注册按钮
    private Color backButtonColor = new Color(0.8f, 0.2f, 0.2f); // 红色返回按钮
    
    [MenuItem("Tools/UI工具/创建登录页面UI")]
    public static void ShowWindow()
    {
        GetWindow<UIBuilderTool>("UI创建工具");
    }
    
    void OnGUI()
    {
        GUILayout.Label("登录注册UI创建工具", EditorStyles.boldLabel);
        EditorGUILayout.Space();
        
        EditorGUILayout.LabelField("场景设置", EditorStyles.boldLabel);
        loginSceneName = EditorGUILayout.TextField("登录场景名称:", loginSceneName);
        registerSceneName = EditorGUILayout.TextField("注册场景名称:", registerSceneName);
        menuSceneName = EditorGUILayout.TextField("主菜单场景名称:", menuSceneName);
        
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("颜色设置", EditorStyles.boldLabel);
        backgroundColor = EditorGUILayout.ColorField("背景颜色:", backgroundColor);
        panelColor = EditorGUILayout.ColorField("面板颜色:", panelColor);
        loginButtonColor = EditorGUILayout.ColorField("登录按钮颜色:", loginButtonColor);
        registerButtonColor = EditorGUILayout.ColorField("注册按钮颜色:", registerButtonColor);
        backButtonColor = EditorGUILayout.ColorField("返回按钮颜色:", backButtonColor);
        
        EditorGUILayout.Space();
        EditorGUILayout.Space();
        
        if (GUILayout.Button("创建登录页面UI", GUILayout.Height(30)))
        {
            CreateLoginUI();
        }
        
        EditorGUILayout.Space();
        
        if (GUILayout.Button("创建注册页面UI", GUILayout.Height(30)))
        {
            CreateRegisterUI();
        }
        
        EditorGUILayout.Space();
        
        if (GUILayout.Button("创建登录场景（完整）", GUILayout.Height(30)))
        {
            CreateLoginScene();
        }
        
        EditorGUILayout.Space();
        
        if (GUILayout.Button("创建注册场景（完整）", GUILayout.Height(30)))
        {
            CreateRegisterScene();
        }
        
        EditorGUILayout.Space();
        
        if (GUILayout.Button("创建联机菜单UI", GUILayout.Height(30)))
        {
            CreateMultiplayerLobbyUI();
        }
        
        EditorGUILayout.Space();
        
        if (GUILayout.Button("创建联机菜单场景（完整）", GUILayout.Height(30)))
        {
            CreateMultiplayerLobbyScene();
        }
        
        EditorGUILayout.Space();
        
        if (GUILayout.Button("创建联机选择界面UI", GUILayout.Height(30)))
        {
            CreateMultiplayerMenuUI();
        }
        
        EditorGUILayout.Space();
        
        if (GUILayout.Button("创建联机选择场景（完整）", GUILayout.Height(30)))
        {
            CreateMultiplayerMenuScene();
        }
        
        EditorGUILayout.Space();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("场景管理", EditorStyles.boldLabel);
        
        if (GUILayout.Button("添加登录场景到Build Settings", GUILayout.Height(25)))
        {
            string scenePath = $"Assets/Olympic_Stadium/{loginSceneName}.unity";
            AddSceneToBuildSettings(scenePath);
            EditorUtility.DisplayDialog("完成", $"已添加 {loginSceneName} 到Build Settings", "确定");
        }
        
        if (GUILayout.Button("添加注册场景到Build Settings", GUILayout.Height(25)))
        {
            string scenePath = $"Assets/Olympic_Stadium/{registerSceneName}.unity";
            AddSceneToBuildSettings(scenePath);
            EditorUtility.DisplayDialog("完成", $"已添加 {registerSceneName} 到Build Settings", "确定");
        }
        
        if (GUILayout.Button("添加所有场景到Build Settings", GUILayout.Height(25)))
        {
            AddAllScenesToBuildSettings();
            EditorUtility.DisplayDialog("完成", "已添加所有场景到Build Settings", "确定");
        }
        
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("修复场景名称", EditorStyles.boldLabel);
        
        if (GUILayout.Button("修复所有场景名称引用", GUILayout.Height(25)))
        {
            FixSceneNames();
            EditorUtility.DisplayDialog("完成", "已修复所有场景名称引用", "确定");
        }
    }
    
    /// <summary>
    /// 创建登录场景（完整）
    /// </summary>
    void CreateLoginScene()
    {
        // 创建新场景
        Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        
        // 设置场景名称
        string scenePath = $"Assets/Olympic_Stadium/{loginSceneName}.unity";
        if (!File.Exists(scenePath))
        {
            EditorSceneManager.SaveScene(newScene, scenePath);
        }
        else
        {
            EditorSceneManager.OpenScene(scenePath);
        }
        
        // 创建UI
        CreateLoginUI();
        
        // 保存场景
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        
        // 添加到Build Settings
        AddSceneToBuildSettings(scenePath);
        
        Debug.Log($"登录场景创建完成: {scenePath}");
        EditorUtility.DisplayDialog("完成", $"登录场景已创建并添加到Build Settings: {scenePath}", "确定");
    }
    
    /// <summary>
    /// 创建注册场景（完整）
    /// </summary>
    void CreateRegisterScene()
    {
        // 创建新场景
        Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        
        // 设置场景名称
        string scenePath = $"Assets/Olympic_Stadium/{registerSceneName}.unity";
        if (!File.Exists(scenePath))
        {
            EditorSceneManager.SaveScene(newScene, scenePath);
        }
        else
        {
            EditorSceneManager.OpenScene(scenePath);
        }
        
        // 创建UI
        CreateRegisterUI();
        
        // 保存场景
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        
        // 添加到Build Settings
        AddSceneToBuildSettings(scenePath);
        
        Debug.Log($"注册场景创建完成: {scenePath}");
        EditorUtility.DisplayDialog("完成", $"注册场景已创建并添加到Build Settings: {scenePath}", "确定");
    }
    
    /// <summary>
    /// 创建登录页面UI
    /// </summary>
    void CreateLoginUI()
    {
        // 检查是否已有Canvas
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            // 创建Canvas
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
            
            // 创建EventSystem
            if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                GameObject eventSystemObj = new GameObject("EventSystem");
                eventSystemObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
                eventSystemObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }
        }
        
        // 设置Canvas背景
        Image canvasBg = canvas.GetComponent<Image>();
        if (canvasBg == null)
        {
            canvasBg = canvas.gameObject.AddComponent<Image>();
        }
        canvasBg.color = backgroundColor;
        
        // 创建主面板
        GameObject panelObj = CreatePanel(canvas.transform, "LoginPanel", panelColor);
        RectTransform panelRect = panelObj.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(600, 500);
        panelRect.anchoredPosition = Vector2.zero;
        
        // 创建标题
        GameObject titleObj = CreateText(panelObj.transform, "TitleText", "登录", 48, Color.black, TextAnchor.MiddleCenter);
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 1f);
        titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(400, 80);
        titleRect.anchoredPosition = new Vector2(0, -30);
        
        // 创建账号输入框
        GameObject usernameInputObj = CreateInputField(panelObj.transform, "UsernameInput", "账号", 200);
        RectTransform usernameRect = usernameInputObj.GetComponent<RectTransform>();
        usernameRect.anchorMin = new Vector2(0.5f, 0.5f);
        usernameRect.anchorMax = new Vector2(0.5f, 0.5f);
        usernameRect.sizeDelta = new Vector2(400, 50);
        usernameRect.anchoredPosition = new Vector2(0, 50);
        
        // 创建密码输入框
        GameObject passwordInputObj = CreateInputField(panelObj.transform, "PasswordInput", "密码", 200);
        passwordInputObj.GetComponent<InputField>().contentType = InputField.ContentType.Password;
        RectTransform passwordRect = passwordInputObj.GetComponent<RectTransform>();
        passwordRect.anchorMin = new Vector2(0.5f, 0.5f);
        passwordRect.anchorMax = new Vector2(0.5f, 0.5f);
        passwordRect.sizeDelta = new Vector2(400, 50);
        passwordRect.anchoredPosition = new Vector2(0, -20);
        
        // 创建登录按钮
        GameObject loginButtonObj = CreateButton(panelObj.transform, "LoginButton", "登录", loginButtonColor, 200);
        RectTransform loginButtonRect = loginButtonObj.GetComponent<RectTransform>();
        loginButtonRect.anchorMin = new Vector2(0.5f, 0.5f);
        loginButtonRect.anchorMax = new Vector2(0.5f, 0.5f);
        loginButtonRect.sizeDelta = new Vector2(200, 50);
        loginButtonRect.anchoredPosition = new Vector2(0, -100);
        
        // 创建注册按钮
        GameObject registerButtonObj = CreateButton(panelObj.transform, "RegisterButton", "注册账号", registerButtonColor, 200);
        RectTransform registerButtonRect = registerButtonObj.GetComponent<RectTransform>();
        registerButtonRect.anchorMin = new Vector2(0.5f, 0.5f);
        registerButtonRect.anchorMax = new Vector2(0.5f, 0.5f);
        registerButtonRect.sizeDelta = new Vector2(200, 50);
        registerButtonRect.anchoredPosition = new Vector2(0, -160);
        
        // 创建消息文本
        GameObject messageObj = CreateText(panelObj.transform, "MessageText", "", 24, Color.red, TextAnchor.MiddleCenter);
        RectTransform messageRect = messageObj.GetComponent<RectTransform>();
        messageRect.anchorMin = new Vector2(0.5f, 0.5f);
        messageRect.anchorMax = new Vector2(0.5f, 0.5f);
        messageRect.sizeDelta = new Vector2(400, 40);
        messageRect.anchoredPosition = new Vector2(0, -220);
        
        // 创建LoginController
        GameObject controllerObj = new GameObject("LoginController");
        LoginController loginController = controllerObj.AddComponent<LoginController>();
        
        // 设置引用
        SerializedObject serializedController = new SerializedObject(loginController);
        serializedController.FindProperty("usernameInput").objectReferenceValue = usernameInputObj.GetComponent<InputField>();
        serializedController.FindProperty("passwordInput").objectReferenceValue = passwordInputObj.GetComponent<InputField>();
        serializedController.FindProperty("loginButton").objectReferenceValue = loginButtonObj.GetComponent<Button>();
        serializedController.FindProperty("registerButton").objectReferenceValue = registerButtonObj.GetComponent<Button>();
        serializedController.FindProperty("messageText").objectReferenceValue = messageObj.GetComponent<Text>();
        serializedController.FindProperty("menuSceneName").stringValue = menuSceneName;
        serializedController.FindProperty("registerSceneName").stringValue = registerSceneName;
        serializedController.ApplyModifiedProperties();
        
        // 添加AudioSource
        AudioSource audioSource = controllerObj.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        
        Debug.Log("登录页面UI创建完成！");
        EditorUtility.DisplayDialog("完成", "登录页面UI已创建！\n请记得在Inspector中设置音效文件。", "确定");
    }
    
    /// <summary>
    /// 创建注册页面UI
    /// </summary>
    void CreateRegisterUI()
    {
        // 检查是否已有Canvas
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            // 创建Canvas
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
            
            // 创建EventSystem
            if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                GameObject eventSystemObj = new GameObject("EventSystem");
                eventSystemObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
                eventSystemObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }
        }
        
        // 设置Canvas背景
        Image canvasBg = canvas.GetComponent<Image>();
        if (canvasBg == null)
        {
            canvasBg = canvas.gameObject.AddComponent<Image>();
        }
        canvasBg.color = backgroundColor;
        
        // 创建主面板（与登录页面相同大小）
        GameObject panelObj = CreatePanel(canvas.transform, "RegisterPanel", panelColor);
        RectTransform panelRect = panelObj.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(600, 550); // 稍微高一点以容纳确认密码输入框
        panelRect.anchoredPosition = Vector2.zero;
        
        // 创建标题
        GameObject titleObj = CreateText(panelObj.transform, "TitleText", "注册", 48, Color.black, TextAnchor.MiddleCenter);
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 1f);
        titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(400, 80);
        titleRect.anchoredPosition = new Vector2(0, -30);
        
        // 创建账号输入框（与登录页面位置一致）
        GameObject usernameInputObj = CreateInputField(panelObj.transform, "UsernameInput", "账号", 400);
        RectTransform usernameRect = usernameInputObj.GetComponent<RectTransform>();
        usernameRect.anchorMin = new Vector2(0.5f, 0.5f);
        usernameRect.anchorMax = new Vector2(0.5f, 0.5f);
        usernameRect.sizeDelta = new Vector2(400, 50);
        usernameRect.anchoredPosition = new Vector2(0, 80); // 稍微上移以容纳确认密码
        
        // 创建密码输入框
        GameObject passwordInputObj = CreateInputField(panelObj.transform, "PasswordInput", "密码", 400);
        passwordInputObj.GetComponent<InputField>().contentType = InputField.ContentType.Password;
        RectTransform passwordRect = passwordInputObj.GetComponent<RectTransform>();
        passwordRect.anchorMin = new Vector2(0.5f, 0.5f);
        passwordRect.anchorMax = new Vector2(0.5f, 0.5f);
        passwordRect.sizeDelta = new Vector2(400, 50);
        passwordRect.anchoredPosition = new Vector2(0, 10); // 与登录页面一致
        
        // 创建确认密码输入框
        GameObject confirmPasswordInputObj = CreateInputField(panelObj.transform, "ConfirmPasswordInput", "确认密码", 400);
        confirmPasswordInputObj.GetComponent<InputField>().contentType = InputField.ContentType.Password;
        RectTransform confirmPasswordRect = confirmPasswordInputObj.GetComponent<RectTransform>();
        confirmPasswordRect.anchorMin = new Vector2(0.5f, 0.5f);
        confirmPasswordRect.anchorMax = new Vector2(0.5f, 0.5f);
        confirmPasswordRect.sizeDelta = new Vector2(400, 50);
        confirmPasswordRect.anchoredPosition = new Vector2(0, -60); // 在密码输入框下方
        
        // 创建注册按钮（与登录按钮位置一致）
        GameObject registerButtonObj = CreateButton(panelObj.transform, "RegisterButton", "注册", loginButtonColor, 200);
        RectTransform registerButtonRect = registerButtonObj.GetComponent<RectTransform>();
        registerButtonRect.anchorMin = new Vector2(0.5f, 0.5f);
        registerButtonRect.anchorMax = new Vector2(0.5f, 0.5f);
        registerButtonRect.sizeDelta = new Vector2(200, 50);
        registerButtonRect.anchoredPosition = new Vector2(0, -130); // 与登录按钮位置一致
        
        // 创建返回按钮
        GameObject backButtonObj = CreateButton(panelObj.transform, "BackButton", "返回", backButtonColor, 200);
        RectTransform backButtonRect = backButtonObj.GetComponent<RectTransform>();
        backButtonRect.anchorMin = new Vector2(0.5f, 0.5f);
        backButtonRect.anchorMax = new Vector2(0.5f, 0.5f);
        backButtonRect.sizeDelta = new Vector2(200, 50);
        backButtonRect.anchoredPosition = new Vector2(0, -190); // 在注册按钮下方
        
        // 创建消息文本
        GameObject messageObj = CreateText(panelObj.transform, "MessageText", "", 24, Color.red, TextAnchor.MiddleCenter);
        RectTransform messageRect = messageObj.GetComponent<RectTransform>();
        messageRect.anchorMin = new Vector2(0.5f, 0.5f);
        messageRect.anchorMax = new Vector2(0.5f, 0.5f);
        messageRect.sizeDelta = new Vector2(400, 40);
        messageRect.anchoredPosition = new Vector2(0, -250); // 在返回按钮下方
        
        // 创建RegisterController
        GameObject controllerObj = new GameObject("RegisterController");
        RegisterController registerController = controllerObj.AddComponent<RegisterController>();
        
        // 设置引用
        SerializedObject serializedController = new SerializedObject(registerController);
        serializedController.FindProperty("usernameInput").objectReferenceValue = usernameInputObj.GetComponent<InputField>();
        serializedController.FindProperty("passwordInput").objectReferenceValue = passwordInputObj.GetComponent<InputField>();
        serializedController.FindProperty("confirmPasswordInput").objectReferenceValue = confirmPasswordInputObj.GetComponent<InputField>();
        serializedController.FindProperty("registerButton").objectReferenceValue = registerButtonObj.GetComponent<Button>();
        serializedController.FindProperty("backButton").objectReferenceValue = backButtonObj.GetComponent<Button>();
        serializedController.FindProperty("messageText").objectReferenceValue = messageObj.GetComponent<Text>();
        
        // 设置场景名称（确保使用正确的场景名称）
        SerializedProperty loginSceneProp = serializedController.FindProperty("loginSceneName");
        if (loginSceneProp != null)
        {
            loginSceneProp.stringValue = loginSceneName;
            Debug.Log($"UIBuilderTool: 设置登录场景名称: {loginSceneName}");
        }
        
        SerializedProperty menuSceneProp = serializedController.FindProperty("menuSceneName");
        if (menuSceneProp != null)
        {
            menuSceneProp.stringValue = menuSceneName;
            Debug.Log($"UIBuilderTool: 设置主菜单场景名称: {menuSceneName}");
        }
        
        serializedController.ApplyModifiedProperties();
        
        // 验证设置
        if (registerController.loginSceneName != loginSceneName)
        {
            Debug.LogWarning($"UIBuilderTool: 场景名称设置可能失败！期望: {loginSceneName}, 实际: {registerController.loginSceneName}");
        }
        
        // 添加AudioSource
        AudioSource audioSource = controllerObj.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        
        Debug.Log("注册页面UI创建完成！");
        EditorUtility.DisplayDialog("完成", "注册页面UI已创建！\n请记得在Inspector中设置音效文件。", "确定");
    }
    
    /// <summary>
    /// 创建面板
    /// </summary>
    GameObject CreatePanel(Transform parent, string name, Color color)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(parent, false);
        
        Image image = panel.AddComponent<Image>();
        image.color = color;
        
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;
        
        return panel;
    }
    
    /// <summary>
    /// 创建文本
    /// </summary>
    GameObject CreateText(Transform parent, string name, string text, int fontSize, Color color, TextAnchor alignment)
    {
        GameObject textObj = new GameObject(name);
        textObj.transform.SetParent(parent, false);
        
        Text textComponent = textObj.AddComponent<Text>();
        textComponent.text = text;
        textComponent.fontSize = fontSize;
        textComponent.color = color;
        textComponent.alignment = alignment;
        
        // 使用新的内置字体
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font != null)
        {
            textComponent.font = font;
        }
        
        RectTransform rect = textObj.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(200, 40);
        
        return textObj;
    }
    
    /// <summary>
    /// 创建输入框
    /// </summary>
    GameObject CreateInputField(Transform parent, string name, string placeholder, float width)
    {
        // 使用Unity的DefaultControls创建InputField
        UnityEngine.UI.DefaultControls.Resources resources = new UnityEngine.UI.DefaultControls.Resources();
        GameObject inputObj = UnityEngine.UI.DefaultControls.CreateInputField(resources);
        inputObj.name = name;
        inputObj.transform.SetParent(parent, false);
        
        // 设置大小
        RectTransform rect = inputObj.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(width, 50);
        
        // 获取InputField组件
        InputField inputField = inputObj.GetComponent<InputField>();
        if (inputField != null)
        {
            // 设置占位符文本
            if (inputField.placeholder != null)
            {
                Text placeholderText = inputField.placeholder.GetComponent<Text>();
                if (placeholderText != null)
                {
                    placeholderText.text = placeholder;
                    placeholderText.fontSize = 24;
                    placeholderText.color = new Color(0.5f, 0.5f, 0.5f);
                }
            }
            
            // 设置文本样式
            if (inputField.textComponent != null)
            {
                Text textComponent = inputField.textComponent.GetComponent<Text>();
                if (textComponent != null)
                {
                    textComponent.fontSize = 24;
                    textComponent.color = Color.black;
                }
            }
        }
        
        // 设置背景颜色
        Image bgImage = inputObj.GetComponent<Image>();
        if (bgImage != null)
        {
            bgImage.color = Color.white;
        }
        
        return inputObj;
    }
    
    /// <summary>
    /// 创建按钮
    /// </summary>
    GameObject CreateButton(Transform parent, string name, string text, Color color, float width)
    {
        // 使用Unity的DefaultControls创建Button
        UnityEngine.UI.DefaultControls.Resources resources = new UnityEngine.UI.DefaultControls.Resources();
        GameObject buttonObj = UnityEngine.UI.DefaultControls.CreateButton(resources);
        buttonObj.name = name;
        buttonObj.transform.SetParent(parent, false);
        
        // 设置大小
        RectTransform rect = buttonObj.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(width, 50);
        
        // 设置按钮颜色
        Image image = buttonObj.GetComponent<Image>();
        if (image != null)
        {
            image.color = color;
        }
        
        // 设置按钮颜色过渡
        Button button = buttonObj.GetComponent<Button>();
        if (button != null)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = new Color(Mathf.Min(1f, color.r * 1.2f), Mathf.Min(1f, color.g * 1.2f), Mathf.Min(1f, color.b * 1.2f));
            colors.pressedColor = new Color(color.r * 0.8f, color.g * 0.8f, color.b * 0.8f);
            button.colors = colors;
        }
        
        // 设置按钮文本
        Transform textTransform = buttonObj.transform.Find("Text");
        if (textTransform != null)
        {
            Text textComponent = textTransform.GetComponent<Text>();
            if (textComponent != null)
            {
                textComponent.text = text;
                textComponent.fontSize = 24;
                textComponent.color = Color.white;
                textComponent.alignment = TextAnchor.MiddleCenter;
                textComponent.fontStyle = FontStyle.Bold;
            }
        }
        
        return buttonObj;
    }
    
    /// <summary>
    /// 添加场景到Build Settings
    /// </summary>
    void AddSceneToBuildSettings(string scenePath)
    {
        // 检查场景文件是否存在
        if (!File.Exists(scenePath))
        {
            Debug.LogWarning($"场景文件不存在: {scenePath}");
            EditorUtility.DisplayDialog("错误", $"场景文件不存在: {scenePath}", "确定");
            return;
        }
        
        // 获取当前Build Settings中的所有场景
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        
        // 检查场景是否已经在Build Settings中
        bool sceneExists = scenes.Any(s => s.path == scenePath);
        
        if (!sceneExists)
        {
            // 添加新场景
            EditorBuildSettingsScene newScene = new EditorBuildSettingsScene(scenePath, true);
            scenes.Add(newScene);
            
            // 设置Build Settings
            EditorBuildSettings.scenes = scenes.ToArray();
            
            Debug.Log($"已添加场景到Build Settings: {scenePath}");
        }
        else
        {
            Debug.Log($"场景已在Build Settings中: {scenePath}");
        }
    }
    
    /// <summary>
    /// 添加所有场景到Build Settings
    /// </summary>
    void AddAllScenesToBuildSettings()
    {
        // 尝试多个可能的场景目录
        string[] possibleDirectories = {
            "Assets/Olympic_Stadium",
            "Assets/Scenes"
        };
        
        List<string> sceneFiles = new List<string>();
        
        foreach (string directory in possibleDirectories)
        {
            if (Directory.Exists(directory))
            {
                string[] files = Directory.GetFiles(directory, "*.unity", SearchOption.TopDirectoryOnly);
                sceneFiles.AddRange(files);
            }
        }
        
        if (sceneFiles.Count == 0)
        {
            Debug.LogWarning("未找到场景文件");
            EditorUtility.DisplayDialog("提示", "未找到场景文件", "确定");
            return;
        }
        
        // 获取当前Build Settings中的所有场景
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        int addedCount = 0;
        
        foreach (string sceneFile in sceneFiles)
        {
            string scenePath = sceneFile.Replace('\\', '/');
            
            // 检查场景是否已经在Build Settings中
            bool sceneExists = scenes.Any(s => s.path == scenePath);
            
            if (!sceneExists)
            {
                // 添加新场景
                EditorBuildSettingsScene newScene = new EditorBuildSettingsScene(scenePath, true);
                scenes.Add(newScene);
                addedCount++;
                Debug.Log($"已添加场景: {scenePath}");
            }
        }
        
        // 设置Build Settings
        EditorBuildSettings.scenes = scenes.ToArray();
        
        Debug.Log($"已添加 {addedCount} 个场景到Build Settings");
    }
    
    /// <summary>
    /// 修复所有场景名称引用
    /// </summary>
    void FixSceneNames()
    {
        // 查找所有LoginController
        LoginController[] loginControllers = Resources.FindObjectsOfTypeAll<LoginController>();
        foreach (LoginController controller in loginControllers)
        {
            if (controller != null)
            {
                SerializedObject so = new SerializedObject(controller);
                SerializedProperty prop = so.FindProperty("registerSceneName");
                if (prop != null && prop.stringValue != "Register")
                {
                    prop.stringValue = "Register";
                    Debug.Log($"修复 LoginController 的 registerSceneName: {prop.stringValue} -> Register");
                }
                so.ApplyModifiedProperties();
            }
        }
        
        // 查找所有RegisterController
        RegisterController[] registerControllers = Resources.FindObjectsOfTypeAll<RegisterController>();
        foreach (RegisterController controller in registerControllers)
        {
            if (controller != null)
            {
                SerializedObject so = new SerializedObject(controller);
                SerializedProperty prop = so.FindProperty("loginSceneName");
                if (prop != null && prop.stringValue != "login")
                {
                    prop.stringValue = "login";
                    Debug.Log($"修复 RegisterController 的 loginSceneName: {prop.stringValue} -> login");
                }
                so.ApplyModifiedProperties();
            }
        }
        
        Debug.Log("场景名称修复完成");
    }
    
    /// <summary>
    /// 创建联机菜单UI
    /// </summary>
    void CreateMultiplayerLobbyUI()
    {
        // 检查是否已有Canvas
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            // 创建Canvas
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
        }
        
        // 设置Canvas背景（使用主界面配色）
        Image canvasBg = canvas.GetComponent<Image>();
        if (canvasBg == null)
        {
            canvasBg = canvas.gameObject.AddComponent<Image>();
        }
        canvasBg.color = backgroundColor; // 浅米色背景
        
        // 创建状态文字（顶部居中，直接放在Canvas上，不创建主面板）
        GameObject statusTextObj = CreateText(canvas.transform, "StatusText", "连接中", 52, Color.black, TextAnchor.MiddleCenter);
        RectTransform statusRect = statusTextObj.GetComponent<RectTransform>();
        statusRect.anchorMin = new Vector2(0.5f, 1f);
        statusRect.anchorMax = new Vector2(0.5f, 1f);
        statusRect.sizeDelta = new Vector2(400, 70);
        statusRect.anchoredPosition = new Vector2(0, -40);
        Text statusText = statusTextObj.GetComponent<Text>();
        statusText.fontStyle = FontStyle.Bold;
        
        // 创建左侧玩家区域（代跑者）- 使用更柔和的背景色，接近主界面
        GameObject leftPlayerPanel = CreatePanel(canvas.transform, "LeftPlayerPanel", new Color(panelColor.r, panelColor.g, panelColor.b, 0.95f));
        RectTransform leftPanelRect = leftPlayerPanel.GetComponent<RectTransform>();
        leftPanelRect.anchorMin = new Vector2(0.02f, 0.12f);
        leftPanelRect.anchorMax = new Vector2(0.48f, 0.88f);
        leftPanelRect.sizeDelta = Vector2.zero;
        leftPanelRect.anchoredPosition = Vector2.zero;
        
        // 添加左侧面板的柔和边框（更淡的颜色）
        GameObject leftBorderObj = new GameObject("LeftBorder");
        leftBorderObj.transform.SetParent(leftPlayerPanel.transform, false);
        Image leftBorderImage = leftBorderObj.AddComponent<Image>();
        leftBorderImage.color = new Color(0.88f, 0.88f, 0.88f, 0.6f);
        RectTransform leftBorderRect = leftBorderObj.GetComponent<RectTransform>();
        leftBorderRect.anchorMin = Vector2.zero;
        leftBorderRect.anchorMax = Vector2.one;
        leftBorderRect.sizeDelta = new Vector2(2, 2);
        leftBorderRect.anchoredPosition = Vector2.zero;
        
        // 代跑者用户名（初始隐藏，在面板顶部）
        GameObject runnerUsernameObj = CreateText(leftPlayerPanel.transform, "RunnerUsernameText", "用户: XXXXX", 24, Color.black, TextAnchor.MiddleLeft);
        RectTransform runnerUsernameRect = runnerUsernameObj.GetComponent<RectTransform>();
        runnerUsernameRect.anchorMin = new Vector2(0.05f, 0.85f);
        runnerUsernameRect.anchorMax = new Vector2(0.95f, 0.95f);
        runnerUsernameRect.sizeDelta = Vector2.zero;
        runnerUsernameRect.anchoredPosition = Vector2.zero;
        runnerUsernameObj.SetActive(false);
        Text runnerUsernameText = runnerUsernameObj.GetComponent<Text>();
        runnerUsernameText.fontStyle = FontStyle.Bold;
        
        // 代跑者按钮（绿色，正常大小，在中间）
        GameObject runnerButtonObj = CreateButton(leftPlayerPanel.transform, "RunnerButton", "代跑者", loginButtonColor, 200);
        RectTransform runnerButtonRect = runnerButtonObj.GetComponent<RectTransform>();
        runnerButtonRect.anchorMin = new Vector2(0.5f, 0.5f);
        runnerButtonRect.anchorMax = new Vector2(0.5f, 0.5f);
        runnerButtonRect.sizeDelta = new Vector2(200, 50);
        runnerButtonRect.anchoredPosition = Vector2.zero;
        
        // 代跑者图片占位符（在按钮下方，靠近底部）
        GameObject runnerImageObj = new GameObject("RunnerImagePlaceholder");
        runnerImageObj.transform.SetParent(leftPlayerPanel.transform, false);
        Image runnerImage = runnerImageObj.AddComponent<Image>();
        runnerImage.color = new Color(0.94f, 0.94f, 0.94f);
        RectTransform runnerImageRect = runnerImageObj.GetComponent<RectTransform>();
        runnerImageRect.anchorMin = new Vector2(0.1f, 0.05f);
        runnerImageRect.anchorMax = new Vector2(0.9f, 0.35f);
        runnerImageRect.sizeDelta = Vector2.zero;
        runnerImageRect.anchoredPosition = Vector2.zero;
        
        // 添加图片占位符的柔和边框
        GameObject runnerImageBorderObj = new GameObject("ImageBorder");
        runnerImageBorderObj.transform.SetParent(runnerImageObj.transform, false);
        Image runnerImageBorder = runnerImageBorderObj.AddComponent<Image>();
        runnerImageBorder.color = new Color(0.82f, 0.82f, 0.82f, 0.5f);
        RectTransform runnerImageBorderRect = runnerImageBorderObj.GetComponent<RectTransform>();
        runnerImageBorderRect.anchorMin = Vector2.zero;
        runnerImageBorderRect.anchorMax = Vector2.one;
        runnerImageBorderRect.sizeDelta = new Vector2(1.5f, 1.5f);
        runnerImageBorderRect.anchoredPosition = Vector2.zero;
        
        // 在图片占位符上添加"图片"文字
        GameObject runnerImageTextObj = CreateText(runnerImageObj.transform, "ImageText", "图片", 34, new Color(0.65f, 0.65f, 0.65f), TextAnchor.MiddleCenter);
        RectTransform runnerImageTextRect = runnerImageTextObj.GetComponent<RectTransform>();
        runnerImageTextRect.anchorMin = Vector2.zero;
        runnerImageTextRect.anchorMax = Vector2.one;
        runnerImageTextRect.sizeDelta = Vector2.zero;
        runnerImageTextRect.anchoredPosition = Vector2.zero;
        
        // 创建右侧玩家区域（学生会）- 使用更柔和的背景色
        GameObject rightPlayerPanel = CreatePanel(canvas.transform, "RightPlayerPanel", new Color(panelColor.r, panelColor.g, panelColor.b, 0.95f));
        RectTransform rightPanelRect = rightPlayerPanel.GetComponent<RectTransform>();
        rightPanelRect.anchorMin = new Vector2(0.52f, 0.12f);
        rightPanelRect.anchorMax = new Vector2(0.98f, 0.88f);
        rightPanelRect.sizeDelta = Vector2.zero;
        rightPanelRect.anchoredPosition = Vector2.zero;
        
        // 添加右侧面板的柔和边框
        GameObject rightBorderObj = new GameObject("RightBorder");
        rightBorderObj.transform.SetParent(rightPlayerPanel.transform, false);
        Image rightBorderImage = rightBorderObj.AddComponent<Image>();
        rightBorderImage.color = new Color(0.88f, 0.88f, 0.88f, 0.6f);
        RectTransform rightBorderRect = rightBorderObj.GetComponent<RectTransform>();
        rightBorderRect.anchorMin = Vector2.zero;
        rightBorderRect.anchorMax = Vector2.one;
        rightBorderRect.sizeDelta = new Vector2(2, 2);
        rightBorderRect.anchoredPosition = Vector2.zero;
        
        // 学生会用户名（初始隐藏，在面板顶部）
        GameObject studentCouncilUsernameObj = CreateText(rightPlayerPanel.transform, "StudentCouncilUsernameText", "用户: XXXXX", 24, Color.black, TextAnchor.MiddleLeft);
        RectTransform studentCouncilUsernameRect = studentCouncilUsernameObj.GetComponent<RectTransform>();
        studentCouncilUsernameRect.anchorMin = new Vector2(0.05f, 0.85f);
        studentCouncilUsernameRect.anchorMax = new Vector2(0.95f, 0.95f);
        studentCouncilUsernameRect.sizeDelta = Vector2.zero;
        studentCouncilUsernameRect.anchoredPosition = Vector2.zero;
        studentCouncilUsernameObj.SetActive(false);
        Text studentCouncilUsernameText = studentCouncilUsernameObj.GetComponent<Text>();
        studentCouncilUsernameText.fontStyle = FontStyle.Bold;
        
        // 学生会按钮（蓝色，正常大小，在中间）
        GameObject studentCouncilButtonObj = CreateButton(rightPlayerPanel.transform, "StudentCouncilButton", "学生会", registerButtonColor, 200);
        RectTransform studentCouncilButtonRect = studentCouncilButtonObj.GetComponent<RectTransform>();
        studentCouncilButtonRect.anchorMin = new Vector2(0.5f, 0.5f);
        studentCouncilButtonRect.anchorMax = new Vector2(0.5f, 0.5f);
        studentCouncilButtonRect.sizeDelta = new Vector2(200, 50);
        studentCouncilButtonRect.anchoredPosition = Vector2.zero;
        
        // 学生会图片占位符（在按钮下方，靠近底部）
        GameObject studentCouncilImageObj = new GameObject("StudentCouncilImagePlaceholder");
        studentCouncilImageObj.transform.SetParent(rightPlayerPanel.transform, false);
        Image studentCouncilImage = studentCouncilImageObj.AddComponent<Image>();
        studentCouncilImage.color = new Color(0.94f, 0.94f, 0.94f);
        RectTransform studentCouncilImageRect = studentCouncilImageObj.GetComponent<RectTransform>();
        studentCouncilImageRect.anchorMin = new Vector2(0.1f, 0.05f);
        studentCouncilImageRect.anchorMax = new Vector2(0.9f, 0.35f);
        studentCouncilImageRect.sizeDelta = Vector2.zero;
        studentCouncilImageRect.anchoredPosition = Vector2.zero;
        
        // 添加图片占位符的柔和边框
        GameObject studentCouncilImageBorderObj = new GameObject("ImageBorder");
        studentCouncilImageBorderObj.transform.SetParent(studentCouncilImageObj.transform, false);
        Image studentCouncilImageBorder = studentCouncilImageBorderObj.AddComponent<Image>();
        studentCouncilImageBorder.color = new Color(0.82f, 0.82f, 0.82f, 0.5f);
        RectTransform studentCouncilImageBorderRect = studentCouncilImageBorderObj.GetComponent<RectTransform>();
        studentCouncilImageBorderRect.anchorMin = Vector2.zero;
        studentCouncilImageBorderRect.anchorMax = Vector2.one;
        studentCouncilImageBorderRect.sizeDelta = new Vector2(1.5f, 1.5f);
        studentCouncilImageBorderRect.anchoredPosition = Vector2.zero;
        
        // 在图片占位符上添加"图片"文字
        GameObject studentCouncilImageTextObj = CreateText(studentCouncilImageObj.transform, "ImageText", "图片", 34, new Color(0.65f, 0.65f, 0.65f), TextAnchor.MiddleCenter);
        RectTransform studentCouncilImageTextRect = studentCouncilImageTextObj.GetComponent<RectTransform>();
        studentCouncilImageTextRect.anchorMin = Vector2.zero;
        studentCouncilImageTextRect.anchorMax = Vector2.one;
        studentCouncilImageTextRect.sizeDelta = Vector2.zero;
        studentCouncilImageTextRect.anchoredPosition = Vector2.zero;
        
        // 创建底部按钮区域（透明背景）
        GameObject bottomPanel = CreatePanel(canvas.transform, "BottomPanel", new Color(1f, 1f, 1f, 0f));
        RectTransform bottomPanelRect = bottomPanel.GetComponent<RectTransform>();
        bottomPanelRect.anchorMin = new Vector2(0f, 0f);
        bottomPanelRect.anchorMax = new Vector2(1f, 0.1f);
        bottomPanelRect.sizeDelta = Vector2.zero;
        bottomPanelRect.anchoredPosition = Vector2.zero;
        
        // 开始游戏按钮（绿色，使用主界面配色）
        GameObject startGameButtonObj = CreateButton(bottomPanel.transform, "StartGameButton", "开始游戏", loginButtonColor, 200);
        RectTransform startGameButtonRect = startGameButtonObj.GetComponent<RectTransform>();
        startGameButtonRect.anchorMin = new Vector2(0.25f, 0.5f);
        startGameButtonRect.anchorMax = new Vector2(0.25f, 0.5f);
        startGameButtonRect.sizeDelta = new Vector2(200, 50);
        startGameButtonRect.anchoredPosition = Vector2.zero;
        
        // 返回按钮（红色，使用主界面配色）
        GameObject returnButtonObj = CreateButton(bottomPanel.transform, "ReturnButton", "返回", backButtonColor, 200);
        RectTransform returnButtonRect = returnButtonObj.GetComponent<RectTransform>();
        returnButtonRect.anchorMin = new Vector2(0.75f, 0.5f);
        returnButtonRect.anchorMax = new Vector2(0.75f, 0.5f);
        returnButtonRect.sizeDelta = new Vector2(200, 50);
        returnButtonRect.anchoredPosition = Vector2.zero;
        
        // 创建MultiplayerLobbyController
        GameObject controllerObj = new GameObject("MultiplayerLobbyController");
        MultiplayerLobbyController lobbyController = controllerObj.AddComponent<MultiplayerLobbyController>();
        
        // 设置引用
        SerializedObject serializedController = new SerializedObject(lobbyController);
        serializedController.FindProperty("statusText").objectReferenceValue = statusTextObj.GetComponent<Text>();
        serializedController.FindProperty("runnerButton").objectReferenceValue = runnerButtonObj.GetComponent<Button>();
        serializedController.FindProperty("studentCouncilButton").objectReferenceValue = studentCouncilButtonObj.GetComponent<Button>();
        serializedController.FindProperty("runnerUsernameText").objectReferenceValue = runnerUsernameObj.GetComponent<Text>();
        serializedController.FindProperty("studentCouncilUsernameText").objectReferenceValue = studentCouncilUsernameObj.GetComponent<Text>();
        serializedController.FindProperty("runnerImagePlaceholder").objectReferenceValue = runnerImage;
        serializedController.FindProperty("studentCouncilImagePlaceholder").objectReferenceValue = studentCouncilImage;
        serializedController.FindProperty("startGameButton").objectReferenceValue = startGameButtonObj.GetComponent<Button>();
        serializedController.FindProperty("returnButton").objectReferenceValue = returnButtonObj.GetComponent<Button>();
        serializedController.FindProperty("menuSceneName").stringValue = menuSceneName;
        serializedController.FindProperty("gameSceneName").stringValue = "GameScene";
        serializedController.ApplyModifiedProperties();
        
        // 添加AudioSource
        AudioSource audioSource = controllerObj.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        
        Debug.Log("联机菜单UI创建完成！");
        EditorUtility.DisplayDialog("完成", "联机菜单UI已创建！\n请记得在Inspector中设置音效文件。", "确定");
    }
    
    /// <summary>
    /// 创建联机菜单场景
    /// </summary>
    void CreateMultiplayerLobbyScene()
    {
        string sceneName = "MultiplayerLobby";
        string scenePath = $"Assets/Olympic_Stadium/{sceneName}.unity";
        
        // 创建新场景
        UnityEngine.SceneManagement.Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects);
        
        // 创建UI
        CreateMultiplayerLobbyUI();
        
        // 保存场景
        EditorSceneManager.SaveScene(newScene, scenePath);
        
        // 添加到Build Settings
        AddSceneToBuildSettings(scenePath);
        
        Debug.Log($"联机菜单场景创建完成: {scenePath}");
        EditorUtility.DisplayDialog("完成", $"联机菜单场景已创建并添加到Build Settings！\n场景路径: {scenePath}", "确定");
    }
    
    /// <summary>
    /// 创建联机选择界面UI（类似登录界面）
    /// </summary>
    void CreateMultiplayerMenuUI()
    {
        // 检查是否已有Canvas
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            // 创建Canvas
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
            
            // 创建EventSystem
            if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                GameObject eventSystemObj = new GameObject("EventSystem");
                eventSystemObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
                eventSystemObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }
        }
        
        // 设置Canvas背景
        Image canvasBg = canvas.GetComponent<Image>();
        if (canvasBg == null)
        {
            canvasBg = canvas.gameObject.AddComponent<Image>();
        }
        canvasBg.color = backgroundColor;
        
        // 创建主面板
        GameObject panelObj = CreatePanel(canvas.transform, "MultiplayerPanel", panelColor);
        RectTransform panelRect = panelObj.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(600, 500);
        panelRect.anchoredPosition = Vector2.zero;
        
        // 创建标题
        GameObject titleObj = CreateText(panelObj.transform, "TitleText", "请输入房间号", 48, Color.black, TextAnchor.MiddleCenter);
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 1f);
        titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(400, 80);
        titleRect.anchoredPosition = new Vector2(0, -30);
        
        // 创建房间号输入框
        GameObject roomCodeInputObj = CreateInputField(panelObj.transform, "RoomCodeInput", "房间号（6位数字）", 400);
        RectTransform roomCodeInputRect = roomCodeInputObj.GetComponent<RectTransform>();
        roomCodeInputRect.anchorMin = new Vector2(0.5f, 0.5f);
        roomCodeInputRect.anchorMax = new Vector2(0.5f, 0.5f);
        roomCodeInputRect.sizeDelta = new Vector2(400, 50);
        roomCodeInputRect.anchoredPosition = new Vector2(0, 50);
        
        // 限制输入为数字，最多6位
        InputField roomCodeInput = roomCodeInputObj.GetComponent<InputField>();
        if (roomCodeInput != null)
        {
            roomCodeInput.contentType = InputField.ContentType.IntegerNumber;
            roomCodeInput.characterLimit = 6;
        }
        
        // 创建房间按钮
        GameObject createRoomButtonObj = CreateButton(panelObj.transform, "CreateRoomButton", "创建房间", loginButtonColor, 200);
        RectTransform createRoomButtonRect = createRoomButtonObj.GetComponent<RectTransform>();
        createRoomButtonRect.anchorMin = new Vector2(0.5f, 0.5f);
        createRoomButtonRect.anchorMax = new Vector2(0.5f, 0.5f);
        createRoomButtonRect.sizeDelta = new Vector2(200, 50);
        createRoomButtonRect.anchoredPosition = new Vector2(-110, -50);
        
        // 加入房间按钮
        GameObject joinRoomButtonObj = CreateButton(panelObj.transform, "JoinRoomButton", "加入房间", registerButtonColor, 200);
        RectTransform joinRoomButtonRect = joinRoomButtonObj.GetComponent<RectTransform>();
        joinRoomButtonRect.anchorMin = new Vector2(0.5f, 0.5f);
        joinRoomButtonRect.anchorMax = new Vector2(0.5f, 0.5f);
        joinRoomButtonRect.sizeDelta = new Vector2(200, 50);
        joinRoomButtonRect.anchoredPosition = new Vector2(110, -50);
        
        // 返回按钮
        GameObject returnButtonObj = CreateButton(panelObj.transform, "ReturnButton", "返回", backButtonColor, 200);
        RectTransform returnButtonRect = returnButtonObj.GetComponent<RectTransform>();
        returnButtonRect.anchorMin = new Vector2(0.5f, 0.5f);
        returnButtonRect.anchorMax = new Vector2(0.5f, 0.5f);
        returnButtonRect.sizeDelta = new Vector2(200, 50);
        returnButtonRect.anchoredPosition = new Vector2(0, -120);
        
        // 创建消息文本
        GameObject messageObj = CreateText(panelObj.transform, "MessageText", "", 24, Color.red, TextAnchor.MiddleCenter);
        RectTransform messageRect = messageObj.GetComponent<RectTransform>();
        messageRect.anchorMin = new Vector2(0.5f, 0.5f);
        messageRect.anchorMax = new Vector2(0.5f, 0.5f);
        messageRect.sizeDelta = new Vector2(400, 40);
        messageRect.anchoredPosition = new Vector2(0, -190);
        
        // 创建MultiplayerMenuController
        GameObject controllerObj = new GameObject("MultiplayerMenuController");
        MultiplayerMenuController menuController = controllerObj.AddComponent<MultiplayerMenuController>();
        
        // 设置引用
        SerializedObject serializedController = new SerializedObject(menuController);
        serializedController.FindProperty("roomCodeInput").objectReferenceValue = roomCodeInputObj.GetComponent<InputField>();
        serializedController.FindProperty("createRoomButton").objectReferenceValue = createRoomButtonObj.GetComponent<Button>();
        serializedController.FindProperty("joinRoomButton").objectReferenceValue = joinRoomButtonObj.GetComponent<Button>();
        serializedController.FindProperty("returnButton").objectReferenceValue = returnButtonObj.GetComponent<Button>();
        serializedController.FindProperty("messageText").objectReferenceValue = messageObj.GetComponent<Text>();
        serializedController.FindProperty("menuSceneName").stringValue = menuSceneName;
        serializedController.FindProperty("lobbySceneName").stringValue = "MultiplayerLobby";
        serializedController.ApplyModifiedProperties();
        
        // 添加AudioSource
        AudioSource audioSource = controllerObj.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        
        Debug.Log("联机选择界面UI创建完成！");
        EditorUtility.DisplayDialog("完成", "联机选择界面UI已创建！\n请记得在Inspector中设置音效文件。", "确定");
    }
    
    /// <summary>
    /// 创建联机选择场景
    /// </summary>
    void CreateMultiplayerMenuScene()
    {
        string sceneName = "MultiplayerMenu";
        string scenePath = $"Assets/Olympic_Stadium/{sceneName}.unity";
        
        // 创建新场景
        UnityEngine.SceneManagement.Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects);
        
        // 创建UI
        CreateMultiplayerMenuUI();
        
        // 保存场景
        EditorSceneManager.SaveScene(newScene, scenePath);
        
        // 添加到Build Settings
        AddSceneToBuildSettings(scenePath);
        
        Debug.Log($"联机选择场景创建完成: {scenePath}");
        EditorUtility.DisplayDialog("完成", $"联机选择场景已创建并添加到Build Settings！\n场景路径: {scenePath}", "确定");
    }
}
