using UnityEngine;
using System.IO;
using System.Text;
using System;

/// <summary>
/// 文件日志系统 - 将日志写入文件，即使游戏卡死也能保存
/// </summary>
public class FileLogger : MonoBehaviour
{
    private static FileLogger instance;
    private StreamWriter logWriter;
    private string logFilePath;
    private StringBuilder logBuffer = new StringBuilder();
    private float lastFlushTime = 0f;
    private const float FLUSH_INTERVAL = 1f; // 每秒刷新一次到文件

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        InitializeLogger();
    }

    void InitializeLogger()
    {
        try
        {
            // 创建日志目录
            string logDir = Path.Combine(Application.persistentDataPath, "Logs");
            if (!Directory.Exists(logDir))
            {
                Directory.CreateDirectory(logDir);
            }

            // 创建日志文件名（带时间戳）
            string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            logFilePath = Path.Combine(logDir, $"GameLog_{timestamp}.txt");

            // 创建日志文件
            logWriter = new StreamWriter(logFilePath, true, Encoding.UTF8);
            logWriter.AutoFlush = false; // 手动刷新以提高性能

            // 写入初始信息
            WriteLog("==========================================");
            WriteLog($"游戏日志开始 - {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            WriteLog($"Unity版本: {Application.unityVersion}");
            WriteLog($"平台: {Application.platform}");
            WriteLog($"数据路径: {Application.persistentDataPath}");
            WriteLog("==========================================");

            // 注册Unity日志回调
            Application.logMessageReceived += HandleLog;
            Application.logMessageReceivedThreaded += HandleLogThreaded;

            Debug.Log($"FileLogger: 日志文件已创建: {logFilePath}");
        }
        catch (Exception e)
        {
            Debug.LogError($"FileLogger: 初始化失败: {e.Message}");
        }
    }

    void Update()
    {
        // 定期刷新日志到文件
        if (Time.time - lastFlushTime > FLUSH_INTERVAL)
        {
            FlushLogs();
            lastFlushTime = Time.time;
        }
    }

    void HandleLog(string logString, string stackTrace, LogType type)
    {
        WriteLog($"[{type}] {logString}");
        if (!string.IsNullOrEmpty(stackTrace) && type == LogType.Error || type == LogType.Exception)
        {
            WriteLog($"堆栈跟踪:\n{stackTrace}");
        }
    }

    void HandleLogThreaded(string logString, string stackTrace, LogType type)
    {
        // 线程安全的日志处理
        lock (logBuffer)
        {
            logBuffer.AppendLine($"[{DateTime.Now:HH:mm:ss.fff}] [{type}] {logString}");
            if (!string.IsNullOrEmpty(stackTrace) && (type == LogType.Error || type == LogType.Exception))
            {
                logBuffer.AppendLine($"堆栈跟踪:\n{stackTrace}");
            }
        }
    }

    void WriteLog(string message)
    {
        if (logWriter == null) return;

        try
        {
            string timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            logWriter.WriteLine($"[{timestamp}] {message}");
            
            // 如果是错误或异常，立即刷新
            if (message.Contains("[Error]") || message.Contains("[Exception]"))
            {
                logWriter.Flush();
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"FileLogger: 写入日志失败: {e.Message}");
        }
    }

    void FlushLogs()
    {
        if (logWriter == null) return;

        try
        {
            // 写入线程安全的缓冲区内容
            lock (logBuffer)
            {
                if (logBuffer.Length > 0)
                {
                    logWriter.Write(logBuffer.ToString());
                    logBuffer.Clear();
                }
            }

            // 刷新到文件
            logWriter.Flush();
        }
        catch (Exception e)
        {
            Debug.LogError($"FileLogger: 刷新日志失败: {e.Message}");
        }
    }

    void OnApplicationQuit()
    {
        FlushLogs();
        CloseLogger();
    }

    void OnDestroy()
    {
        FlushLogs();
        CloseLogger();
    }

    void CloseLogger()
    {
        try
        {
            if (logWriter != null)
            {
                WriteLog("==========================================");
                WriteLog($"游戏日志结束 - {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                WriteLog("==========================================");
                
                FlushLogs();
                logWriter.Close();
                logWriter.Dispose();
                logWriter = null;

                Debug.Log($"FileLogger: 日志已保存到: {logFilePath}");
            }

            Application.logMessageReceived -= HandleLog;
            Application.logMessageReceivedThreaded -= HandleLogThreaded;
        }
        catch (Exception e)
        {
            Debug.LogError($"FileLogger: 关闭日志失败: {e.Message}");
        }
    }

    /// <summary>
    /// 手动写入自定义日志
    /// </summary>
    public static void Log(string message)
    {
        if (instance != null)
        {
            instance.WriteLog($"[Custom] {message}");
        }
        Debug.Log(message);
    }

    /// <summary>
    /// 获取日志文件路径
    /// </summary>
    public static string GetLogFilePath()
    {
        if (instance != null)
        {
            return instance.logFilePath;
        }
        return null;
    }

    /// <summary>
    /// 立即刷新日志到文件
    /// </summary>
    public static void Flush()
    {
        if (instance != null)
        {
            instance.FlushLogs();
        }
    }
}
