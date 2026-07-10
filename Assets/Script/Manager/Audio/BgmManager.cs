using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// BGM控制器，关卡加载时随机选择并播放背景音乐
/// BGM列表通过Inspector配置，无需Resources或Addressable加载
/// </summary>
public class BgmManager : ManagerBase<BgmManager>
{
    #region 配置
    /// <summary>BGM音频片段列表，通过Inspector拖拽配置</summary>
    public List<AudioClip> BgmClips = new List<AudioClip>();
    #endregion

    #region 运行时状态
    private AudioSource audioSource;
    private int lastIndex = -1;
    #endregion

    #region 初始化
    public override void Initizlizairon()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.volume = 0.5f;

        EventCenter.GlobalEventManager.AddListener(MapEventType.LevelStart, OnLevelStart);
    }

    private void OnDestroy()
    {
        EventCenter.GlobalEventManager.RemoveListener(MapEventType.LevelStart, OnLevelStart);
    }
    #endregion

    #region BGM播放
    /// <summary>
    /// 关卡开始时随机播放BGM，避免连续播放同一首
    /// </summary>
    private void OnLevelStart()
    {
        PlayRandom();
    }

    /// <summary>
    /// 随机选择一首BGM播放，避免与上一首相同
    /// </summary>
    public void PlayRandom()
    {
        if (BgmClips == null || BgmClips.Count == 0) return;

        int index;
        if (BgmClips.Count == 1)
        {
            index = 0;
        }
        else
        {
            do
            {
                index = Random.Range(0, BgmClips.Count);
            } while (index == lastIndex);
        }
        lastIndex = index;

        Play(BgmClips[index]);
    }

    /// <summary>
    /// 播放指定的AudioClip
    /// </summary>
    public void Play(AudioClip clip)
    {
        if (clip == null) return;
        audioSource.clip = clip;
        audioSource.Play();
    }

    /// <summary>
    /// 停止BGM播放
    /// </summary>
    public void Stop()
    {
        audioSource.Stop();
    }

    /// <summary>
    /// 设置BGM音量（0~1）
    /// </summary>
    public void SetVolume(float volume)
    {
        audioSource.volume = Mathf.Clamp01(volume);
    }
    #endregion
}
