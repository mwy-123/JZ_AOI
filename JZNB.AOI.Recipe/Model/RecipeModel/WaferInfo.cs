using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using JZNB.AOI.Common;


namespace JZNB.AOI.Recipe.Model
{
    [Serializable]
    public partial class WaferInfo : RecipeModuleBase
    {
        [ObservableProperty]
        private WaferSize waferSize= WaferSize.Inch12;

        [ObservableProperty]
        private FiducialType fiducialType = FiducialType.Notch;

        [ObservableProperty]
        private double waferRadius = 150;

        [ObservableProperty]
        private uint cycleCount = 1;

        [ObservableProperty]
        private RectSize dieSize = new RectSize();

        [ObservableProperty]
        private double dieStep = 0;

        [ObservableProperty]
        private double waferRowCount = 0;

        [ObservableProperty]
        private double waferColCount = 0;

        public WaferInfo ()
        {
            Name = "WaferInfo";
            DisplayName = "Wafer Info";
            InitMarks();
        }

        public override void InitMarks()
        {
        }

        public override void LoadMarkTempelates(string documentPath)
        {
        }

        public override void SaveMarkTempelates(string documentPath)
        {
        }
    }
}
