using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using JZNB.AOI.Common;


namespace JZNB.AOI.Model.RecipeModel
{
    [Serializable]
    public partial class WaferCenter : RecipeModuleBase
    {
       
        public WaferCenter()
        {
            Name = "WaferCenter";
            DisplayName = "Wafer center";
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
