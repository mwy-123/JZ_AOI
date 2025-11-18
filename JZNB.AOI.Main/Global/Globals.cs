using JZNB.AOI.Model.DbModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Main.Global
{
    public static class Globals
    {
        public static bool StopTimer { get; set; } = false;

        public static UserInfo? CurrentUser { get; set; }
    }
}
