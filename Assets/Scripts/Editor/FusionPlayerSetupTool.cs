using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Fusion;
using FusionGame;

/// <summary>
/// Fusion 玩家对象设置工具 - 确保场景中有足够的FusionPlayer对象供两个玩家使用
/// </summary>
public static class FusionPlayerSetupTool
{
    private const string GameScenePath = "Assets/Olympic_Stadium/GameScene.unity";

    [MenuItem("Tools/联机工具/Fusion/添加第二个FusionPlayer对象（给StudentCouncil）")]
    public static void AddSecondFusionPlayer()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        var activeScene = SceneManager.GetActiveScene().path;

        try
        {
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            
            // 查找所有现有的FusionPlayer对象
            var existingPlayers = Object.FindObjectsOfType<FusionPlayer>(true);
            Debug.Log($"FusionPlayerSetupTool: 找到 {existingPlayers.Length} 个现有的FusionPlayer对象");

            // 检查是否已经有第二个FusionPlayer对象（隐藏的，给StudentCouncil使用）
            GameObject studentCouncilPlayer = null;
            foreach (var fp in existingPlayers)
            {
                if (fp.gameObject.name.Contains("StudentCouncil") || 
                    fp.gameObject.name.Contains("Hidden") ||
                    !fp.gameObject.activeSelf)
                {
                    studentCouncilPlayer = fp.gameObject;
                    Debug.Log($"FusionPlayerSetupTool: 找到现有的StudentCouncil FusionPlayer对象: {studentCouncilPlayer.name}");
                    break;
                }
            }

            if (studentCouncilPlayer == null)
            {
                // 创建新的隐藏FusionPlayer对象
                studentCouncilPlayer = new GameObject("FusionPlayer_StudentCouncil_Hidden");
                Undo.RegisterCreatedObjectUndo(studentCouncilPlayer, "创建StudentCouncil FusionPlayer对象");
                
                // 注意：保持激活状态，因为NetworkObject需要对象激活才能正常工作
                // 但我们会将其放在远离场景的位置，并且FusionPlayer会在运行时自动禁用它
                
                // 设置位置远离场景中心（避免干扰）
                studentCouncilPlayer.transform.position = new Vector3(1000f, -1000f, 1000f);
                
                Debug.Log("FusionPlayerSetupTool: 创建新的StudentCouncil FusionPlayer对象");
            }
            else
            {
                Debug.Log($"FusionPlayerSetupTool: 使用现有的StudentCouncil FusionPlayer对象: {studentCouncilPlayer.name}");
                
                // 确保现有对象是激活的（NetworkObject需要）
                if (!studentCouncilPlayer.activeSelf)
                {
                    studentCouncilPlayer.SetActive(true);
                    Debug.Log("FusionPlayerSetupTool: 已激活现有的StudentCouncil FusionPlayer对象（NetworkObject需要）");
                }
            }

            // 确保有NetworkObject组件
            var netObj = studentCouncilPlayer.GetComponent<NetworkObject>();
            if (netObj == null)
            {
                netObj = Undo.AddComponent<NetworkObject>(studentCouncilPlayer);
                Debug.Log("FusionPlayerSetupTool: 已添加NetworkObject组件");
            }

            // 确保有CharacterController组件（FusionPlayer需要）
            var charController = studentCouncilPlayer.GetComponent<CharacterController>();
            if (charController == null)
            {
                charController = Undo.AddComponent<CharacterController>(studentCouncilPlayer);
                // 设置一个合理的CharacterController参数
                // 注意：stepOffset必须 <= height（Unity的要求）
                charController.height = 2f;
                charController.radius = 0.5f;
                charController.center = new Vector3(0f, 1f, 0f);
                charController.stepOffset = 0.3f; // 必须 <= height (2f)
                charController.slopeLimit = 45f;
                Debug.Log("FusionPlayerSetupTool: 已添加CharacterController组件");
            }
            else
            {
                // 如果已存在，确保参数正确
                // stepOffset必须 <= height
                if (charController.stepOffset > charController.height)
                {
                    charController.stepOffset = Mathf.Max(0.1f, charController.height - 0.1f);
                    Debug.Log($"FusionPlayerSetupTool: 已修复CharacterController的stepOffset参数 (height: {charController.height}, stepOffset: {charController.stepOffset})");
                }
                
                // 同时确保stepOffset <= height + radius * 2（Unity的另一个要求）
                float maxStepOffset = charController.height + charController.radius * 2;
                if (charController.stepOffset > maxStepOffset)
                {
                    charController.stepOffset = Mathf.Max(0.1f, maxStepOffset - 0.1f);
                    Debug.Log($"FusionPlayerSetupTool: 已修复CharacterController的stepOffset参数 (max: {maxStepOffset}, stepOffset: {charController.stepOffset})");
                }
            }

            // 确保有FusionPlayer组件
            var fusionPlayer = studentCouncilPlayer.GetComponent<FusionPlayer>();
            if (fusionPlayer == null)
            {
                fusionPlayer = Undo.AddComponent<FusionPlayer>(studentCouncilPlayer);
                Debug.Log("FusionPlayerSetupTool: 已添加FusionPlayer组件");
            }

            // 确保对象有正确的标签（可选）
            if (!studentCouncilPlayer.CompareTag("Untagged"))
            {
                // 保持为Untagged，避免与玩家对象混淆
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            // 统计信息
            var allPlayers = Object.FindObjectsOfType<FusionPlayer>(true);
            int activeCount = 0;
            int hiddenCount = 0;
            foreach (var fp in allPlayers)
            {
                if (fp.gameObject.activeSelf)
                    activeCount++;
                else
                    hiddenCount++;
            }

            EditorUtility.DisplayDialog(
                "完成",
                $"已添加/更新StudentCouncil FusionPlayer对象！\n\n" +
                $"统计信息：\n" +
                $"- 总FusionPlayer对象数: {allPlayers.Length}\n" +
                $"- 激活的对象: {activeCount}\n" +
                $"- 隐藏的对象: {hiddenCount}\n\n" +
                $"注意：\n" +
                $"1. StudentCouncil的FusionPlayer对象用于接收输入控制NPC\n" +
                $"2. 该对象位置已设置为远离场景中心，避免干扰\n" +
                $"3. FusionPlayer会在运行时根据角色自动禁用玩家对象\n" +
                $"4. 现在两个玩家都能正确分配到FusionPlayer对象了！",
                "确定"
            );
        }
        catch (System.Exception e)
        {
            EditorUtility.DisplayDialog(
                "错误",
                $"添加FusionPlayer对象时出错：\n{e.Message}\n\n请检查场景路径是否正确。",
                "确定"
            );
            Debug.LogError($"FusionPlayerSetupTool: 错误 - {e.Message}\n{e.StackTrace}");
        }
        finally
        {
            // 恢复原场景
            if (!string.IsNullOrEmpty(activeScene))
            {
                EditorSceneManager.OpenScene(activeScene);
            }
        }
    }

    [MenuItem("Tools/联机工具/Fusion/检查FusionPlayer对象状态")]
    public static void CheckFusionPlayerStatus()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "GameScene")
        {
            EditorUtility.DisplayDialog(
                "提示",
                "请先打开GameScene场景，然后再运行此工具。",
                "确定"
            );
            return;
        }

        var allPlayers = Object.FindObjectsOfType<FusionPlayer>(true);
        var activePlayers = new System.Collections.Generic.List<FusionPlayer>();
        var hiddenPlayers = new System.Collections.Generic.List<FusionPlayer>();

        foreach (var fp in allPlayers)
        {
            if (fp.gameObject.activeSelf)
                activePlayers.Add(fp);
            else
                hiddenPlayers.Add(fp);
        }

        string message = $"FusionPlayer对象状态检查：\n\n";
        message += $"总对象数: {allPlayers.Length}\n";
        message += $"激活的对象: {activePlayers.Count}\n";
        message += $"隐藏的对象: {hiddenPlayers.Count}\n\n";

        if (allPlayers.Length < 2)
        {
            message += "⚠️ 警告：场景中只有1个FusionPlayer对象！\n";
            message += "需要至少2个对象（一个给Runner，一个给StudentCouncil）\n";
            message += "请运行'添加第二个FusionPlayer对象'工具。\n\n";
        }
        else
        {
            message += "✓ 场景中有足够的FusionPlayer对象\n\n";
        }

        message += "详细信息：\n";
        foreach (var fp in activePlayers)
        {
            var netObj = fp.GetComponent<NetworkObject>();
            message += $"- 激活: {fp.gameObject.name} (NetworkObject: {(netObj != null ? "有" : "无")})\n";
        }
        foreach (var fp in hiddenPlayers)
        {
            var netObj = fp.GetComponent<NetworkObject>();
            message += $"- 隐藏: {fp.gameObject.name} (NetworkObject: {(netObj != null ? "有" : "无")})\n";
        }

        EditorUtility.DisplayDialog("FusionPlayer状态", message, "确定");
        Debug.Log($"FusionPlayerSetupTool: {message}");
    }
}
