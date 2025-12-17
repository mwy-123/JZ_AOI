using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Camera.RotationCenterCali
{
    /// <summary>
    /// 旋转中心标定点数据（用于DataGrid显示）
    /// </summary>
    public partial class RotationCenterPointData:ObservableObject
    {
        /// <summary>
        /// 序号
        /// </summary>
        private int index;


        /// <summary>
        /// 序号
        /// </summary>
        public int Index
        {
            get { return index; }          // 获取私有字段的值
            set { index = value; OnPropertyChanged(); } // 设置值并通知界面刷新
        }

        /// <summary>
        /// 旋转角度 (度)
        /// </summary>
        private double angle;

        /// <summary>
        /// 旋转角度 (度)
        /// </summary>
        public double Angle
        {
            get { return angle; }
            set { angle = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 像素行坐标 (Row/Y)
        /// </summary>
        private double pixelRow;

        /// <summary>
        /// 像素行坐标 (Row/Y)
        /// </summary>
        public double PixelRow
        {
            get { return pixelRow; }
            set { pixelRow = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 像素列坐标 (Col/X)
        /// </summary>
        private double pixelCol;

        /// <summary>
        /// 像素列坐标 (Col/X)
        /// </summary>
        public double PixelCol
        {
            get { return pixelCol; }
            set { pixelCol = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 到圆心的距离 (pixel)
        /// </summary>
        private double distanceToCenter;

        /// <summary>
        /// 到圆心的距离 (pixel)
        /// </summary>
        public double DistanceToCenter
        {
            get { return distanceToCenter; }
            set { distanceToCenter = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 与拟合圆半径的误差 (pixel) 
        /// </summary>
        private double radiusError;

        /// <summary>
        /// 与拟合圆半径的误差 (pixel)
        /// </summary>
        public double RadiusError
        {
            get { return radiusError; }
            set { radiusError = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 匹配分数
        /// </summary>
        private double matchScore;

        /// <summary>
        /// 匹配分数（通常0~1，越高表示特征匹配越精准）
        /// </summary>
        public double MatchScore
        {
            get { return matchScore; }
            set { matchScore = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 是否有效 
        /// </summary>
        private bool isValid = true;

        /// <summary>
        /// 是否有效（标记该标定点是否参与旋转中心拟合计算）
        /// </summary>
        public bool IsValid
        {
            get { return isValid; }
            set { isValid = value; OnPropertyChanged(); }
        }
    }
}
