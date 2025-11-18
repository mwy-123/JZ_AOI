using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel
{
    public class RoleInfo
    {
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int RoleId { get; set; }
        public string RoleName { get; set; } = "";

        public bool EnableRecipe { get; set; }
        public bool EnableHistory { get; set; }
        public bool EnableManual { get; set; }
        public bool EnableConfig { get; set; }
        public bool IsDeleted { get; set; }

    }
}
