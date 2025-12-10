using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel.Base
{
    public class TTVInfo
    {
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int ID { get; set; }
        public int TTVID { get; set; }
    }
}
