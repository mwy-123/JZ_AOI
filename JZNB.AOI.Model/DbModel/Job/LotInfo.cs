using CommunityToolkit.Mvvm.ComponentModel;
using Dm.util;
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
    /// 批次信息类
    /// </summary>
    public class LotInfo 
    {
        /// <summary>
        /// 主键
        /// </summary>
        [SugarColumn(IsPrimaryKey = true)]
        public Guid LotGuid { get; set; } = Guid.NewGuid();

        /// <summary>
        /// 对应的PJ主键
        /// </summary>
        [SugarColumn(IsNullable = false)]
        public Guid PJGuid { get; set; } = Guid.NewGuid();

        /// <summary>
        /// 批次名称
        /// </summary>
        [SugarColumn(IsNullable = false)]
        public string LotName { get; set; } = "";

        /// <summary>
        /// 开始时间
        /// </summary>
        public DateTime StartTime { get; set; } = DateTime.Now;

        /// <summary>
        /// 结束时间
        /// </summary>
        public DateTime EndTime { get; set; } = DateTime.Now;

        /// <summary>
        /// 对应的槽号
        /// </summary>
        public string Slots { get; set; } = "";

        /// <summary>
        /// 状态信息
        /// </summary>
        [SugarColumn(IsNullable = false, DefaultValue = "")]
        public string State { get; set; } = eCommonState.Wait.ToString();

        /// <summary>
        /// Cycle集合
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        [Navigate(NavigateType.OneToMany, nameof(CycleInfo.CycleGuid))]
        public List<CycleInfo>? CycleList { get; set; }

    }
}
