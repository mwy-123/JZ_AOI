using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using JZNB.AOI.Common;


namespace JZNB.AOI.Recipe.Model
{
    [Serializable]
    public partial class WaferCenter : RecipeModuleBase
    {
       
        public WaferCenter()
        {
            Name = "WaferCenter";
            DisplayName = "Wafer center";
        }

        public override void InitMarks()
        {
            throw new NotImplementedException();
        }

        public override void LoadMarkTempelates(string documentPath)
        {
            throw new NotImplementedException();
        }

        public override void SaveMarkTempelates(string documentPath)
        {
            throw new NotImplementedException();
        }
    }
}
