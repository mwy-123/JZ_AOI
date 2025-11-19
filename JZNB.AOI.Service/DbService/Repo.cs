using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JZNB.AOI.Common;
using SqlSugar;

namespace PHAI.SEMI.AOI.DAL
{
    public class Repo<T> : SimpleClient<T> where T : class, new()
    {
        public Repo(ConnectionConfig cfg)
        {
            base.Context = new SqlSugarScope(cfg);            
        }

        public bool CreateDatabase()
        {
            return this.Context.DbMaintenance.CreateDatabase();
        }
    }

}
