using JZNB.AOI.Common;
using JZNB.AOI.Model.Glue;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.RecipeModel
{
    public class GlueMeasureInfo : RecipeModuleBase
    {

        public ObservableCollection<Position> TopGrabPositions { get; set; } = new ObservableCollection<Position>();
        public ObservableCollection<Position> LeftGrabPositions { get; set; } = new ObservableCollection<Position>();
        public ObservableCollection<Position> RightGrabPositions { get; set; } = new ObservableCollection<Position>();

        public GlueTemplateInfo Template { get; set; } = new GlueTemplateInfo();
        public GlueMeasureInfo()
        {
            Name = "Glue";
            DisplayName = "Glue";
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
