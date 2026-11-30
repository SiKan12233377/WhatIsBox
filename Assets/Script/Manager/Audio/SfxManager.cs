using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 程序化复古音效管理器（零外部音频资产依赖）
/// 启动时在内存中合成清脆悦耳的8-bit/复古风格AudioClip，监听移动、推箱、规则成型、撤回、传送、销毁、胜利等核心事件
/// 音量配置自动持久化至SaveManager全局存档
/// </summary>
public class SfxManager : MonoBehaviour
{
    #region 音效枚举
    public enum SfxType
    {
        Move,
        Push,
        Bump,
        RuleForm,
        RuleBreak,
        Undo,
        Destroy,
        OpenShut,
        Teleport,
        Win,
        UiClick
    }
    #endregion

    #region 单例与常量
    public static SfxManager Instance { get; private set; }
    private const string SAVE_KEY_SFX_VOLUME = "Audio_SfxVolume";
    private const int SAMPLE_RATE = 44100;
    #endregion

    #region 运行时状态
    private AudioSource sfxSource;
    private readonly Dictionary<SfxType, AudioClip> clipCache = new Dictionary<SfxType, AudioClip>();
    private float volume = 0.65f;
    private float suppressRuleSoundUntil;
    private float lastBumpTime = -1f;

    public float Volume => volume;
    #endregion

    #region 引导与生命周期
    /// <summary>
    /// 确保场景中存在SfxManager实例（无需手动修改Prefab也能自动生效）
    /// </summary>
    public static SfxManager EnsureInstance(Transform parent = null)
    {
        if (Instance != null) return Instance;
        var go = new GameObject("SfxManager");
        if (parent != null) go.transform.SetParent(parent, false);
        return go.AddComponent<SfxManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;

        LoadSavedVolume();
        BuildAllClips();
        BindEvents();
    }

    private void OnDestroy()
    {
        UnbindEvents();
        foreach (var clip in clipCache.Values)
        {
            if (clip != null) Destroy(clip);
        }
        clipCache.Clear();
        if (Instance == this) Instance = null;
    }
    #endregion

    #region 音量读写
    private void LoadSavedVolume()
    {
        try
        {
            string saved = SaveManager.GetGlobalSave(SAVE_KEY_SFX_VOLUME);
            if (!string.IsNullOrEmpty(saved) && float.TryParse(saved, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float v))
            {
                volume = Mathf.Clamp01(v);
            }
        }
        catch { }
    }

    public void SetVolume(float newVolume, bool save = true)
    {
        volume = Mathf.Clamp01(newVolume);
        if (save)
        {
            try
            {
                SaveManager.SetGlobalSave(SAVE_KEY_SFX_VOLUME,
                    volume.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
            }
            catch { }
        }
    }
    #endregion

    #region 事件监听
    private void BindEvents()
    {
        MoveSystem.OnMoveExecuted += HandleMove;
        MoveSystem.OnPushExecuted += HandlePush;
        MoveSystem.OnBlockedBump += HandleBump;
        MoveSystem.OnTeleportExecuted += HandleTeleport;
        MoveSystem.OnOpenShutTriggered += HandleOpenShut;
        MoveSystem.OnEntityHazardDestroyed += HandleDestroy;
        RuleEngine.OnRuleChanged += HandleRuleChanged;
        UndoManager.OnUndoExecuted += HandleUndo;
        EventCenter.GlobalEventManager.AddListener(MapEventType.LevelStart, HandleLevelStart);
        EventCenter.GlobalEventManager.AddListener(MapEventType.LevelWin, HandleLevelWin);
    }

    private void UnbindEvents()
    {
        MoveSystem.OnMoveExecuted -= HandleMove;
        MoveSystem.OnPushExecuted -= HandlePush;
        MoveSystem.OnBlockedBump -= HandleBump;
        MoveSystem.OnTeleportExecuted -= HandleTeleport;
        MoveSystem.OnOpenShutTriggered -= HandleOpenShut;
        MoveSystem.OnEntityHazardDestroyed -= HandleDestroy;
        RuleEngine.OnRuleChanged -= HandleRuleChanged;
        UndoManager.OnUndoExecuted -= HandleUndo;
        EventCenter.GlobalEventManager.RemoveListener(MapEventType.LevelStart, HandleLevelStart);
        EventCenter.GlobalEventManager.RemoveListener(MapEventType.LevelWin, HandleLevelWin);
    }

    private void HandleLevelStart()
    {
        // 关卡刚初始化时会批量扫描初始规则，短暂抑制规则提示音
        suppressRuleSoundUntil = Time.unscaledTime + 0.25f;
    }

    private void HandleMove() => Play(SfxType.Move, 0.92f, 1.08f);
    private void HandlePush() => Play(SfxType.Push, 0.94f, 1.06f);
    private void HandleOpenShut() => Play(SfxType.OpenShut, 0.98f, 1.04f);
    private void HandleDestroy() => Play(SfxType.Destroy, 0.9f, 1.1f);
    private void HandleUndo() => Play(SfxType.Undo, 0.95f, 1.05f);
    private void HandleLevelWin() => Play(SfxType.Win, 1f, 1f);

    private void HandleBump(EmptyEntityBase entity, MoveDirection dir)
    {
        if (Time.unscaledTime - lastBumpTime < 0.08f) return;
        lastBumpTime = Time.unscaledTime;
        Play(SfxType.Bump, 0.92f, 1.05f);
    }

    private void HandleTeleport(EmptyEntityBase entity, Vector2Int from, Vector2Int to)
    {
        Play(SfxType.Teleport, 0.96f, 1.08f);
    }

    private void HandleRuleChanged(RuleChangeInfo info)
    {
        if (Time.unscaledTime < suppressRuleSoundUntil) return;
        if (info == null || !info.HasChange) return;

        if (info.AddedRules.Count > 0)
            Play(SfxType.RuleForm, 0.98f, 1.04f);
        else if (info.RemovedRules.Count > 0)
            Play(SfxType.RuleBreak, 0.96f, 1.04f);
    }
    #endregion

    #region 播放接口
    public void Play(SfxType type, float minPitch = 1f, float maxPitch = 1f)
    {
        if (!Application.isPlaying || sfxSource == null || volume <= 0.001f) return;
        if (!clipCache.TryGetValue(type, out var clip) || clip == null) return;

        sfxSource.pitch = Random.Range(minPitch, maxPitch);
        sfxSource.PlayOneShot(clip, volume);
    }

    public static void PlayUiClick()
    {
        if (Instance != null) Instance.Play(SfxType.UiClick, 0.98f, 1.03f);
    }
    #endregion

    #region 程序化音频合成
    private void BuildAllClips()
    {
        clipCache[SfxType.Move] = CreateSweepClip("SFX_Move", 0.055f, 240f, 330f, WaveShape.Triangle, 0.35f);
        clipCache[SfxType.Push] = CreateSweepClip("SFX_Push", 0.075f, 155f, 225f, WaveShape.SquareSoft, 0.30f);
        clipCache[SfxType.Bump] = CreateSweepClip("SFX_Bump", 0.065f, 115f, 68f, WaveShape.Triangle, 0.32f);
        clipCache[SfxType.RuleForm] = CreateArpeggioClip("SFX_RuleForm", new[] { 523.25f, 659.25f, 783.99f }, 0.055f, WaveShape.Triangle, 0.32f);
        clipCache[SfxType.RuleBreak] = CreateSweepClip("SFX_RuleBreak", 0.11f, 370f, 210f, WaveShape.Sine, 0.25f);
        clipCache[SfxType.Undo] = CreateSweepClip("SFX_Undo", 0.095f, 390f, 210f, WaveShape.Triangle, 0.30f);
        clipCache[SfxType.Destroy] = CreateNoiseCrunchClip("SFX_Destroy", 0.16f, 260f, 65f, 0.38f);
        clipCache[SfxType.OpenShut] = CreateArpeggioClip("SFX_OpenShut", new[] { 493.88f, 739.99f }, 0.065f, WaveShape.SquareSoft, 0.26f);
        clipCache[SfxType.Teleport] = CreateTeleportClip("SFX_Teleport", 0.18f, 0.28f);
        clipCache[SfxType.Win] = CreateArpeggioClip("SFX_Win", new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.115f, WaveShape.Triangle, 0.38f);
        clipCache[SfxType.UiClick] = CreateSweepClip("SFX_UiClick", 0.035f, 680f, 820f, WaveShape.Sine, 0.25f);
    }

    private enum WaveShape { Sine, Triangle, SquareSoft }

    private static float SampleWave(float phase, WaveShape shape)
    {
        float p = phase - Mathf.Floor(phase);
        switch (shape)
        {
            case WaveShape.Sine:
                return Mathf.Sin(p * Mathf.PI * 2f);
            case WaveShape.Triangle:
                return 1f - 4f * Mathf.Abs(p - 0.5f);
            case WaveShape.SquareSoft:
                // 柔化方波（基频 + 3次谐波），保留复古质感又不刺耳
                return Mathf.Sin(p * Mathf.PI * 2f) * 0.78f + Mathf.Sin(p * Mathf.PI * 6f) * 0.22f;
            default:
                return 0f;
        }
    }

    private static AudioClip CreateSweepClip(string clipName, float duration, float startFreq, float endFreq, WaveShape shape, float gain)
    {
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(SAMPLE_RATE * duration));
        float[] samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float freq = Mathf.Lerp(startFreq, endFreq, t);
            phase += freq / SAMPLE_RATE;

            float attack = Mathf.Clamp01(t / 0.08f);
            float decay = Mathf.Pow(1f - t, 1.5f);
            samples[i] = SampleWave(phase, shape) * attack * decay * gain;
        }

        var clip = AudioClip.Create(clipName, sampleCount, 1, SAMPLE_RATE, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateArpeggioClip(string clipName, float[] notes, float noteDuration, WaveShape shape, float gain)
    {
        int noteSamples = Mathf.Max(1, Mathf.RoundToInt(SAMPLE_RATE * noteDuration));
        int tailSamples = Mathf.RoundToInt(SAMPLE_RATE * 0.08f);
        int totalSamples = noteSamples * notes.Length + tailSamples;
        float[] samples = new float[totalSamples];

        for (int n = 0; n < notes.Length; n++)
        {
            float freq = notes[n];
            int startIdx = n * noteSamples;
            int len = (n == notes.Length - 1) ? noteSamples + tailSamples : noteSamples + Mathf.RoundToInt(noteSamples * 0.35f);
            float phase = 0f;

            for (int i = 0; i < len && startIdx + i < totalSamples; i++)
            {
                float t = (float)i / len;
                phase += freq / SAMPLE_RATE;
                float env = Mathf.Clamp01(t / 0.06f) * Mathf.Pow(1f - t, 1.6f);
                samples[startIdx + i] += SampleWave(phase, shape) * env * gain;
            }
        }

        for (int i = 0; i < totalSamples; i++) samples[i] = Mathf.Clamp(samples[i], -0.95f, 0.95f);

        var clip = AudioClip.Create(clipName, totalSamples, 1, SAMPLE_RATE, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateNoiseCrunchClip(string clipName, float duration, float startFreq, float endFreq, float gain)
    {
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(SAMPLE_RATE * duration));
        float[] samples = new float[sampleCount];
        float phase = 0f;
        uint rng = 2463534242u;
        float smoothNoise = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float freq = Mathf.Lerp(startFreq, endFreq, t);
            phase += freq / SAMPLE_RATE;

            // Xorshift 伪随机白噪 + 低通平滑
            rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
            float white = ((rng & 0xFFFF) / 32768f) - 1f;
            smoothNoise = Mathf.Lerp(smoothNoise, white, 0.25f);

            float tone = SampleWave(phase, WaveShape.SquareSoft);
            float env = Mathf.Clamp01(t / 0.04f) * Mathf.Pow(1f - t, 1.8f);
            samples[i] = (tone * 0.55f + smoothNoise * 0.45f) * env * gain;
        }

        var clip = AudioClip.Create(clipName, sampleCount, 1, SAMPLE_RATE, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateTeleportClip(string clipName, float duration, float gain)
    {
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(SAMPLE_RATE * duration));
        float[] samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float baseFreq = Mathf.Lerp(320f, 880f, Mathf.Sin(t * Mathf.PI * 0.85f));
            float vibrato = Mathf.Sin(t * 42f) * 35f;
            phase += (baseFreq + vibrato) / SAMPLE_RATE;

            float env = Mathf.Clamp01(t / 0.1f) * Mathf.Pow(1f - t, 1.3f);
            samples[i] = SampleWave(phase, WaveShape.Sine) * env * gain;
        }

        var clip = AudioClip.Create(clipName, sampleCount, 1, SAMPLE_RATE, false);
        clip.SetData(samples, 0);
        return clip;
    }
    #endregion
}
