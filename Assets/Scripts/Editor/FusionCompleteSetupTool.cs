using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Fusion;
using FusionGame;

/// <summary>
/// Fusion 完整设置工具 - 一键检查并修复所有必要的设置
/// </summary>
public static class FusionCompleteSetupTool
{
    [MenuItem("Tools/联机工具/Fusion/一键完成所有设置（推荐）")]
    public static void CompleteSetup()
    {
        // 检查当前场景
        var currentScene = EditorSceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(currentScene.path))
        {
            EditorUtility.DisplayDialog(
                "错误",
                "请先保存当前场景，然后再运行此工具。",
                "确定"
            );
            return;
        }

        // 询问用户是否继续
        if (!EditorUtility.DisplayDialog(
            "确认",
            "此工具将自动检查并修复以下内容：\n\n" +
            "1. 检查并创建 StudentCouncil 的 FusionPlayer 对象\n" +
            "2. 确保所有必要的组件已添加\n" +
            "3. 检查 NPC 对象的设置\n" +
            "4. 验证场景网络对象配置\n\n" +
            "是否继续？",
            "继续",
            "取消"
        ))
        {
            return;
        }

        bool hasChanges = false;
        System.Text.StringBuilder report = new System.Text.StringBuilder();
        report.AppendLine("=== Fusion 完整设置报告 ===\n");

        try
        {
            // 1. 检查并创建 StudentCouncil FusionPlayer 对象
            report.AppendLine("【步骤 1】检查 StudentCouncil FusionPlayer 对象");
            var studentCouncilPlayer = CheckAndCreateStudentCouncilPlayer();
            if (studentCouncilPlayer != null)
            {
                report.AppendLine($"✓ 已找到/创建 StudentCouncil 对象: {studentCouncilPlayer.name}");
                hasChanges = true;
            }
            else
            {
                report.AppendLine("✗ 未找到 StudentCouncil 对象，但已尝试创建");
            }

            // 2. 检查 Runner FusionPlayer 对象
            report.AppendLine("\n【步骤 2】检查 Runner FusionPlayer 对象");
            var runnerPlayer = CheckRunnerPlayer();
            if (runnerPlayer != null)
            {
                report.AppendLine($"✓ 已找到 Runner 对象: {runnerPlayer.name}");
            }
            else
            {
                report.AppendLine("⚠ 未找到 Runner 对象（可能需要手动添加）");
            }

            // 3. 检查并修复 NPC 对象（重要！）
            report.AppendLine("\n【步骤 3】检查并修复 NPC 对象");
            var npcFixResult = FixAllNPCs();
            report.AppendLine(npcFixResult);
            if (npcFixResult.Contains("修复") || npcFixResult.Contains("添加"))
            {
                hasChanges = true;
            }

            // 4. 验证所有 FusionPlayer 对象的组件
            report.AppendLine("\n【步骤 4】验证组件完整性");
            ValidateAllFusionPlayers();

            // 标记场景为已修改
            if (hasChanges)
            {
                EditorSceneManager.MarkSceneDirty(currentScene);
                EditorUtility.DisplayDialog(
                    "完成",
                    "设置已完成！\n\n" +
                    "请查看 Console 窗口获取详细报告。\n\n" +
                    "重要提示：\n" +
                    "1. 请保存场景（Ctrl+S）\n" +
                    "2. 确保场景已添加到 Build Settings\n" +
                    "3. 运行游戏测试功能",
                    "确定"
                );
            }
            else
            {
                EditorUtility.DisplayDialog(
                    "完成",
                    "检查完成！所有设置都已正确。\n\n" +
                    "请查看 Console 窗口获取详细报告。",
                    "确定"
                );
            }

            Debug.Log(report.ToString());
        }
        catch (System.Exception e)
        {
            EditorUtility.DisplayDialog(
                "错误",
                $"设置过程中出错：\n{e.Message}\n\n请查看 Console 获取详细信息。",
                "确定"
            );
            Debug.LogError($"FusionCompleteSetupTool: 错误 - {e.Message}\n{e.StackTrace}");
        }
    }

    /// <summary>
    /// 检查并创建 StudentCouncil FusionPlayer 对象
    /// </summary>
    static GameObject CheckAndCreateStudentCouncilPlayer()
    {
        // 查找现有的 StudentCouncil 对象
        var allPlayers = Object.FindObjectsOfType<FusionPlayer>(true);
        GameObject studentCouncilPlayer = null;

        foreach (var fp in allPlayers)
        {
            if (fp == null || fp.gameObject == null) continue;

            string objName = fp.gameObject.name;
            bool isStudentCouncil = objName.Contains("StudentCouncil") || 
                                   objName.Contains("Student Union") || 
                                   objName.Contains("StudentUnion");
            bool hasNPCTag = fp.gameObject.CompareTag("NPC");

            if (isStudentCouncil || hasNPCTag)
            {
                studentCouncilPlayer = fp.gameObject;
                Debug.Log($"FusionCompleteSetupTool: 找到现有的 StudentCouncil 对象: {objName}");
                break;
            }
        }

        // 如果没有找到，创建一个新的
        if (studentCouncilPlayer == null)
        {
            Debug.Log("FusionCompleteSetupTool: 未找到 StudentCouncil 对象，正在创建...");
            studentCouncilPlayer = new GameObject("FusionPlayer_StudentCouncil_Hidden");
            Undo.RegisterCreatedObjectUndo(studentCouncilPlayer, "创建 StudentCouncil FusionPlayer 对象");

            // 设置位置远离场景中心
            studentCouncilPlayer.transform.position = new Vector3(1000f, -1000f, 1000f);
        }

        // 确保对象激活（NetworkObject 需要）
        if (!studentCouncilPlayer.activeSelf)
        {
            studentCouncilPlayer.SetActive(true);
            Undo.RecordObject(studentCouncilPlayer, "激活 StudentCouncil 对象");
        }

        // 确保有 NetworkObject 组件
        var netObj = studentCouncilPlayer.GetComponent<NetworkObject>();
        if (netObj == null)
        {
            netObj = Undo.AddComponent<NetworkObject>(studentCouncilPlayer);
            Debug.Log("FusionCompleteSetupTool: 已添加 NetworkObject 组件");
        }

        // 确保有 CharacterController 组件
        var charController = studentCouncilPlayer.GetComponent<CharacterController>();
        if (charController == null)
        {
            charController = Undo.AddComponent<CharacterController>(studentCouncilPlayer);
            // 设置合理的参数
            charController.height = 2f;
            charController.radius = 0.5f;
            charController.center = new Vector3(0f, 1f, 0f);
            charController.stepOffset = 0.3f;
            charController.slopeLimit = 45f;
            Debug.Log("FusionCompleteSetupTool: 已添加 CharacterController 组件");
        }
        else
        {
            // 修复可能的参数问题
            if (charController.stepOffset > charController.height)
            {
                Undo.RecordObject(charController, "修复 CharacterController 参数");
                charController.stepOffset = Mathf.Max(0.1f, charController.height - 0.1f);
                Debug.Log($"FusionCompleteSetupTool: 已修复 CharacterController 的 stepOffset");
            }
        }

        // 确保有 FusionPlayer 组件
        var fusionPlayer = studentCouncilPlayer.GetComponent<FusionPlayer>();
        if (fusionPlayer == null)
        {
            fusionPlayer = Undo.AddComponent<FusionPlayer>(studentCouncilPlayer);
            Debug.Log("FusionCompleteSetupTool: 已添加 FusionPlayer 组件");
        }

        return studentCouncilPlayer;
    }

    /// <summary>
    /// 检查 Runner FusionPlayer 对象
    /// </summary>
    static GameObject CheckRunnerPlayer()
    {
        var allPlayers = Object.FindObjectsOfType<FusionPlayer>(true);

        foreach (var fp in allPlayers)
        {
            if (fp == null || fp.gameObject == null) continue;

            string objName = fp.gameObject.name;
            bool isStudentCouncil = objName.Contains("StudentCouncil") || 
                                   objName.Contains("Student Union") || 
                                   objName.Contains("StudentUnion");
            bool hasNPCTag = fp.gameObject.CompareTag("NPC");

            // 如果不是 StudentCouncil，且是玩家对象，则认为是 Runner
            if (!isStudentCouncil && !hasNPCTag)
            {
                var playerController = fp.GetComponent<PlayerController>();
                bool hasPlayerTag = fp.gameObject.CompareTag("Player");
                bool isRunner = objName.Contains("runner") || objName.Contains("Runner");

                if (isRunner || playerController != null || hasPlayerTag)
                {
                    Debug.Log($"FusionCompleteSetupTool: 找到 Runner 对象: {objName}");
                    return fp.gameObject;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// 检查并修复所有 NPC 对象（关键！）
    /// </summary>
    static string FixAllNPCs()
    {
        System.Text.StringBuilder result = new System.Text.StringBuilder();
        
        // 方法1：查找所有有 NPCController 的对象，然后找到它们的根对象
        var allNPCControllers = Object.FindObjectsOfType<NPCController>(true);
        int fixedCount = 0;
        int skippedCount = 0;
        var processedRootObjects = new System.Collections.Generic.HashSet<GameObject>();

        result.AppendLine($"找到 {allNPCControllers.Length} 个有 NPCController 的对象");

        foreach (var npcController in allNPCControllers)
        {
            if (npcController == null || npcController.gameObject == null) continue;

            // 关键：获取根对象（无论 NPCController 在哪个子对象上）
            var rootObj = npcController.transform.root.gameObject;
            
            // 如果已经处理过这个根对象，跳过
            if (processedRootObjects.Contains(rootObj))
            {
                continue;
            }

            string rootName = rootObj.name;
            string controllerObjName = npcController.gameObject.name;

            // 跳过玩家对象
            if (rootObj.CompareTag("Player") || rootObj.GetComponent<PlayerController>() != null)
            {
                skippedCount++;
                Debug.Log($"FusionCompleteSetupTool: 跳过玩家对象: {rootName}");
                continue;
            }

            // 标记为已处理
            processedRootObjects.Add(rootObj);

            bool needsFix = false;

            // 1. 确保有 CharacterController（在根对象上）
            var charController = rootObj.GetComponent<CharacterController>();
            if (charController == null)
            {
                charController = Undo.AddComponent<CharacterController>(rootObj);
                charController.height = 2f;
                charController.radius = 0.5f;
                charController.center = new Vector3(0f, 1f, 0f);
                charController.stepOffset = 0.3f;
                charController.slopeLimit = 45f;
                needsFix = true;
                Debug.Log($"FusionCompleteSetupTool: 为根对象 {rootName} 添加了 CharacterController");
            }

            // 2. 确保有 NetworkObject（Fusion 需要，在根对象上）
            var netObj = rootObj.GetComponent<NetworkObject>();
            if (netObj == null)
            {
                netObj = Undo.AddComponent<NetworkObject>(rootObj);
                needsFix = true;
                Debug.Log($"FusionCompleteSetupTool: 为根对象 {rootName} 添加了 NetworkObject");
            }

            // 3. 确保有 FusionNPC 组件（这是关键！在根对象上）
            var fusionNPC = rootObj.GetComponent<FusionNPC>();
            if (fusionNPC == null)
            {
                fusionNPC = Undo.AddComponent<FusionNPC>(rootObj);
                needsFix = true;
                Debug.Log($"FusionCompleteSetupTool: 为根对象 {rootName} 添加了 FusionNPC 组件（这是关键！）");
            }

            // 4. 确保对象激活
            if (!rootObj.activeSelf)
            {
                rootObj.SetActive(true);
                Undo.RecordObject(rootObj, "激活 NPC 对象");
                needsFix = true;
                Debug.Log($"FusionCompleteSetupTool: 激活了 NPC 根对象: {rootName}");
            }

            // 5. 确保有 NPC Tag（可选，但建议）
            if (!rootObj.CompareTag("NPC") && !rootObj.CompareTag("Player"))
            {
                // 尝试设置 NPC Tag（如果 Tag 存在）
                try
                {
                    rootObj.tag = "NPC";
                    Undo.RecordObject(rootObj, "设置 NPC Tag");
                    Debug.Log($"FusionCompleteSetupTool: 为根对象 {rootName} 设置了 NPC Tag");
                }
                catch
                {
                    // Tag 可能不存在，忽略
                }
            }

            if (needsFix)
            {
                fixedCount++;
                result.AppendLine($"  ✓ 修复了根对象: {rootName} (NPCController在: {controllerObjName})");
            }
            else
            {
                result.AppendLine($"  ✓ 根对象已配置: {rootName}");
            }
        }

        // 方法2：也查找所有有 FusionNPC 的对象，确保它们有必要的组件（只处理根对象）
        var allFusionNPCs = Object.FindObjectsOfType<FusionNPC>(true);
        result.AppendLine($"\n找到 {allFusionNPCs.Length} 个有 FusionNPC 的对象");
        
        var processedFusionNPCRoots = new System.Collections.Generic.HashSet<GameObject>();

        foreach (var fusionNPC in allFusionNPCs)
        {
            if (fusionNPC == null || fusionNPC.gameObject == null) continue;

            // 获取根对象
            var rootObj = fusionNPC.transform.root.gameObject;
            
            // 如果已经处理过，跳过
            if (processedFusionNPCRoots.Contains(rootObj))
            {
                continue;
            }
            
            processedFusionNPCRoots.Add(rootObj);
            
            string rootName = rootObj.name;

            // 跳过玩家对象
            if (rootObj.CompareTag("Player") || rootObj.GetComponent<PlayerController>() != null)
            {
                continue;
            }

            // 确保有 NetworkObject（在根对象上）
            if (rootObj.GetComponent<NetworkObject>() == null)
            {
                Undo.AddComponent<NetworkObject>(rootObj);
                Debug.Log($"FusionCompleteSetupTool: 为根对象 {rootName} 添加了 NetworkObject");
                fixedCount++;
            }

            // 确保有 CharacterController（在根对象上）
            if (rootObj.GetComponent<CharacterController>() == null)
            {
                var cc = Undo.AddComponent<CharacterController>(rootObj);
                cc.height = 2f;
                cc.radius = 0.5f;
                cc.center = new Vector3(0f, 1f, 0f);
                cc.stepOffset = 0.3f;
                cc.slopeLimit = 45f;
                Debug.Log($"FusionCompleteSetupTool: 为根对象 {rootName} 添加了 CharacterController");
                fixedCount++;
            }
        }

        result.AppendLine($"\n处理统计：");
        result.AppendLine($"  - 找到的 NPCController 对象: {allNPCControllers.Length}");
        result.AppendLine($"  - 处理的有效根对象: {processedRootObjects.Count}");
        result.AppendLine($"  - 找到的 FusionNPC 对象: {allFusionNPCs.Length}");
        result.AppendLine($"  - 处理的有效 FusionNPC 根对象: {processedFusionNPCRoots.Count}");
        
        if (fixedCount > 0)
        {
            result.AppendLine($"\n✓ 总共修复了 {fixedCount} 个 NPC 根对象");
        }
        else
        {
            result.AppendLine($"\n✓ 所有 NPC 根对象都已正确配置");
        }

        if (skippedCount > 0)
        {
            result.AppendLine($"⚠ 跳过了 {skippedCount} 个无效对象（玩家对象）");
        }
        
        // 显示实际处理的 NPC 名称
        if (processedRootObjects.Count > 0)
        {
            result.AppendLine($"\n实际处理的 NPC 根对象列表：");
            foreach (var rootObj in processedRootObjects)
            {
                if (rootObj != null)
                {
                    result.AppendLine($"  - {rootObj.name}");
                }
            }
        }

        return result.ToString();
    }

    /// <summary>
    /// 验证所有 FusionPlayer 对象的组件完整性
    /// </summary>
    static void ValidateAllFusionPlayers()
    {
        var allPlayers = Object.FindObjectsOfType<FusionPlayer>(true);
        int fixedCount = 0;

        foreach (var fp in allPlayers)
        {
            if (fp == null || fp.gameObject == null) continue;

            bool needsFix = false;

            // 检查 NetworkObject
            if (fp.GetComponent<NetworkObject>() == null)
            {
                Undo.AddComponent<NetworkObject>(fp.gameObject);
                needsFix = true;
                Debug.Log($"FusionCompleteSetupTool: 为 {fp.gameObject.name} 添加了 NetworkObject");
            }

            // 检查 CharacterController
            if (fp.GetComponent<CharacterController>() == null)
            {
                var cc = Undo.AddComponent<CharacterController>(fp.gameObject);
                cc.height = 2f;
                cc.radius = 0.5f;
                cc.center = new Vector3(0f, 1f, 0f);
                cc.stepOffset = 0.3f;
                cc.slopeLimit = 45f;
                needsFix = true;
                Debug.Log($"FusionCompleteSetupTool: 为 {fp.gameObject.name} 添加了 CharacterController");
            }

            if (needsFix)
            {
                fixedCount++;
            }
        }

        if (fixedCount > 0)
        {
            Debug.Log($"FusionCompleteSetupTool: 修复了 {fixedCount} 个 FusionPlayer 对象的组件");
        }
        else
        {
            Debug.Log("FusionCompleteSetupTool: 所有 FusionPlayer 对象的组件都完整");
        }
    }

    [MenuItem("Tools/联机工具/Fusion/检查当前场景设置")]
    public static void CheckCurrentSceneSetup()
    {
        var currentScene = EditorSceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(currentScene.path))
        {
            EditorUtility.DisplayDialog(
                "提示",
                "当前场景未保存，请先保存场景。",
                "确定"
            );
            return;
        }

        System.Text.StringBuilder report = new System.Text.StringBuilder();
        report.AppendLine("=== Fusion 场景设置检查报告 ===\n");
        report.AppendLine($"场景: {currentScene.name}\n");

        // 检查 FusionPlayer 对象
        var allPlayers = Object.FindObjectsOfType<FusionPlayer>(true);
        report.AppendLine($"FusionPlayer 对象总数: {allPlayers.Length}");

        int runnerCount = 0;
        int studentCouncilCount = 0;

        foreach (var fp in allPlayers)
        {
            if (fp == null || fp.gameObject == null) continue;

            string objName = fp.gameObject.name;
            bool isStudentCouncil = objName.Contains("StudentCouncil") || 
                                   objName.Contains("Student Union") || 
                                   objName.Contains("StudentUnion");
            bool hasNPCTag = fp.gameObject.CompareTag("NPC");

            if (isStudentCouncil || hasNPCTag)
            {
                studentCouncilCount++;
                report.AppendLine($"  - StudentCouncil: {objName} (激活: {fp.gameObject.activeSelf})");
            }
            else
            {
                runnerCount++;
                report.AppendLine($"  - Runner: {objName} (激活: {fp.gameObject.activeSelf})");
            }

            // 检查组件
            var netObj = fp.GetComponent<NetworkObject>();
            var charController = fp.GetComponent<CharacterController>();
            report.AppendLine($"    组件: NetworkObject={(netObj != null ? "✓" : "✗")}, CharacterController={(charController != null ? "✓" : "✗")}");
        }

        report.AppendLine($"\nRunner 对象: {runnerCount}");
        report.AppendLine($"StudentCouncil 对象: {studentCouncilCount}");

        // 检查 NPC
        var allNPCs = Object.FindObjectsOfType<FusionNPC>(true);
        report.AppendLine($"\nFusionNPC 对象总数: {allNPCs.Length}");

        // 检查 NetworkRunner
        var networkRunner = Object.FindObjectOfType<NetworkRunner>();
        report.AppendLine($"\nNetworkRunner: {(networkRunner != null ? "✓ 已找到" : "✗ 未找到")}");

        // 检查 GameSceneSpawner
        var gameSceneSpawner = Object.FindObjectOfType<GameSceneSpawner>();
        report.AppendLine($"GameSceneSpawner: {(gameSceneSpawner != null ? "✓ 已找到" : "✗ 未找到")}");

        // 显示报告
        Debug.Log(report.ToString());
        EditorUtility.DisplayDialog(
            "检查完成",
            "请查看 Console 窗口获取详细报告。",
            "确定"
        );
    }
}
