using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JZNB.AOI.Common;
using SqlSugar;

namespace PHAI.SEMI.AOI.DAL
{
    public class BaseRepo<T> : SimpleClient<T> where T : class,new()
    {
        public BaseRepo()
        {
            base.Context = new SqlSugarScope(new ConnectionConfig()
            {
                ConnectionString = Commons.BaseDBConnStr,
                IsAutoCloseConnection = true,
                DbType = DbType.SqlServer
            });
        }
    }
   
}
