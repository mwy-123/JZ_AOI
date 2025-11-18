using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;

namespace PHAI.SEMI.AOI.DAL
{
    public class BaseDBService<T> : BaseRepo<T> where T : class, new()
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
                            instance = new BaseDBService<T>();
                        }
                    }
                }
                return instance;
            }
        }
        private BaseDBService()
        {

        }

        public bool CreateDatabase()
        {
            return this.Context.DbMaintenance.CreateDatabase();
        }
        
    }
}
