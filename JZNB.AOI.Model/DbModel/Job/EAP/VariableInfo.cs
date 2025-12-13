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
        public uint VarID { get; set; }        
        public uint ReportID { get; set; }


        [SugarColumn(IsIgnore = true)]
        [Navigate(NavigateType.OneToOne, nameof(ReportID))]
        public ReportInfo? Report { get; set; }
        public string Type { get; set; } = "SV";
        public string Name { get; set; } = "";

        public string Description { get; set; } = "";
        public string Value { get; set; } = "0";
        public string ValueFormat { get; set; } = "";
        public string MinValue { get; set; } = "-100";

        public string MaxValue { get; set; } = "100";
        public string DefValue { get; set; } = "";

        public string Unit { get; set; } = "";


    }
}
