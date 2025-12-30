using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using JZNB.AOI.Common;
using JZNB.AOI.Recipe.Model.RecipeModel;
using System.IO;

namespace JZNB.AOI.Recipe.Model
{
    public class MeasureRecipe: ObservableObject
    {

        private string _recipeName = string.Empty;

        public string RecipeName
        {
            get { return _recipeName; }
            set 
            {
                SetProperty(ref _recipeName, value);
                RecipeAttachmentPath = Path.Combine("D:\\AB1Config\\RecipeAttachment", RecipeName);
            }
        }
       

        private string _recipeDescription = string.Empty;


        public string RecipeFullPath { get; set; } = string.Empty;
        public string RecipeAttachmentPath { get; set; }
        public string RecipeRunningDirPath { get; set; } = "D:\\AB1Config\\RunningTimes";
        private DateTime _createDate = DateTime.Now;
        private DateTime _updateDate = DateTime.Now;


        private WaferInfo _waferInfo = new WaferInfo();

        public WaferInfo WaferInfo
        {
            get { return _waferInfo; }
            set { _waferInfo = value; }
        }

        /*private WaferCenter _waferCenter = new WaferCenter();
        public WaferCenter WaferCenter
        {
            get { return _waferCenter; }
            set { _waferCenter = value; }
        }*/
        public WaferThetaAlignmentByMark WaferThetaAlignmentByMark
        {
            get { return _waferThetaAlignmentByMark; }
            set { _waferThetaAlignmentByMark = value; }
        }
        private WaferThetaAlignmentByMark _waferThetaAlignmentByMark = new WaferThetaAlignmentByMark();

        public WaferOffsetAlignmentByMark WaferOffsetAlignmentByMark
        {
            get { return _waferOffsetAlignmentByMark; }
            set { _waferOffsetAlignmentByMark = value; }
        }
        private WaferOffsetAlignmentByMark _waferOffsetAlignmentByMark = new WaferOffsetAlignmentByMark();

        private WaferMapInfo _waferMapInfo = new WaferMapInfo();
        public WaferMapInfo WaferMapInfo
        {
            get { return _waferMapInfo; }
            set { _waferMapInfo = value; }
        }

        private DieShift _dieShift = new DieShift();
        public DieShift DieShift
        {
            get { return _dieShift; }
            set { _dieShift = value; }
        }

        public static MeasureRecipe RunningLoad(string filePath)
        {
            return LoadReicipe(filePath);
        }

        public static MeasureRecipe EditLoad(string filePath)
        {
            if(!File.Exists(filePath))
            {
                Logging.LogService.Instance.Error("Recipe file not exists");
                return null;
            }
            try
            {
                var recipe = LoadReicipe(filePath);
               // recipe.LoadMarkTempelate();
                return recipe;
            }
            catch (Exception ex)
            {
                Logging.LogService.Instance.Error($"反序列化XML文件到对象时发生错误: {ex.Message}","LoadRecipe");
                return null;
            }
            
        }
        public static double HeightBaseValue = 1862.5;
        public static Position3D White10X = new Position3D(42.6015,237.9857,-33.184);
        public static Position3D Red10X = new Position3D(42.1074,108.7807,-33.1157);
        public static Position3D HeightMeasurePos = new Position3D(42.6015,173.2717, -33.184);
        public static double HeightMeasureZPos = -33.184;

        public static Position3D GetOffsetBetweenWhite10XHeightMeasure()
        {
            var res = new Position3D();
            //42.6015,237.9857,-33.1797 - 42.6015,173.2717,-33.1247 = 0 , 64.714, -0.055
            //5x - 10x
            res.X = White10X.X - HeightMeasurePos.X;
            res.Y = White10X.Y - HeightMeasurePos.Y;
            res.Z = White10X.Z - HeightMeasurePos.Z;
            return res;
        }
        public static Position3D GetLensOffset10X()
        {
            /* 184.82
             * 242.346
             * -33.08
            
              184.82
              242.242
              -33.156*/
            var res = new Position3D();

            //2x - 10x
            res.X = 184.82 - 184.82; 
            res.Y = 242.346 - 242.242;
            res.Z = -33.180;
            return res;
        }
        public double GetHeightMeasureZPos()
        {
            return -33.1247;
        }
        private static MeasureRecipe LoadReicipe(string filePath)
        {
            try
            {
                MeasureRecipe recipe = XmlSerializationHelper.DeserializeFromXml<MeasureRecipe>(filePath);
              //  recipe.LoadMarkTempelate();
                recipe.RecipeFullPath = filePath;
                return recipe;
            }
            catch (Exception ex)
            {
                throw new Exception($"反序列化XML文件到对象时发生错误: {ex.Message}", ex);
            }
        }

        private void SaveMarkTemplate()
        {
            WaferThetaAlignmentByMark.SaveMarkTempelates(RecipeAttachmentPath);
            WaferOffsetAlignmentByMark.SaveMarkTempelates(RecipeAttachmentPath);
            WaferMapInfo.SaveMarkTempelates(RecipeAttachmentPath);
            DieShift.SaveMarkTempelates(RecipeAttachmentPath);
        }
        private void LoadMarkTempelate()
        {
            WaferThetaAlignmentByMark.LoadMarkTempelates (RecipeAttachmentPath);
            WaferOffsetAlignmentByMark.LoadMarkTempelates(RecipeAttachmentPath);
            WaferMapInfo.LoadMarkTempelates(RecipeAttachmentPath);
            DieShift.LoadMarkTempelates(RecipeAttachmentPath);
        }
        public bool SaveRecipe()
        {
            if(RecipeFullPath == string.Empty)
            {
                return false;
            }
            try
            {
            
                XmlSerializationHelper.SerializeToXml<MeasureRecipe>(this, RecipeFullPath);
                //保存各个mark点模板
                SaveMarkTemplate();
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception($"序列化对象到XML文件时发生错误: {ex.Message}", ex);
            }
        }
    }
}
