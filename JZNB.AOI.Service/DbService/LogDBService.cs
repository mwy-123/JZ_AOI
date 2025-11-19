using Dm.filter;
using JZNB.AOI.Common;
using PHAI.SEMI.AOI.DAL;
using SqlSugar;
using JZNB.AOI.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LogInfo = JZNB.AOI.Logging.LogInfo;

namespace JZNB.AOI.Service.DbService
{
    public class LogDBService<T> : Repo<T> where T : class, new()
    {
        private static readonly Lazy<LogDBService<T>> lazy =new Lazy<LogDBService<T>>(() => new LogDBService<T>(), System.Threading.LazyThreadSafetyMode.ExecutionAndPublication);

        public static LogDBService<T> ? Instance => lazy.Value;

        private LogDBService() : base(new ConnectionConfig()
        {
            ConnectionString = Commons.LogDBConnStr,
            IsAutoCloseConnection = true,
            DbType = DbType.SqlServer
        })
        {
        }

        //public bool CreateDatabase()
        //{
        //    return this.Context.DbMaintenance.CreateDatabase();
        //}

        public List<LogInfo> QueryLogs(DateTime start, DateTime end)
        {
            if (start > end) return new List<LogInfo>();
            return this.Context.Queryable<LogInfo>()
                .SplitTable(start, end)
                .Where(li => li.DateTime >= start && li.DateTime <= end)
                .OrderBy(li => li.DateTime)
                .ToList();
        }

        public async Task<List<LogInfo>> QueryLogsAsync(DateTime start, DateTime end)
        {
            if (start > end) return new List<LogInfo>();
            return await this.Context.Queryable<LogInfo>()
                .SplitTable(start, end)
                //.Where(li => li.DateTime >= start && li.DateTime <= end)
                //.OrderBy(li => li.DateTime)
                .ToListAsync();
        }
    }
}
