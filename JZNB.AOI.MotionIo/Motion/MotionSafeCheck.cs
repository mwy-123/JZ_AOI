using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Documents;

namespace JZNB.AOI.MotionIo.Motion
{
    public class MotionSafeCheck
    {
        public MotionSafeCheck()
        {
            MotionMgr.Instance.ManualMotionCheckEvent += ManualMotionCheck;
            MotionMgr.Instance.AutoMotionCheckEvent += AutoMotionCheck;
            MotionMgr.Instance.HomeMotionCheckEvent += HomeMotionCheck;
        }

        public bool ManualMotionCheck(int axis)
        {
            return true;
        }
        public bool AutoMotionCheck(int axis)
        {
            return true;
        }
        public bool HomeMotionCheck(int axis)
        {
            return true;
        }
    }
}
