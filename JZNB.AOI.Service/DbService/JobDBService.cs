using System;
using JZNB.AOI.Common;
using SqlSugar;

namespace PHAI.SEMI.AOI.DAL
{
    public class JobDBService<T> : Repo<T> where T : class, new()
    {
        private static readonly Lazy<JobDBService<T>> lazy =
            new Lazy<JobDBService<T>>(() => new JobDBService<T>(), System.Threading.LazyThreadSafetyMode.ExecutionAndPublication);
        public static JobDBService<T>? Instance => lazy.Value;

        private JobDBService() : base(new ConnectionConfig()
        {
            ConnectionString = Commons.JobDBConnStr,
            IsAutoCloseConnection = true,
            DbType = DbType.SqlServer
        })
        {

        }
        

        //public bool CreateDatabase()
        //{
        //    return this.Context.DbMaintenance.CreateDatabase();
        //}
    }
}