using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using JZNB.AOI.Common;


namespace JZNB.AOI.Recipe.Model
{
    [Serializable]
    public partial class WaferInfo : RecipeModuleBase
    {
        [ObservableProperty]
        private WaferSize _waferSize= WaferSize.Inch12;

        [ObservableProperty]
        private FiducialType _fiducialType = FiducialType.Notch;

        [ObservableProperty]
        private double _waferRadius = 150;

        [ObservableProperty]
        private uint _cycleCount = 1;

        [ObservableProperty]
        private RectSize _dieSize = new RectSize();

        [ObservableProperty]
        private double _dieStep = 0;

        [ObservableProperty]
        private double _waferRowCount = 0;

        [ObservableProperty]
        private double _waferColCount = 0;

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
