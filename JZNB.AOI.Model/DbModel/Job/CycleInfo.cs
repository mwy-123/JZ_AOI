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
    /// Cycle信息类
    /// </summary>
    public class CycleInfo 
    {
        /// <summary>
        /// 主键
        /// </summary>
        [SugarColumn(IsPrimaryKey = true)]
        public Guid CycleGuid { get; set; } = Guid.NewGuid();

        /// <summary>
        /// 对应的Lot主键
        /// </summary>
        [SugarColumn(IsNullable = false)]
        public Guid LotGuid { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Cycle 名称
        /// </summary>
        [SugarColumn(IsNullable = false)]
        public string? CycleName { get; set; }

        /// <summary>
        /// 当前cycle次数
        /// </summary>
        [SugarColumn(IsNullable = false)]
        public int CycleTime { get; set; }

        /// <summary>
        /// 开始时间
        /// </summary>
        public DateTime StartTime { get; set; } = DateTime.Now;

        /// <summary>
        /// 结束时间
        /// </summary>
        public DateTime EndTime { get; set; } = DateTime.Now;

        /// <summary>
        /// 状态
        /// </summary>
        [SugarColumn(IsNullable = false, DefaultValue = "")]
        public string State { get; set; } = eCommonState.Wait.ToString();

    }
}
