using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel.Job
{
    /// <summary>
    /// Control Job类
    /// </summary>
    public partial class ControlJob
    {
        /// <summary>
        /// GUID主键
        /// </summary>
        [SugarColumn(IsPrimaryKey = true)]
        public Guid CJGuid { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Control Job 名字
        /// </summary>
        [SugarColumn(IsNullable = false)]
        public string CJName { get; set; } = "";

        public int LoadPortNum { get; set; } = 1;

        /// <summary>
        /// CarrierID
        /// </summary>
        [SugarColumn(IsNullable = false)]
        public string CarrierID { get; set; } = "";

        /// <summary>
        /// 操作的料盒
        /// </summary>
        public string LoadPort { get; set; } = eLoadPort.LP1.ToString();

        /// <summary>
        /// 开始时间
        /// </summary>
        public DateTime StartTime { get; set; } = DateTime.Now;

        /// <summary>
        /// 结束时间
        /// </summary>
        public DateTime EndTime { get; set; } = DateTime.Now;

        /// <summary>
        /// 对应EAP的AutoStart
        /// </summary>
        public bool AutoStart { get; set; } = true;

        /// <summary>
        /// 状态
        /// </summary>
        [SugarColumn(IsNullable = false, DefaultValue = "")]
        public string State { get; set; } = eControlJobState.QUEUED.ToString();

        /// <summary>
        /// 创建者，本地跑货用登录用户名 EAP时候写入EAP
        /// </summary>
        [SugarColumn(IsNullable = false, DefaultValue = "")]
        public string Creator { get; set; } = "";

        /// <summary>
        /// Process Job列表
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        [Navigate(NavigateType.OneToMany, nameof(ProcessJob.PJGuid))]
        public List<ProcessJob>? PJList { get; set; }




    }
}
