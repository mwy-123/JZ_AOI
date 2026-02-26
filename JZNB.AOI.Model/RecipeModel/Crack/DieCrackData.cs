using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Camera.ROI;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace JZNB.AOI.Model.RecipeModel.Crack
{
    public class DieCrackData:ObservableObject
    {
        private CameraType currentCamera;
        /// <summary>
        /// Crack 使用的相机
        /// </summary>
        public CameraType CurrentCamera
        {
            get { return currentCamera; }
            set { currentCamera = value;  OnPropertyChanged(); }
        }

        private Magnification currentLen = Magnification.Lens_10X;
        /// <summary>
        /// Crack使用的镜头
        /// </summary>
        public Magnification CurrentLen
        {
            get { return  currentLen; }
            set {  currentLen = value; OnPropertyChanged(); }
        }


        private RectSize dieSize;

        public RectSize DieSize
        {
            get { return dieSize; }
            set { dieSize = value;  OnPropertyChanged(); }
        }


        private double dieWidth;
        /// <summary>
        ///  Die 宽度
        /// </summary>
        public double DieWidth
        {
            get { return dieWidth; }
            set { SetProperty(ref dieWidth, value); }
        }

        private double dieHeight;
        /// <summary>
        ///  Die 高度
        /// </summary>
        public double DieHeight
        {
            get { return dieHeight; }
            set { SetProperty(ref dieHeight, value); }
        }

        private Position2D leftTopMarkPos = new();
		/// <summary>
		/// 左上角Mark的机械坐标位置
		/// </summary>
		public Position2D LeftTopMarkPos
        {
			get { return leftTopMarkPos; }
			set { leftTopMarkPos = value; OnPropertyChanged(); }
		}


        private Position2D rightDownMarkPos = new();
        /// <summary>
        /// 右下角Mark的机械坐标位置
        /// </summary>
        public Position2D RightDownMarkPos
        {
            get { return rightDownMarkPos; }
            set { rightDownMarkPos = value; OnPropertyChanged(); }
        }


        private Position2D dieRelativeUnitPos = new();
        /// <summary>
        ///  当前Die 中心位置 相对于 Unit中心 的距离
        ///  以Unit 中心点  为  坐标系原点  然后Die中心点  相对于原点的距离
        /// </summary>
        public Position2D DieRelativeUnitPos
        {
            get { return dieRelativeUnitPos; }
            set { SetProperty(ref dieRelativeUnitPos, value); }
        }


        private Position2D belongUnitStagePos = new Position2D();
        /// <summary>
        ///该Die 属于的 Unit的Stage机械坐标
        /// </summary>
        public Position2D BelongUnitStagePos
        {
            get { return belongUnitStagePos; }
            set { belongUnitStagePos = value;  OnPropertyChanged(); }
        }



        public List<FindModelParam> CrackMark { get; set; } = new List<FindModelParam>();

        public DieCrackData()
        {
        
        }
    }
}
