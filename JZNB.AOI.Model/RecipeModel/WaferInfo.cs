using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using JZNB.AOI.Common;


namespace JZNB.AOI.Model.RecipeModel
{
    [Serializable]
    public partial class WaferInfo : RecipeModuleBase
    {

        /// <summary>
        /// 晶圆尺寸
        /// </summary>
        [ObservableProperty]
        private WaferSize waferSize= WaferSize.Inch12;

        /// <summary>
        /// Notch类型
        /// </summary>
        [ObservableProperty]
        private FiducialType fiducialType = FiducialType.Notch;

        /// <summary>
        /// 晶圆半径
        /// </summary>
        [ObservableProperty]
        private double waferRadius = 150;

        public int DieCount { get; set; } = 1;

        private double loadWaferAngle = 0;
        public double LoadWaferAngle
        {
            get => loadWaferAngle;
            set
            {
                SetProperty(ref loadWaferAngle, value);
            }
        }

        /// <summary>
        /// 循环次数
        /// </summary>
        [ObservableProperty]
        private uint cycleCount = 1;


        /// <summary>
        /// Die的尺寸信息
        /// </summary>
        [ObservableProperty]
        private RectSize dieSize = new RectSize();


        [ObservableProperty]
        private double dieStep = 0;

        /// <summary>
        /// 晶圆总行数
        /// </summary>
        [ObservableProperty]
        private double waferRowCount = 0;


        /// <summary>
        /// 晶圆总列数
        /// </summary>
        [ObservableProperty]
        private double waferColCount = 0;

        public WaferInfo ()
        {
            Name = "WaferInfo";
            DisplayName = "Wafer Info";
   
        }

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
