using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel.Job.EAP
{
    public class ReportInfo
    {
        [SugarColumn(IsPrimaryKey = true)]
        public int ReportID { get; set; }


        public int EventID { get; set; }

        [SugarColumn(IsIgnore = true)]
        [Navigate(NavigateType.OneToMany,nameof(VariableInfo.ReportID))]
        public List<VariableInfo>? Variables { get; set; }
    }
}
