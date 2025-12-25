using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.VisionCalculate.CaliperResults
{
    /// <summary>
    /// Rake（线性卡尺）测量结果
    /// </summary>
    public class RakeResult : CaliperResultBase
    {
        /// <summary>
        /// 每个测量位置的结果
        /// </summary>
        public List<SingleCaliperResult> MeasureResults { get; set; } = new List<SingleCaliperResult>();

        /// <summary>
        /// 所有有效边缘点（汇总）
        /// </summary>
        public List<EdgePoint> AllValidEdges { get; set; } = new List<EdgePoint>();

        /// <summary>
        /// 有效点数量
        /// </summary>
        public int ValidPointCount => AllValidEdges.Count;

        /// <summary>
        /// OK点行坐标（用于显示）
        /// </summary>
        public double[] OkRows => AllValidEdges.Select(p => p.Row).ToArray();

        /// <summary>
        /// OK点列坐标（用于显示）
        /// </summary>
        public double[] OkColumns => AllValidEdges.Select(p => p.Column).ToArray();

        /// <summary>
        /// 清空结果
        /// </summary>
        public void Clear()
        {
            MeasureResults.Clear();
            AllValidEdges.Clear();
            IsValid = false;
            ErrorMessage = string.Empty;
        }
    }
}
