using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel.Base
{
    /// <summary>
    /// 角色权限信息 类
    /// </summary>
    public class RoleInfo
    {
        //[SugarColumn]：SQLSugar 的特性，用于配置该属性与数据库表字段的映射关系。
        //IsIdentity = true：表示该字段是 自增列（数据库会自动为新记录分配唯一值，无需手动插入）。
        //IsPrimaryKey = true：表示该字段是 主键（唯一标识一条记录，确保数据唯一性）。
        /// <summary>
        /// 角色ID
        /// </summary>
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int RoleId { get; set; }

        /// <summary>
        /// 角色名称
        /// </summary>
        public string RoleName { get; set; } = "";

        /// <summary>
        /// 启用 Recipe
        /// </summary>
        public bool EnableRecipe { get; set; }

        /// <summary>
        /// 是否允许查看 历史记录
        /// </summary>
        public bool EnableHistory { get; set; }

        /// <summary>
        /// 是否允许使用 手动操作 功能
        /// </summary>
        public bool EnableManual { get; set; }

        /// <summary>
        /// 是否允许进行 配置 操作
        /// </summary>
        public bool EnableConfig { get; set; }

        /// <summary>
        /// 软删除标识
        /// </summary>
        public bool IsDeleted { get; set; }

    }
}
