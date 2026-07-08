using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneManager : ManagerBaseCore<SceneManager>
{
    /// <summary>
    /// 当前已加载（非 Persistent）的主场景名称
    /// </summary>
    public SceneType CurrentScene { get; private set; }


    /// <summary>
    /// 将枚举转换为实际的场景名称字符串
    /// </summary>
    private string GetSceneName(SceneType sceneType)
    {
        return sceneType.ToString();
    }

    #region 场景切换接口
    /// <summary>
    /// 切换至指定场景
    /// </summary>
    public void Scene_JumpToOther(SceneType targetScene)
    {
        if (targetScene == CurrentScene)
            return;

        MainManager.Instance.StartCoroutine(SwitchRoutine(targetScene));
    }
    #endregion
    /// <summary>
    /// 核心调用
    /// </summary>
    /// <param name="targetScene"></param>
    /// <returns></returns>
    private IEnumerator SwitchRoutine(SceneType targetScene)
    {
        var targetSceneName = GetSceneName(targetScene);
        SceneType oldScene = CurrentScene;

        // 1. 回调离开旧场景
        BeforeSceneExitedEventHandler?.Invoke(oldScene);

        ClearAllInfo();


        // 2. 加载新场景（Additive）
        // 场景不存在 → 加载；场景已存在但未加载完 → 等待；场景已加载完 → 跳过
        bool targetPresent = IsScenePresent(targetSceneName);
        if (!targetPresent)
        {
            yield return LoadSceneAsync(targetSceneName);
        }
        else
        {
            yield return WaitSceneLoaded(targetSceneName);
        }

        // 3. 卸载旧场景（除了 Persistent）
        if (oldScene != SceneType.awake)
            yield return UnloadSceneAsync(GetSceneName(oldScene));
        // 4. 设置当前激活的场景
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(UnityEngine.SceneManagement.SceneManager.GetSceneByName(targetSceneName));
        CurrentScene = targetScene;
        Debug.Log($"切换场景：从 {oldScene} 到 {targetSceneName}");

        // 5. 回调进入新场景
        AfterSceneEnteredEventHandler?.Invoke(targetScene);
    }
    /// <summary>
    /// 清空所有的场景信息
    /// 此处会有其他需要清空的内容，比如说池，或者说场景相关的单例等等
    /// </summary>
    private void ClearAllInfo()
    {
    
    }
    #region 事件
    /// <summary>
    /// 进入新场景时回调 (SceneType sceneName)
    /// </summary>
    public event Action<SceneType> AfterSceneEnteredEventHandler;

    /// <summary>
    /// 离开旧场景时回调 (SceneType sceneName)
    /// </summary>
    public event Action<SceneType> BeforeSceneExitedEventHandler;
    #endregion
    #region 辅助方法
    /// <summary>
    /// 检查指定名称的场景是否已加载
    /// 遍历所有已加载场景进行匹配，避免GetSceneByName在编辑器多场景编辑时返回isLoaded=false
    /// </summary>
    private bool IsScenePresent(string sceneName)
    {
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
            if (scene.name == sceneName)
                return true;
        }
        return false;
    }
    #endregion

    #region 异步流程
    /// <summary>
    /// 等待已存在的场景完成加载（编辑器中拖入的场景可能isLoaded=false）
    /// </summary>
    private IEnumerator WaitSceneLoaded(string sceneName)
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByName(sceneName);
        while (!scene.isLoaded)
        {
            yield return null;
            scene = UnityEngine.SceneManagement.SceneManager.GetSceneByName(sceneName);
        }
    }

    private IEnumerator LoadSceneAsync(string sceneName)
    {
        if (IsScenePresent(sceneName))
            yield break;

        AsyncOperation op = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        while (!op.isDone)
            yield return null;
    }

    private IEnumerator UnloadSceneAsync(string sceneName)
    {
        if (!IsScenePresent(sceneName))
            yield break;

        AsyncOperation op = UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(sceneName);
        while (!op.isDone)
            yield return null;
    }
    #endregion
    /// <summary>
    /// 场景类型枚举
    /// </summary>
    public enum SceneType
    {
        awake,  // 常驻场景
        GameScene,   
                ChoiseLevelScene, 
    }

}
