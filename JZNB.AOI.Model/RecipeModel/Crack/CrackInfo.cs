using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace JZNB.AOI.Model.RecipeModel.Crack
{
    /// <summary>
    /// Crack 信息模型
    /// </summary>
    public partial class CrackInfo : RecipeModuleBase
    {
        #region 创建Golden数据
        private List<int> colNums = new();
        /// <summary>
        /// 一个Die分成几列Site
        /// </summary>
        public List<int> ColNums
        {
            get { return colNums; }
            set { colNums = value;  OnPropertyChanged(); }
        }



        private List<int> rowNums = new();
        /// <summary>
        /// 一个Die分成几行Site
        /// </summary>
        public List<int> RowNums
        {
            get { return rowNums; }
            set { rowNums = value; OnPropertyChanged(); }
        }



        private List<double> stepCols = new();
        /// <summary>
        /// 水平方向的步距（单位：mm），即相机每次水平移动的距离
        /// </summary>
        public List<double> StepCols
        {
            get { return stepCols; }
            set { stepCols = value; OnPropertyChanged(); }
        }

        private List<double> stepRows = new();
        /// <summary>
        ///  垂直方向的步距（单位：mm），即相机每次垂直移动的距离
        /// </summary>
        public List<double> StepRows
        {
            get { return stepRows; }
            set { stepRows = value; OnPropertyChanged(); }
        }
        #endregion
        public CrackInfo()
        {
            Name = "Crack";
            DisplayName = "Crack";
        }

        public string DieMarkPosImagePath { get; set; } = "";

        /// <summary>
        /// 使用的镜头
        /// </summary>
        [XmlIgnore]
        public Magnification SelectedMagnification { get; set; } = Magnification.Lens_10X;

        /// <summary>
        /// 使用的相机
        /// </summary>
        public CameraType SelectedCameraType { get; set; } = CameraType.WhiteLightCamera;

        public override bool Cancel()
        {
            return true;
        }

        public override bool Run(MeasureRecipe recipe)
        {
            return true;
        }
    }
}
