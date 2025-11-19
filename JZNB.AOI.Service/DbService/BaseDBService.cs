using JZNB.AOI.Common;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;

namespace PHAI.SEMI.AOI.DAL
{
    /// <summary>
    /// 访问Base数据库服务
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class BaseDBService<T> : Repo<T> where T : class, new()
    {
        private static object _locker = new object();
        private static BaseDBService<T>? instance;
        public static BaseDBService<T>? Instance
        {
            get
            {
                if (instance == null)
                {
                    lock (_locker)
                    {
                        if (instance == null)
                        {
                            instance = new BaseDBService<T>(new ConnectionConfig()
                            {
                                ConnectionString = Commons.BaseDBConnStr,
                                IsAutoCloseConnection = true,
                                DbType = DbType.SqlServer
                            });
                        }
                    }
                }
                return instance;
            }
        }
        private BaseDBService(ConnectionConfig cfg) : base(cfg)
        {

        }


    }
}
