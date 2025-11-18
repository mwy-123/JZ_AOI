using JZNB.AOI.Common;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel
{
    public class ProcessJob
    {
        [SugarColumn(IsPrimaryKey = true)]
        public Guid PJGuid { get; set; } = Guid.NewGuid();

        [SugarColumn(IsPrimaryKey = true)]
        public Guid CJGuid { get; set; }

        public string PJName { get; set; } = "";


        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }


        public string RecipeName { get; set; } = "";


        public string Source { get; set; } = "Local";


        public string MaterialOrder { get; set; } = eProcessOrderMgmt.ARRIVAL.ToString();


        [SugarColumn(IsIgnore = true)]
        public LotInfo? Lot { get; set; }

    }
}
