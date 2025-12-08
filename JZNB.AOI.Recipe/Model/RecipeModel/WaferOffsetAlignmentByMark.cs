using Cognex.VisionPro;
using Cognex.VisionPro.PMAlign;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Xml.Serialization;

namespace JZNB.AOI.Recipe.Model.RecipeModel
{
    public class WaferOffsetAlignmentByMark: RecipeModuleBase
    {
        // 识别到mark点的偏移范围 px
        private int _offsetRange;

        public string LensKey { get; set; }

        public string CameraKey { get; set; }

        public string TurretKey { get; set; }

        public int LightValue { get; set; }

        public int VisionThreshold { get; set; }

        

        public WaferOffsetAlignmentByMark()
        {
            Name = "WaferOffsetAlignmentByMark";
            DisplayName = "Wafer Offset Alignment By Mark";
        }

    }

}
