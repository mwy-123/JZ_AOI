using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.RecipeModel.Crack
{
    /// <summary>
    /// Crack 信息模型
    /// </summary>
    public partial class CrackInfo : RecipeModuleBase
    {

        public CrackInfo()
        {
            Name = "Crack";
            DisplayName = "Crack";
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
