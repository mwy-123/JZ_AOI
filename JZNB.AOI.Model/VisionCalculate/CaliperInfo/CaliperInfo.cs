using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Camera.ROI;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace JZNB.AOI.Model.VisionCalculate.CaliperInfo
{
    /// <summary>
    /// 卡尺信息类 - 包含卡尺的完整信息（用于集合管理）
    /// </summary>
    public class CaliperInfo
    {

        public RoiItem ShapeModeRoi { get;set; } = new RoiItem();

        public HTuple shapeModeHandle { get; set; } = new HTuple();

        public bool IsShapeMode { get; set; }
        /// <summary>
        /// 卡尺类型
        /// </summary>
        public CaliperType ToolType { get; set; }

        #region 参数
        public List<RakeParam> RakeParams { get; set; } = new();

        #endregion
    }
    /// <summary>
    /// 用于序列化保存的卡尺信息
    /// </summary>
    public class CaliperSave
    {
        public RoiItem ShapeModeRoi { get; set; } = new RoiItem();
        public string ShapeModeHandlePath { get; set; } = string.Empty;
  
        /// <summary>
        /// 卡尺类型
        /// </summary>
        public CaliperType ToolType { get; set; }

        #region 参数
        public List<RakeParam> RakeParams { get; set; } = new();

        public bool IsShapeMode { get; set; } = true;
        #endregion

        public bool GetShapeModeHandle(out HTuple hTuple)
        {
            hTuple = new HTuple();

            if (File.Exists(ShapeModeHandlePath) == false)
            {
                return false;
            }
            // Initialize local and output iconic variables 
            try
            {
                hTuple.Dispose();
                HOperatorSet.ReadShapeModel(ShapeModeHandlePath, out hTuple);
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }
        public bool GetNCCModeHandle(out HTuple hTuple)
        {
            hTuple = new HTuple();

            if (File.Exists(ShapeModeHandlePath) == false)
            {
                return false;
            }
            // Initialize local and output iconic variables 
            try
            {
                hTuple.Dispose();
                HOperatorSet.ReadNccModel(ShapeModeHandlePath, out hTuple);
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public CaliperInfo GetCaliperInfo()
        {
            CaliperInfo caliperInfo = new CaliperInfo();
            HTuple hTuple = new HTuple();
            if(IsShapeMode)
            {
                if (GetShapeModeHandle(out hTuple) == false)
                {
                    caliperInfo = null;
                    return caliperInfo;
                }

            }
            else
            {
                if (GetNCCModeHandle(out hTuple) == false)
                {
                    caliperInfo = null;
                    return caliperInfo;
                }
            }
            caliperInfo.IsShapeMode  = IsShapeMode;
            caliperInfo.ToolType = ToolType;
            caliperInfo.ShapeModeRoi = ShapeModeRoi;
            caliperInfo.shapeModeHandle = hTuple;
            caliperInfo.RakeParams = RakeParams;
            return caliperInfo;
        }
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
