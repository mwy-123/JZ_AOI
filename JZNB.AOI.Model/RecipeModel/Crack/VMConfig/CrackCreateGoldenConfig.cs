using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZNB.AOI.Common;
using System.Collections.ObjectModel;
using System.Xml.Serialization;

namespace JZNB.AOI.Model.RecipeModel.Crack.VMConfig
{
    public partial class CrackCreateGoldenConfig : ObservableObject
    {

        [ObservableProperty]
        public bool optimizeGddTrain;

        public string DieMarkPosImagePath { get; set; } = "";

        public string SiteImagePath { get; set; } = "";

        private List<int> colNums = new();
        /// <summary>
        /// 一个Die分成几列Site
        /// </summary>
        public List<int> ColNums
        {
            get { return colNums; }
            set { colNums = value; OnPropertyChanged(); }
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

        /// <summary>
        /// 当前选择的扫描模式
        /// </summary>
        [ObservableProperty]
        private ScanPatternType selectedScanPattern = ScanPatternType.RowByRow;

        /// <summary>
        /// 水平方向外侧重叠像素（Die边缘部分）
        /// </summary>
        [ObservableProperty]
        private int rowOutsideOverlapPix;


        /// <summary>
        /// 水平方向内侧重叠像素（Site之间）
        /// </summary>
        [ObservableProperty]
        private int rowInsideOverlapPix;

        /// <summary>
        /// 垂直方向外侧重叠像素
        /// </summary>
        [ObservableProperty]
        private int colOutsideOverlapPix;

        /// <summary>
        /// 垂直方向内侧重叠像素
        /// </summary>
        [ObservableProperty]
        private int colInsideOverlapPix;


        private StitchSiteType selectedStitchType;
        /// <summary>
        /// 当前选择的拼接方式
        /// </summary>
        public StitchSiteType SelectedStitchType
        {
            get { return selectedStitchType; }
            set
            {
                if (selectedStitchType != value)
                {
                    selectedStitchType = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// 划分的Site信息集合（每个Site包含位置、图像等信息）
        /// 一个Unit里面   可能会有多个Die，多个Die里面又会有多个Site
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<ObservableCollection<SiteMap>> siteMapList = new();

        /// <summary>
        /// 对位标记区域列表
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<CrackPosMark> dieMarkList = new();

        /// <summary>
        /// 拼接后的Die大图列表（每个Die一张）
        /// </summary>
        [property: XmlIgnore]
        [ObservableProperty]
        private ObservableCollection<HImage> dieStitchImageList = new();

        /// <summary>
        /// 当前显示的Die拼接图
        /// </summary>
        [property: XmlIgnore]
        [ObservableProperty]
        private HImage currentDieStitchImage;
    }
}
