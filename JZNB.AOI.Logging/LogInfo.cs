using System;
using SqlSugar;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Logging
{
    //SplitTable：SqlSugar 的分表特性标记，指定当前实体类对应的表采用 按月分表 的策略
    //SugarTable：SqlSugar 的表名映射特性，定义了分表后的 表名格式
    [SqlSugar.SplitTable(SqlSugar.SplitType.Month)]
    [SugarTable("LogInfo_{year}{month}{day}")]
    public class LogInfo
    {
        [SugarColumn(IsPrimaryKey = true, IsIdentity = false)]
        public Guid LogId { get; set; } = Guid.NewGuid();
        /// <summary>
        /// 时间
        /// </summary>
        [SplitField]
        public DateTime DateTime { get; set; }

        /// <summary>
        /// 日志类型
        /// </summary>
        public eLogType LogType { get; set; }

        /// <summary>
        /// 消息内容
        /// </summary>
        public string Message { get; set; } = "";
    }


    public enum eLogType
    {
        /// <summary>
        /// 仅显示界面UI使用，表示全部日志级别。
        /// </summary>
        All,
        Info,
        Warn,
        Error,
        Debug,
        SimuError,
        SimuInfo
    }

}
