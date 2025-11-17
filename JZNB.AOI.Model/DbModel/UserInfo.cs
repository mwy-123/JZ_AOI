using SqlSugar;

namespace JZNB.AOI.Model.DbModel
{
    public class UserInfo
    {
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int UserId { get; set; }

        public string UserName { get; set; } = "";

        public string Password { get; set; } = "";

        public int RoleId { get; set; }


        [Navigate(NavigateType.OneToOne, nameof(RoleId))]
        public RoleInfo? RoleInfo { get; set; }

        public bool IsDeleted { get; set; }

    }

}
