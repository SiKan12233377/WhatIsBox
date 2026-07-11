using System;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// 将Unity的所有日志输出写入到游戏根目录下的PlayerLog文件夹中
/// 打包后可方便地在exe同目录下找到日志文件排查问题
/// </summary>
public static class FileLogger
{
    /// <summary>
    /// 日志文件存放目录，位于游戏可执行文件同级目录下的 PlayerLog 文件夹
    /// </summary>
    public static readonly string LogDirectory = Path.Combine(
        AppDomain.CurrentDomain.BaseDirectory, "PlayerLog");

    /// <summary>
    /// 当前日志文件的完整路径
    /// </summary>
    public static readonly string LogFilePath = Path.Combine(
        LogDirectory, $"GameLog_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.log");

    private static StreamWriter _writer;
    private static readonly object _lock = new object();
    private static bool _isInitialized;

    /// <summary>
    /// 初始化日志系统，注册Unity日志回调并创建日志文件
    /// 应在游戏最早的入口点调用
    /// </summary>
    public static void Initialize()
    {
        if (_isInitialized) return;
        _isInitialized = true;

        try
        {
            if (!Directory.Exists(LogDirectory))
            {
                Directory.CreateDirectory(LogDirectory);
            }

            // 清理旧日志，只保留最近5个
            CleanOldLogs(5);

            _writer = new StreamWriter(LogFilePath, true, Encoding.UTF8) { AutoFlush = true };
            _writer.WriteLine($"========== 游戏日志开始 {DateTime.Now:yyyy-MM-dd HH:mm:ss} ==========");
            _writer.WriteLine($"Unity版本: {Application.unityVersion}");
            _writer.WriteLine($"平台: {Application.platform}");
            _writer.WriteLine($"游戏版本: {Application.version}");
            _writer.WriteLine($"数据路径: {Application.dataPath}");
            _writer.WriteLine($"持久化路径: {Application.persistentDataPath}");
            _writer.WriteLine("============================================================");
            _writer.WriteLine();

            Application.logMessageReceivedThreaded += OnLogMessageReceived;

            Debug.Log($"[FileLogger] 日志文件已创建: {LogFilePath}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[FileLogger] 初始化失败: {ex}");
        }
    }

    /// <summary>
    /// 关闭日志系统，释放文件资源
    /// </summary>
    public static void Shutdown()
    {
        if (!_isInitialized) return;

        Application.logMessageReceivedThreaded -= OnLogMessageReceived;

        lock (_lock)
        {
            if (_writer != null)
            {
                _writer.WriteLine();
                _writer.WriteLine($"========== 游戏日志结束 {DateTime.Now:yyyy-MM-dd HH:mm:ss} ==========");
                _writer.Close();
                _writer.Dispose();
                _writer = null;
            }
        }

        _isInitialized = false;
    }

    private static void OnLogMessageReceived(string logString, string stackTrace, LogType type)
    {
        lock (_lock)
        {
            if (_writer == null) return;

            try
            {
                string timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
                string typePrefix = GetLogTypePrefix(type);
                _writer.WriteLine($"[{timestamp}]{typePrefix} {logString}");

                // 错误和异常类型附带堆栈信息
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                {
                    _writer.WriteLine(stackTrace);
                    _writer.WriteLine();
                }
            }
            catch
            {
                // 日志写入失败时静默处理，避免递归
            }
        }
    }

    private static string GetLogTypePrefix(LogType type)
    {
        return type switch
        {
            LogType.Error => "[ERROR]",
            LogType.Assert => "[ASSERT]",
            LogType.Warning => "[WARN]",
            LogType.Log => "[INFO]",
            LogType.Exception => "[EXCEPTION]",
            _ => "[UNKNOWN]"
        };
    }

    /// <summary>
    /// 清理旧日志文件，只保留指定数量的最新日志
    /// </summary>
    private static void CleanOldLogs(int keepCount)
    {
        try
        {
            if (!Directory.Exists(LogDirectory)) return;

            var files = Directory.GetFiles(LogDirectory, "GameLog_*.log");
            if (files.Length <= keepCount) return;

            // 按创建时间排序，最旧的在前
            Array.Sort(files, (a, b) => File.GetCreationTime(a).CompareTo(File.GetCreationTime(b)));

            int deleteCount = files.Length - keepCount;
            for (int i = 0; i < deleteCount; i++)
            {
                File.Delete(files[i]);
            }
        }
        catch
        {
            // 清理失败不影响主流程
        }
    }
}
