using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel.Job.EAP
{
    public class EventInfo
    {
        [SugarColumn(IsPrimaryKey = true)]
        public int CEID { get; set; }

        public string Name { get; set; } = "";

        public string Description { get; set; } = "";

        [SugarColumn(IsIgnore =true)]
        [Navigate(NavigateType.OneToMany,nameof(ReportInfo.EventID))]
        public List<ReportInfo>? Reports { get; set; }

        public bool Enable { get; set; } = true;




    }
}
