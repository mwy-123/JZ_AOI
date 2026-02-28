using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.VisionCalculate.CaliperInfo
{
    public class FindArgBase
    {
        public string Name { get; set; }

        //图片路径
        [Browsable(false)]
        public string ImagePath { get; set; }

        //模板路径
        public string ModelPath { get; set; }

        //起始角度 
        public double AngleStart { get; set; }

        //结束角度  
        public double AngleExtent { get; set; }

        //最低分数 0 -1
        public double MinScore { get; set; }

        //匹配个数 为0时匹配所有高于得分的结果
        public int NumMatcher { get; set; }

        //金字塔层数 0- 9
        public int NumLevels { get; set; }

        //重合度 0 - 1
        public double MaxOverlop { get; set; }

        public FindArgBase()
        {
            Name = string.Empty;
            ImagePath = string.Empty;
            ModelPath = string.Empty;
            AngleStart = -0.39;
            AngleExtent = 0.79;
            MinScore = 0.5;
            NumMatcher = 1;
            MaxOverlop = 0.5;
            NumLevels = 1;
        }
    }

    public class ShapeModelFindArg : FindArgBase
    {
        //匹配精度模式：'none''interpolation''least_squares''least_squares_high''least_squares_very_high''max_deformation 1-6'
        public string SubPixel { get; set; } = "least_squares";

        //贪婪度 0-1
        public double Greediness { get; set; } = 0.9;

        public ShapeModelFindArg() : base()
        {

        }

        public ShapeModelFindArg Clone()
        {
            ShapeModelFindArg newShapeModel = new ShapeModelFindArg();
            newShapeModel.SubPixel = this.SubPixel;
            newShapeModel.Greediness = this.Greediness;
            newShapeModel.Name = this.Name;
            newShapeModel.ImagePath = this.ImagePath;
            newShapeModel.ModelPath = this.ModelPath;
            newShapeModel.AngleStart = this.AngleStart;
            newShapeModel.AngleExtent = this.AngleExtent;
            newShapeModel.MinScore = this.MinScore;
            newShapeModel.NumMatcher = this.NumMatcher;
            newShapeModel.NumLevels = this.NumLevels;
            newShapeModel.MaxOverlop = this.MaxOverlop;

            return newShapeModel;
        }
    }
    public class NCCModelFindArg : FindArgBase
    {
        //匹配精度模式：true / false
        public string SubPixel { get; set; } = "true";

        public NCCModelFindArg() : base()
        {

        }
    }
    public class LightArg
    {
        public int LightValue { get; set; }
        public double Exposure { get; set; }
    }
    public class VisionArg
    {
        //二值化阈值
        public double Threshold { get; set; }
    }

    public enum HSubPixel
    {
        [Display(Name = "none")]
        none,
        [Display(Name = "interpolation")]
        interpolation,
        [Display(Name = "least_squares")]
        least_squares,
        [Display(Name = "least_squares_high")]
        least_squares_high,
        [Display(Name = "least_squares_very_high")]
        least_squares_very_high,
        [Display(Name = "max_deformation 1")]
        max_deformation1,
        [Display(Name = "max_deformation 2")]
        max_deformation2,
        [Display(Name = "max_deformation 3")]
        max_deformation3,
        [Display(Name = "max_deformation 4")]
        max_deformation4,
        [Display(Name = "max_deformation 5")]
        max_deformation5,
        [Display(Name = "max_deformation 6")]
        max_deformation6
    }
    public static class EnumExtensions
    {
        public static string GetDisplayName(this Enum value)
        {
            var field = value.GetType().GetField(value.ToString());
            var attribute = field?.GetCustomAttribute<DisplayAttribute>();
            return attribute?.Name ?? value.ToString();
        }
    }
}
