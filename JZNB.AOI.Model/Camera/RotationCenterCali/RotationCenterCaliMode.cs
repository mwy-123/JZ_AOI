using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Camera.RotationCenterCali
{
    /// <summary>
    /// 旋转中心标定模式数据 - 用于标定过程
    /// </summary>
    public class RotationCenterCaliMode : ObservableObject, IDisposable
    {
        #region 模板相关

        private HTuple shapeModelID;

        /// <summary>
        /// 形状模板句柄
        /// </summary>
        public HTuple ShapeModelID
        {
            get { return shapeModelID; }
            set { shapeModelID = value; OnPropertyChanged(); }
        }



        private bool isPatternTrained;

        /// <summary>
        /// 模板是否已训练
        /// </summary>
        public bool IsPatternTrained
        {
            get { return isPatternTrained; }
            set { isPatternTrained = value; OnPropertyChanged(); }
        }


        /// <summary>
        /// 模板训练图像
        /// </summary>
        private HObject trainImage;

        public HObject TrainImage
        {
            get { return trainImage; }
            set { trainImage = value; OnPropertyChanged(); }
        }



        private HObject trainRegion;

        /// <summary>
        /// 模板训练区域
        /// </summary>
        public HObject TrainRegion
        {
            get { return trainRegion; }
            set { trainRegion = value; OnPropertyChanged(); }
        }


        /// <summary>
        /// 模板中心行坐标
        /// </summary>
        private double patternCenterRow;

        public double PatternCenterRow
        {
            get { return patternCenterRow; }
            set { patternCenterRow = value; OnPropertyChanged(); }
        }


        /// <summary>
        /// 模板中心列坐标
        /// </summary>
        private double patternCenterCol;

        public double PatternCenterCol
        {
            get { return patternCenterCol; }
            set { patternCenterCol = value; OnPropertyChanged(); }
        }


        #endregion

        #region 标定参数

        /// <summary>
        /// 起始角度 (度)
        /// </summary>
        private double startAngle = 0;

        public double StartAngle
        {
            get { return startAngle; }
            set { startAngle = value; OnPropertyChanged(); }
        }


        /// <summary>
        /// 结束角度 (度)
        /// </summary>
        private double endAngle = 360;

        public double EndAngle
        {
            get { return endAngle; }
            set { endAngle = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 角度步长 (度)
        /// </summary>
        private double angleStep = 30;

        public double AngleStep
        {
            get { return angleStep; }
            set { angleStep = value; OnPropertyChanged(); }
        }


        /// <summary>
        /// 每个位置的稳定等待时间 (ms)
        /// </summary>
        private int sabilizationDelay = 1500;

        public int StabilizationDelay
        {
            get { return sabilizationDelay; }
            set { sabilizationDelay = value; OnPropertyChanged(); }
        }


        private Position2D caliXYPos = new();

        /// <summary>
        /// 旋转中心标定时 XY坐标
        /// </summary>
        public Position2D CaliXYPos
        {
            get { return caliXYPos; }
            set { caliXYPos = value;  OnPropertyChanged(); }
        }

        #endregion

        #region 标定点数据
        private ObservableCollection<RotaionCenterThickPos> thickCaliPos = new();
        /// <summary>
        /// 粗定位 手动示教点位
        /// </summary>
        public ObservableCollection<RotaionCenterThickPos> ThickCaliPos
        {
            get { return thickCaliPos; }
            set { thickCaliPos = value; OnPropertyChanged(); }
        }


        private ObservableCollection<RotaionCenterThickPos> fineCaliPos = new();
        /// <summary>
        /// 精标定  保存像素坐标
        /// </summary>
        public ObservableCollection<RotaionCenterThickPos> FineCaliPos
        {
            get { return fineCaliPos; }
            set { fineCaliPos = value; OnPropertyChanged(); }
        }
        #endregion

        #region 标定结果

        /// <summary>
        /// 标定是否完成
        /// </summary>
        public bool IsCalibrated { get; set; } = false;

        /// <summary>
        /// 旋转中心行坐标 
        /// </summary>
        public double CenterRow { get; set; }

        /// <summary>
        /// 旋转中心列坐标 
        /// </summary>
        public double CenterCol { get; set; }

        /// <summary>
        /// 拟合圆半径
        /// </summary>
        public double FitRadius { get; set; }

        #endregion

        #region 方法

        /// <summary>
        /// 清除标定点数据
        /// </summary>
        public void ClearPoints()
        {
            ThickCaliPos.Clear();
            IsCalibrated = false;
        }

        /// <summary>
        /// 添加标定点
        /// </summary>
        public void AddPoint(double x, double y)
        {
            ThickCaliPos.Add(new RotaionCenterThickPos(FineCaliPos.Count, x, y));
        }

        /// <summary>
        /// 获取粗标定点数量
        /// </summary>
        public int ThickPointCount => ThickCaliPos.Count;

        /// <summary>
        /// 获取精标定点数量
        /// </summary>
        public int FineCaliPosCount => FineCaliPos.Count;

        /// <summary>
        /// 计算需要的标定点数量
        /// </summary>
        public int GetTotalPointCount()
        {
            if (AngleStep <= 0) return 0;
            //计算总步数（向上取整后+1）
            return (int)Math.Ceiling((EndAngle - StartAngle) / AngleStep) + 1;
        }


        public (List<double> Rows, List<double> Cols) GetThickLists()
        {
                var rows = ThickCaliPos.Select(s => s.Y).ToList();
                var cols = ThickCaliPos.Select(s => s.X).ToList();
                return (rows, cols);
        }

        public (HTuple Rows, HTuple Cols) GetThickHTuple()
        {
            HTuple rows = new HTuple();
            HTuple cols = new HTuple();

            foreach (var pos in ThickCaliPos)
            {
                rows = rows.TupleConcat(pos.Y);  // Y 对应 Row
                cols = cols.TupleConcat(pos.X);  // X 对应 Col
            }

            return (rows, cols);
        }

        #endregion

        #region IDisposable

        private bool _disposed = false;

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;

            if (disposing)
            {
                if (ShapeModelID != null && ShapeModelID.Length > 0)
                {
                    try
                    {
                        HOperatorSet.ClearShapeModel(ShapeModelID);
                    }
                    catch { }
                }

                TrainImage?.Dispose();
                TrainRegion?.Dispose();
            }

            _disposed = true;
        }

        ~RotationCenterCaliMode()
        {
            Dispose(false);
        }

        #endregion
    }
}
