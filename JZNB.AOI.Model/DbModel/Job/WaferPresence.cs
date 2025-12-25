using JZNB.AOI.Common;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel.Job
{
    public class WaferPresence
    {
        [SugarColumn(IsPrimaryKey = true,IsIdentity =true)]
        public int Id { get; set; }

        public string InLoadPort { get; set; } = "";

        public string InSlot { get; set; } = "";

        public string OutLoadPort { get; set; } = "";

        public string OutSlot { get; set; } = "";

        public string Position { get; set; } = "";

    }
}
