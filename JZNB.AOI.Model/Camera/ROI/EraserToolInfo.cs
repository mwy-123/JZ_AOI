using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Camera.ROI
{
    public class EraserToolInfo
    {
        public HObject Image;
        public RoiItem Roiitem;

        // 带参构造函数
        public EraserToolInfo(HObject image, RoiItem roi)
        {
            Image = image;
            Roiitem = roi;
        }

    }
}
