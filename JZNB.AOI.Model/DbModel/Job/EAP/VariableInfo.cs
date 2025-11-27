using JZNB.AOI.Common;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel.Job.EAP
{
    public class VariableInfo
    {
        [SugarColumn(IsPrimaryKey = true)]
        public int VarID { get; set; }

        [Navigate(NavigateType.ManyToOne,nameof(ReportID))]
        public int ReportID { get; set; }
        public string Type { get; set; } = "SV";
        public string Name { get; set; } = "";

        public string Description { get; set; } = "";
        public string Value { get; set; } = "";
        public string ValueFormat { get; set; } = "";
        public string MinValue { get; set; } = "";

        public string MaxValue { get; set; } = "";

        public string Unit { get; set; } = "";


    }
}
