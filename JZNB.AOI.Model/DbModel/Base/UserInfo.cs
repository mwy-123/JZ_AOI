using JZNB.AOI.Common;
using SqlSugar;

namespace JZNB.AOI.Model.DbModel.Base
{
    public class UserInfo
    {
        //[SugarColumn]：SQLSugar 的特性，用于配置该属性与数据库表字段的映射关系。
        //IsIdentity = true：表示该字段是 自增列（数据库会自动为新记录分配唯一值，无需手动插入）。
        //IsPrimaryKey = true：表示该字段是 主键（唯一标识一条记录，确保数据唯一性）。
        /// <summary>
        /// 用户ID
        /// </summary>
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int UserId { get; set; }

        /// <summary>
        /// 用户名
        /// </summary>
        public string UserName { get; set; } = "";

        /// <summary>
        /// 密码
        /// </summary>
        public string Password { get; set; } = "";

        [SugarColumn(IsIgnore =true)]
        public UserLevel UserLevel { get; set; }

        /// <summary>
        /// 用于关联 RoleInfo 表的 RoleId（即 “外键”），表示当前用户所属的角色
        /// </summary>
        public int RoleId { get; set; }


        //NavigateType.OneToOne：表示 “一对一” 关系（一个用户对应一个角色）
        //nameof(RoleId)：指定关联的外键字段为当前类的 RoleId，即通过 UserInfo.RoleId 与 RoleInfo.RoleId 进行关联
        /// <summary>
        /// 导航属性 RoleInfo
        /// </summary>
        [Navigate(NavigateType.OneToOne, nameof(RoleId))]
        public RoleInfo? RoleInfo { get; set; }

        /// <summary>
        /// 软删除标识
        /// </summary>
        public bool IsDeleted { get; set; }

    }

}
