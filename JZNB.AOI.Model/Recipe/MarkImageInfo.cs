using JZNB.AOI.Model.Camera;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Recipe
{
    public class MarkImageInfo
    {
        public int Index;
        public FrameData Image;

        public MarkImageInfo(int index, FrameData image)
        {
            Index = index;
            Image = image;
        }
    }
}
