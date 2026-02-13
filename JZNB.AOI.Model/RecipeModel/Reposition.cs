using JZ.AOI.Common;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Documents;
using System.Xml.Serialization;

namespace JZNB.AOI.Model.RecipeModel
{
    public class Reposition : RecipeModuleBase
    {
        private RepositionMark unitMark = new RepositionMark("UnitMark");
        [XmlIgnore]
        public RepositionMark UnitMark
        {
            get
            {
                return unitMark;
            }
            set
            {
                SetProperty(ref unitMark, value);
            }
        }


        public Position2D OffsetMarkFromCenter = new Position2D();
        public Reposition()
        {
            Name = "Reposition";
            DisplayName = "Reposition";
        }

        public override bool Run(MeasureRecipe recipe)
        {
            return true;
        }

        public override bool Cancel()
        {
            return true;
        }
    }
}
