using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.VisionCalculate.CaliperResults
{
    /// <summary>
    /// 单个卡尺测量结果
    /// </summary>
    public class SingleCaliperResult:CaliperResultBase
    {
        /// <summary>
        /// 检测到的所有边缘点
        /// </summary>
        public List<EdgePoint> EdgePoints { get; set; } = new List<EdgePoint>();

        /// <summary>
        /// 有效边缘点数量
        /// </summary>
        public int ValidEdgeCount => EdgePoints.Count(p => p.IsValid);

        /// <summary>
        /// 第一个边缘点
        /// </summary>
        public EdgePoint? FirstEdge => EdgePoints.FirstOrDefault(p => p.IsValid);

        /// <summary>
        /// 最后一个边缘点
        /// </summary>
        public EdgePoint? LastEdge => EdgePoints.LastOrDefault(p => p.IsValid);

        /// <summary>
        /// 幅度最大的边缘点
        /// </summary>
        public EdgePoint? MaxAmplitudeEdge => EdgePoints
            .Where(p => p.IsValid)
            .OrderByDescending(p => Math.Abs(p.Amplitude))
            .FirstOrDefault();

        /// <summary>
        /// 清空结果
        /// </summary>
        public void Clear()
        {
            EdgePoints.Clear();
            IsValid = false;
            ErrorMessage = string.Empty;
        }

        /// <summary>
        /// 从Halcon测量结果填充
        /// </summary>
        public void FromHalconResult(HTuple rowEdge, HTuple colEdge, HTuple amplitude, HTuple distance)
        {
            EdgePoints.Clear();

            if (rowEdge == null || rowEdge.Length == 0)
            {
                IsValid = false;
                return;
            }

            for (int i = 0; i < rowEdge.Length; i++)
            {
                EdgePoints.Add(new EdgePoint
                {
                    Row = rowEdge[i].D,
                    Column = colEdge[i].D,
                    Amplitude = amplitude != null && i < amplitude.Length ? amplitude[i].D : 0,
                    Distance = distance != null && i < distance.Length ? distance[i].D : 0,
                    Index = i,
                    IsValid = true
                });
            }

            IsValid = EdgePoints.Count > 0;
        }
    }
}
