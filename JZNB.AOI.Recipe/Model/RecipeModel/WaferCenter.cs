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



        public override void LoadMarkTempelates(string documentPath)
        {
            
        }

        public override bool Run()
        {
            return true;
        }

        public override void SaveMarkTempelates(string documentPath)
        {
            
        }
    }
}
