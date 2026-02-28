using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Glue
{
    public class GlueTemplateInfo
    {
        public Position TemplatePosition { get; set; } = new Position();

        public bool IsUseShapeModel { get; set; } = true;

        public string TemplatePath { get; set; } = "";
        public string TemplateImagePath { get; set; } = "";
        public string RawImagePath { get; set; } = "";

        public double RowPixel { get; set; }
        public double ColumnPixel { get; set; }

        public double WidthPixel { get; set; }
        public double HeightPixel { get; set; }

        public string Name { get; set; } = "GlueTemplate";
    }
}
