using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel
{
    public partial class ControlJob
    {
        [SugarColumn(IsPrimaryKey = true)]
        public Guid Guid { get; set; } = Guid.NewGuid();

        public string CJName { get; set; } = "";

        public string ProcessOrder { get; set; } = "List";


        public DateTime  StartTime { get; set; }
        public DateTime  EndTime { get; set; }

        public bool AutoStart { get; set; }


        public eControlJobState State { get; set; }


        public string Creator { get; set; } = "";

        [SugarColumn(IsIgnore = true)]
        public List<ProcessJob>? PJList { get; set; }

    }
}
