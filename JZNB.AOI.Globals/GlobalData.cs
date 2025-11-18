using JZNB.AOI.Model.DbModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Globals
{
    public static class GlobalData
    {
        public static bool StopTimer { get; set; } = false;
        public static bool StopJob { get; set; } = false;

        public static UserInfo? CurrentUser { get; set; }
    }
}
