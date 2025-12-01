using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel.Job.EAP
{
    public class EventReportInfo
    {
        [SugarColumn(IsPrimaryKey = true)]
        public uint EventID { get; set; }

        [SugarColumn(IsPrimaryKey = true)]
        public uint ReportID { get; set; }

        [Navigate(NavigateType.OneToOne,nameof(EventID))]
        public EventInfo? Event { get; set; }



        [Navigate(NavigateType.OneToOne, nameof(ReportID))]
        public ReportInfo? Report { get; set; }
    }
}
