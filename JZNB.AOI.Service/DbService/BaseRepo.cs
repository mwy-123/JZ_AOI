using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;
using JZNB.AOI.Common;
using SqlSugar;

namespace PHAI.SEMI.AOI.DAL
{
    public class BaseRepo<T> : SimpleClient<T> where T : class, new()
    {
        public BaseRepo(ConnectionConfig? cfg = null)
        {
            base.Context = new SqlSugarScope(cfg ?? new ConnectionConfig()
            {
                ConnectionString = Commons.BaseDBConnStr,
                IsAutoCloseConnection = true,
                DbType = DbType.SqlServer
            });
        }
    }

}
