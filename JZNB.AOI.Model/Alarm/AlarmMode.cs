using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Alarm
{
    public class AlarmMode
    {
        [SugarColumn(IsPrimaryKey = true, IsIdentity = false)]
        public Guid AlarmId { get; set; } = Guid.NewGuid();

        /// <summary>
        /// 报警发生时间
        /// </summary>
        public DateTime OccurTime { get; set; } = DateTime.Now;

        /// <summary>
        /// 清除报警时间
        /// </summary>
        public DateTime ClearTime { get; set; }
        /// <summary>
        /// 报警类别
        /// </summary>
        public AlarmType AlarmType { get; set; }
        
        /// <summary>
        /// 报警来源
        /// </summary>
        public AlarmSource AlarmSource { get; set; }

        /// <summary>
        /// 报警级别
        /// </summary>
        public AlarmLevel AlarmLevel { get; set; }

        public AlarmState AlarmState { get; set; } = AlarmState.Set;

        /// <summary>
        /// 当AlarmSource时IO变量的时候，SourceInfo是IO的 变量标识符
        /// </summary>
        public string? SourceInfo { get; set; } = "-1";

        public int AlarmCode { get; set; }

        /// <summary>
        /// 当前操作用户级别
        /// </summary>
        public string? UserName { get; set; } = "admin";

        /// <summary>
        /// 报警内容
        /// </summary>
        public string Message { get; set; } = "";
    }
}
