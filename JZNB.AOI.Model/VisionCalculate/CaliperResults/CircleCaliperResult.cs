using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.VisionCalculate.CaliperResults
{
    /// <summary>
    /// 圆形卡尺测量结果
    /// </summary>
    public class CircleCaliperResult : CaliperResultBase
    {
        /// <summary>
        /// 拟合圆心行坐标
        /// </summary>
        public double CenterRow { get; set; }

        /// <summary>
        /// 拟合圆心列坐标
        /// </summary>
        public double CenterColumn { get; set; }

        /// <summary>
        /// 拟合半径
        /// </summary>
        public double Radius { get; set; }

        /// <summary>
        /// 拟合得分（0-1）
        /// </summary>
        public double Score { get; set; }

        /// <summary>
        /// 起始角度
        /// </summary>
        public double StartAngle { get; set; }

        /// <summary>
        /// 结束角度
        /// </summary>
        public double EndAngle { get; set; }

        /// <summary>
        /// 所有有效边缘点
        /// </summary>
        public List<EdgePoint> EdgePoints { get; set; } = new List<EdgePoint>();

        /// <summary>
        /// OK点行坐标
        /// </summary>
        public double[] OkRows => EdgePoints.Where(p => p.IsValid).Select(p => p.Row).ToArray();

        /// <summary>
        /// OK点列坐标
        /// </summary>
        public double[] OkColumns => EdgePoints.Where(p => p.IsValid).Select(p => p.Column).ToArray();

        /// <summary>
        /// NG点行坐标
        /// </summary>
        public List<double> NgRows { get; set; } = new List<double>();

        /// <summary>
        /// NG点列坐标
        /// </summary>
        public List<double> NgColumns { get; set; } = new List<double>();

        /// <summary>
        /// 圆度误差
        /// </summary>
        public double Roundness { get; set; }

        /// <summary>
        /// 拟合圆XLD轮廓
        /// </summary>
        public HObject FittedCircleContour { get; set; }

        /// <summary>
        /// 清空结果
        /// </summary>
        public void Clear()
        {
            CenterRow = 0;
            CenterColumn = 0;
            Radius = 0;
            Score = 0;
            EdgePoints.Clear();
            NgRows.Clear();
            NgColumns.Clear();
            Roundness = 0;
            FittedCircleContour?.Dispose();
            FittedCircleContour = null;
            IsValid = false;
            ErrorMessage = string.Empty;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                FittedCircleContour?.Dispose();
                FittedCircleContour = null;
            }
            base.Dispose(disposing);
        }
    }
}
