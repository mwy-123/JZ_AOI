using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.VisionCalculate.CaliperInfo
{
    /// <summary>
    /// 线性卡尺（Rake）参数
    /// </summary>
    public class RakeCaliperInfo : CaliperInfoBase
    {
        /// <summary>
        /// 卡尺索引
        /// </summary>
        public int Index { get; set; }

        /// <summary>
        /// 卡尺名称
        /// </summary>
        public string Name { get; set; } = string.Empty;

        private double row1;
        /// <summary>
        /// 检测线起点行坐标
        /// </summary>
        public double Row1
        {
            get => row1;
            set { row1 = value; OnPropertyChanged(); }
        }

        private double column1;
        /// <summary>
        /// 检测线起点列坐标
        /// </summary>
        public double Column1
        {
            get => column1;
            set { column1 = value; OnPropertyChanged(); }
        }

        private double row2;
        /// <summary>
        /// 检测线终点行坐标
        /// </summary>
        public double Row2
        {
            get => row2;
            set { row2 = value; OnPropertyChanged(); }
        }

        private double column2;
        /// <summary>
        /// 检测线终点列坐标
        /// </summary>
        public double Column2
        {
            get => column2;
            set { column2 = value; OnPropertyChanged(); }
        }

        private int elements = 10;
        /// <summary>
        /// 测量矩形数量（卡尺齿数）
        /// </summary>
        public int Elements
        {
            get => elements;
            set
            {
                if (elements != value)
                {
                    elements = Math.Max(1, value);
                    OnPropertyChanged();
                }
            }
        }


        private double phi;

        /// <summary>
        /// 旋转角度（弧度）
        /// </summary>
        public double Phi
        {
            get { return phi; }
            set { phi = value; OnPropertyChanged(); }
        }


        private int detectHeight = 100;
        /// <summary>
        /// 检测高度（沿检测方向）
        /// </summary>
        public int DetectHeight
        {
            get => detectHeight;
            set
            {
                if (detectHeight != value)
                {
                    detectHeight = Math.Max(1, value);
                    OnPropertyChanged();
                }
            }
        }

        private int detectWidth = 20;
        /// <summary>
        /// 检测宽度（垂直于检测方向）
        /// </summary>
        public int DetectWidth
        {
            get => detectWidth;
            set
            {
                if (detectWidth != value)
                {
                    detectWidth = Math.Max(1, value);
                    OnPropertyChanged();
                }
            }
        }


        /// <summary>
        /// 将仿射矩形ROI参数转换为Rake卡尺参数
        /// </summary>
        /// <param name="roi"></param>
        /// <returns></returns>
        public bool SetRakeParam(RoiItem roi)
        {
            if (roi.Roitype != RoiType.RotatedRectangle) return false;

            HTuple hv_Cos = new HTuple();
            HTuple hv_Sin = new HTuple();
            HTuple hv_Col1 = new HTuple(), hv_Row1 = new HTuple();
            HTuple hv_Col2 = new HTuple(), hv_Row2 = new HTuple();
            HTuple hv_Col3 = new HTuple(), hv_Row3 = new HTuple();
            HTuple hv_Col4 = new HTuple(), hv_Row4 = new HTuple();

            HTuple hv_ROILineRow1 = new HTuple(), hv_ROILineCol1 = new HTuple();
            HTuple hv_ROILineRow2 = new HTuple(), hv_ROILineCol2 = new HTuple();

            try
            {
                //计算仿射矩形角度的三角函数值
                hv_Cos.Dispose();
                HOperatorSet.TupleCos(roi.Phi, out hv_Cos);

                hv_Sin.Dispose();
                HOperatorSet.TupleSin(roi.Phi, out hv_Sin);

                //计算仿射矩形的四个顶点坐标
                //矩形第一个端点坐标
                hv_Col1.Dispose();
                using (HDevDisposeHelper dh = new HDevDisposeHelper())
                {
                    hv_Col1 = 1.0 * ((roi.Col - (roi.Length1 * hv_Cos)) - (roi.Length2 * hv_Sin));
                }
                hv_Row1.Dispose();
                using (HDevDisposeHelper dh = new HDevDisposeHelper())
                {
                    hv_Row1 = 1.0 * (roi.Row - (((-roi.Length1) * hv_Sin) + (roi.Length2 * hv_Cos)));
                }

                HObject cross = new HObject();
                HOperatorSet.GenCrossContourXld(out  cross, hv_Row1, hv_Col1, 15, 3.14);

                //矩形第二个端点坐标
                hv_Col2.Dispose();
                using (HDevDisposeHelper dh = new HDevDisposeHelper())
                {
                    hv_Col2 = 1.0 * ((roi.Col + (roi.Length1 * hv_Cos)) - (roi.Length2 * hv_Sin));
                }
                hv_Row2.Dispose();
                using (HDevDisposeHelper dh = new HDevDisposeHelper())
                {
                    hv_Row2 = 1.0 * (roi.Row - ((roi.Length1 * hv_Sin) + (roi.Length2 * hv_Cos)));
                }

                HObject cross1 = new HObject();
                HOperatorSet.GenCrossContourXld(out cross1, hv_Row2, hv_Col2, 15, 3.14);


                //矩形第三个端点坐标
                hv_Col3.Dispose();
                using (HDevDisposeHelper dh = new HDevDisposeHelper())
                {
                    hv_Col3 = 1.0 * ((roi.Col + (roi.Length1 * hv_Cos)) + (roi.Length2 * hv_Sin));
                }
                hv_Row3.Dispose();
                using (HDevDisposeHelper dh = new HDevDisposeHelper())
                {
                    hv_Row3 = 1.0 * (roi.Row - ((roi.Length1 * hv_Sin) - (roi.Length2 * hv_Cos)));
                }

                HObject cross2 = new HObject();
                HOperatorSet.GenCrossContourXld(out cross2, hv_Row3, hv_Col3, 15, 3.14);

                //矩形第四个端点坐标
                hv_Col4.Dispose();
                using (HDevDisposeHelper dh = new HDevDisposeHelper())
                {
                    hv_Col4 = 1.0 * ((roi.Col - (roi.Length1 * hv_Cos)) + (roi.Length2 * hv_Sin));
                }
                hv_Row4.Dispose();
                using (HDevDisposeHelper dh = new HDevDisposeHelper())
                {
                    hv_Row4 = 1.0 * (roi.Row - (((-roi.Length1) * hv_Sin) - (roi.Length2 * hv_Cos)));
                }

                HObject cross3 = new HObject();
                HOperatorSet.GenCrossContourXld(out cross3, hv_Row4, hv_Col4, 15, 3.14);

                //设置ROI检测线：使用仿射矩形Length2所在的中心线作为rake工具的检测线
                hv_ROILineRow1.Dispose();
                using (HDevDisposeHelper dh = new HDevDisposeHelper())
                {
                    hv_ROILineRow1 = (hv_Row1 + hv_Row4) * 0.5;
                }
                hv_ROILineCol1.Dispose();
                using (HDevDisposeHelper dh = new HDevDisposeHelper())
                {
                    hv_ROILineCol1 = (hv_Col1 + hv_Col4) * 0.5;
                }
                hv_ROILineRow2.Dispose();

                HObject cross4 = new HObject();
                HOperatorSet.GenCrossContourXld(out cross4, hv_ROILineRow1, hv_ROILineCol1, 15, 3.14);

                using (HDevDisposeHelper dh = new HDevDisposeHelper())
                {
                    hv_ROILineRow2 = (hv_Row2 + hv_Row3) * 0.5;
                }
                hv_ROILineCol2.Dispose();
                using (HDevDisposeHelper dh = new HDevDisposeHelper())
                {
                    hv_ROILineCol2 = (hv_Col2 + hv_Col3) * 0.5;
                }

                HObject cross5 = new HObject();
                HOperatorSet.GenCrossContourXld(out cross5, hv_ROILineRow2, hv_ROILineCol2, 15, 3.14);

                //坐标赋值
                this.Phi = roi.Phi;
                this.Row1 = hv_ROILineRow1;
                this.Column1 = hv_ROILineCol1;
                this.Row2 = hv_ROILineRow2;
                this.Column2 = hv_ROILineCol2;
                this.DetectWidth = 20;
                this.DetectHeight = (int)roi.Length1;
                this.DetectHeight = (int)( roi.Length1);

            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{ex}");
            }
            finally
            {
                hv_Cos.Dispose();
                hv_Sin.Dispose();

                hv_Col1.Dispose();
                hv_Row1.Dispose();
                hv_Col2.Dispose();
                hv_Row2.Dispose();
                hv_Col3.Dispose();
                hv_Row3.Dispose();
                hv_Col4.Dispose();
                hv_Row4.Dispose();

                hv_ROILineRow1.Dispose();
                hv_ROILineCol1.Dispose();
                hv_ROILineRow2.Dispose();
                hv_ROILineCol2.Dispose();
            }
            return true;
        }

        public double LineLength
        {
            get 
            {
                // 直线长度 = √(直角边 a² + 直角边 b²)
                return Math.Sqrt(Math.Pow(Row2 - Row1, 2) + Math.Pow(Column2 - Column1, 2));
            }
        }

        /// <summary>
        /// 检测线角度
        /// </summary>
        public double LineAngle
        {
            get
            {
                // 先算弧度值
                double radian = Math.Atan2(Row2 - Row1, Column2 - Column1);
                // 转成角度制（弧度 × 180 / π）
                double angle = radian * 180 / Math.PI;
                return angle;
            }
        }
            
    }
}
