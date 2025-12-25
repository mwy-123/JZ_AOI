using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using JZNB.AOI.Model.VisionCalculate.CaliperResults;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.CaliperService
{
    public interface ICaliperService
    {
        (double x, double y) GetMarkeLocal(HObject Image, RoiItem shapeModeRoi, HTuple shapeModeHandle, List<RoiItem> caliperRoi, int caliperCount);
    }
}
