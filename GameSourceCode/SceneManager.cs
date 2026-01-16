using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 场景管理器 - 用于场景之间的切换
/// </summary>
public class GameSceneManager : MonoBehaviour
{
    /// <summary>
    /// 加载指定场景
    /// </summary>
    /// <param name="sceneName">场景名称</param>
    public static void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }
    
    /// <summary>
    /// 加载指定场景（异步）
    /// </summary>
    /// <param name="sceneName">场景名称</param>
    public static void LoadSceneAsync(string sceneName)
    {
        SceneManager.LoadSceneAsync(sceneName);
    }
    
    /// <summary>
    /// 重新加载当前场景
    /// </summary>
    public static void ReloadCurrentScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    
    /// <summary>
    /// 返回主菜单
    /// </summary>
    /// <param name="menuSceneName">主菜单场景名称</param>
    public static void LoadMenuScene(string menuSceneName = "MenuScene")
    {
        SceneManager.LoadScene(menuSceneName);
    }
    
    /// <summary>
    /// 退出游戏
    /// </summary>
    public static void QuitGame()
    {
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }
}

