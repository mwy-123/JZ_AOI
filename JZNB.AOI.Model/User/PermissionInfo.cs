using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.User
{
    /// <summary>
    /// 权限信息类
    /// </summary>
    public class PermissionInfo
    {
        public bool EnableRecipe { get; set; }
        public bool EnableHistory { get; set; }
        public bool EnableManual { get; set; }
        public bool EnableConfig { get; set; }
    }
}
