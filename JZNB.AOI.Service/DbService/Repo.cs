using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JZNB.AOI.Common;
using SqlSugar;

namespace JZNB.AOI.Service.DbService
{
    /// <summary>
    /// 数据库仓库服务
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class Repo<T> : SimpleClient<T> where T : class, new()
    {
        public Repo(ConnectionConfig cfg)
        {
            base.Context = new SqlSugarScope(cfg);            
        }

        /// <summary>
        /// 创建数据库
        /// </summary>
        /// <returns></returns>
        public bool CreateDatabase()
        {
            return this.Context.DbMaintenance.CreateDatabase();
        }
    }

}
