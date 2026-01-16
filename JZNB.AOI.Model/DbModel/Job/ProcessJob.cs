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
    /// ProcessJob类
    /// </summary>
    public class ProcessJob
    {
        /// <summary>
        /// 主键
        /// </summary>
        [SugarColumn(IsPrimaryKey = true)]
        public Guid PJGuid { get; set; } = Guid.NewGuid();

        /// <summary>
        /// 对应的ControlJob主键
        /// </summary>
        [SugarColumn(IsNullable = false)]
        public Guid CJGuid { get; set; }


        /// <summary>
        /// 对应的LotInfo主键
        /// </summary>
        [SugarColumn(IsNullable = false)]
        public Guid LotGuid { get; set; }


        [SugarColumn(IsIgnore = true)]
        [Navigate(NavigateType.ManyToOne, nameof(CJGuid))]
        public ControlJob? CJ { get; set; }

        /// <summary>
        /// ProcessJob名称
        /// </summary>
        [SugarColumn(IsNullable = false)]
        public string PJName { get; set; } = "";


        /// <summary>
        /// CarrierID
        /// </summary>
        [SugarColumn(IsNullable = false)]
        public string CarrierID { get; set; } = "";


        /// <summary>
        /// 开始时间
        /// </summary>
        public DateTime StartTime { get; set; } = DateTime.Now;

        /// <summary>
        /// 结束时间
        /// </summary>
        public DateTime EndTime { get; set; } = DateTime.Now;

        /// <summary>
        /// 配方名称
        /// </summary>
        [SugarColumn(IsNullable = false)]
        public string RecipeName { get; set; } = "";

        /// <summary>
        /// 状态
        /// </summary>
        [SugarColumn(IsNullable = false, DefaultValue = "")]
        public string State { get; set; } = eProcessJobState.QUEUED.ToString();

        /// <summary>
        /// 创建人，本地跑货是登录用户 EAP时候写入EAP
        /// </summary>

        [SugarColumn(IsNullable = false, DefaultValue = "")]
        public string Creator { get; set; } = "";

        /// <summary>
        /// 对应EAP的材料顺序
        /// </summary>
        public string MaterialOrder { get; set; } = eProcessOrderMgmt.ARRIVAL.ToString();

        /// <summary>
        /// 批次信息
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        [Navigate(NavigateType.OneToOne, nameof(LotGuid))]
        public LotInfo? Lot { get; set; }

    }
}
