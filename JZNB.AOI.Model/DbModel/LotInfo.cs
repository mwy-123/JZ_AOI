using Dm.util;
using JZNB.AOI.Common;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel
{
    public class LotInfo
    {
        [SugarColumn(IsPrimaryKey = true)]
        public Guid LotGuid { get; set; } = Guid.NewGuid();

        public Guid PJGuid { get; set; }

        public string LotName { get; set; } = "";

        public string RecipeName { get; set; } = "";

        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }

        public string State { get; set; } = eCommonState.Wait.ToString();

        [SugarColumn(IsIgnore = true)]
        public CycleInfo? Cycle { get; set; }
    }
}
