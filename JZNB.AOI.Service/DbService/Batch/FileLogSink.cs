using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using JZNB.AOI.Logging;
using Microsoft.IdentityModel.Tokens;

namespace JZNB.AOI.Service.DbService.Batch
{
    public sealed class FileLogSink : ILogSink
    {
        public string LogPath {  get; set; }

        public FileLogSink(string logPath)
        {
            if (logPath.IsNullOrEmpty())
            {
                logPath = "D:\\Logs";
            }
            LogPath = logPath;
        }

        public Task WriteBatch(IReadOnlyList<LogInfo> batch)
        {
            //如果没有数据返回 任务已经完成
            if (batch.Count == 0) return Task.CompletedTask;
            foreach (var li in batch)
            {
                var dateKey = li.DateTime.ToString("yyyyMMdd");
                var dir = Path.Combine(LogPath, dateKey);
                Directory.CreateDirectory(dir);
                var file = Path.Combine(dir, li.LogType.ToString() + ".log");
                var line = $"{li.DateTime.ToString("yyyy-MM-dd HH:mm:ss.fff")} [{li.LogType}] [{li.Message}]";
                //Environment.NewLine : 适配不同系统换行
                File.AppendAllText(file, line + Environment.NewLine, Encoding.UTF8);
            }
            return Task.CompletedTask;
        }
    }
}