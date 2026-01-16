using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

/// <summary>
/// UI适配修复工具 - 修复登录、注册、联机页面的Canvas缩放设置
/// </summary>
public class UIFixTool : EditorWindow
{
    [MenuItem("Tools/UI工具/修复UI适配问题")]
    public static void ShowWindow()
    {
        GetWindow<UIFixTool>("UI适配修复工具");
    }

    void OnGUI()
    {
        GUILayout.Label("UI适配修复工具", EditorStyles.boldLabel);
        GUILayout.Space(10);

        GUILayout.Label("此工具将修复以下场景的Canvas缩放设置：");
        GUILayout.Label("- login.unity (登录页面)");
        GUILayout.Label("- Register.unity (注册页面)");
        GUILayout.Label("- choice.unity (联机选择页面)");
        GUILayout.Label("- online.unity (联机大厅页面)");
        GUILayout.Space(10);

        if (GUILayout.Button("修复所有场景的UI适配", GUILayout.Height(30)))
        {
            FixAllScenes();
        }

        GUILayout.Space(10);
        GUILayout.Label("单独修复：", EditorStyles.boldLabel);

        if (GUILayout.Button("修复登录页面"))
        {
            FixScene("Assets/Olympic_Stadium/login.unity");
        }

        if (GUILayout.Button("修复注册页面"))
        {
            FixScene("Assets/Olympic_Stadium/Register.unity");
        }

        if (GUILayout.Button("修复联机选择页面"))
        {
            FixScene("Assets/Olympic_Stadium/choice.unity");
        }

        if (GUILayout.Button("修复联机大厅页面"))
        {
            FixScene("Assets/Olympic_Stadium/online.unity");
        }
    }

    void FixAllScenes()
    {
        string[] scenes = new string[]
        {
            "Assets/Olympic_Stadium/login.unity",
            "Assets/Olympic_Stadium/Register.unity",
            "Assets/Olympic_Stadium/choice.unity",
            "Assets/Olympic_Stadium/online.unity"
        };

        foreach (var scenePath in scenes)
        {
            FixScene(scenePath);
        }

        EditorUtility.DisplayDialog("完成", "所有场景的UI适配已修复！", "确定");
    }

    void FixScene(string scenePath)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        if (scene == null || !scene.IsValid())
        {
            Debug.LogError($"UIFixTool: 无法打开场景: {scenePath}");
            return;
        }

        bool modified = false;

        // 查找所有Canvas
        Canvas[] canvases = Object.FindObjectsOfType<Canvas>();
        foreach (var canvas in canvases)
        {
            // 获取或添加CanvasScaler
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = canvas.gameObject.AddComponent<CanvasScaler>();
                modified = true;
                Debug.Log($"UIFixTool: 为 {canvas.name} 添加了 CanvasScaler");
            }

            // 设置CanvasScaler属性
            if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                modified = true;
            }

            if (scaler.referenceResolution != new Vector2(1920, 1080))
            {
                scaler.referenceResolution = new Vector2(1920, 1080);
                modified = true;
            }

            if (scaler.screenMatchMode != CanvasScaler.ScreenMatchMode.MatchWidthOrHeight)
            {
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                modified = true;
            }

            if (scaler.matchWidthOrHeight != 0.5f)
            {
                scaler.matchWidthOrHeight = 0.5f;
                modified = true;
            }

            Debug.Log($"UIFixTool: 已修复 {canvas.name} 的CanvasScaler设置");
        }

        if (modified)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"UIFixTool: 已保存场景: {scenePath}");
        }
        else
        {
            Debug.Log($"UIFixTool: 场景 {scenePath} 无需修改");
        }
    }
}
