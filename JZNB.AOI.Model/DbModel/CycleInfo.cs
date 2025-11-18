using JZNB.AOI.Common;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel
{
    public class CycleInfo
    {
        [SugarColumn(IsPrimaryKey = true)]
        public Guid CycleGuid { get; set; } = Guid.NewGuid();
        
        public Guid LotGuid { get; set; }

        public string CycleName { get; set; } = "";

        public int CycleTime { get; set; }

        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }

        public string State { get; set; } = eCommonState.Wait.ToString();
    }
}
