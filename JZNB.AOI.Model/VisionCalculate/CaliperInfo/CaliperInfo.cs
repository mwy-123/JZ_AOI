using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Camera;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.VisionCalculate.CaliperInfo
{
    /// <summary>
    /// 卡尺信息类 - 包含卡尺的完整信息（用于集合管理）
    /// </summary>
    public class CaliperInfo
    {
        public HObject Image { get; set;  } = new HObject();

        public  RoiItem ShapeModeRoi { get;set; } = new RoiItem();

        public HTuple shapeModeHandle { get; set; } = new HTuple();
        /// <summary>
        /// 卡尺类型
        /// </summary>
        public CaliperType ToolType { get; set; }

        #region 参数
        public List<RakeParam> RakeParams { get; set; } = new();

        #endregion
    }


    public class RakeParam
    {
        public RoiItem RoiItem { get; set; } 
        public RakeCaliperInfo RakeInfo { get; set; } = new RakeCaliperInfo();
        public CircleCaliperInfo CircleInfo { get; set; } = new CircleCaliperInfo();

    }

    /// <summary>
    /// 卡尺事件参数
    /// </summary>
    public class CaliperEventArgs : EventArgs
    {
        public CaliperInfo CaliperInfo { get; set; }
    }
}
