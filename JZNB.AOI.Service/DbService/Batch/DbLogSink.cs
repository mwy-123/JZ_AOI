using JZNB.AOI.Logging;
using JZNB.AOI.Service.DbService;
using SqlSugar;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.DbService.Batch
{
    public sealed class DbLogSink : ILogSink
    {
        public DbLogSink()
        {
        }

        public Task WriteBatch(IReadOnlyList<LogInfo> batch)
        {
            var list = batch as List<LogInfo> ?? new List<LogInfo>(batch);
            if (list.Count == 0) return Task.CompletedTask;
            var ctx = LogDBService<LogInfo>.Instance!.Context;
            if (list.Count >= 1000)
            {
                var storage = ctx.Storageable(list).SplitInsert(it => !it.Any()).ToStorage();
                storage.AsInsertable.ExecuteCommand();
            }
            else
            {
                ctx.Insertable(list).SplitTable().ExecuteCommand();
            }
            return Task.CompletedTask;
        }
    }
}