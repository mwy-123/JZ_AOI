using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.RecipeModel.Crack;
using JZNB.AOI.Model.RecipeModel.Crack.VMConfig;
using System.IO;

namespace JZNB.AOI.Model.RecipeModel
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

        private HeightMeasureInfo _heightMeasureInfo = new HeightMeasureInfo();
        public HeightMeasureInfo HeightMeasureInfo
        {
            get { return _heightMeasureInfo; }
            set { _heightMeasureInfo = value; }
        }


        private Reposition reposition = new Reposition();
        public Reposition Reposition
        {
            get { return reposition; }
            set { reposition = value; }
        }

        private WaferUnitInfo _waferUnitInfo = new WaferUnitInfo();
        public WaferUnitInfo WaferUnitInfo
        {
            get { return _waferUnitInfo; }
            set { _waferUnitInfo = value; }
        }


        private DieShift _dieShift = new DieShift();
        public DieShift DieShift
        {
            get { return _dieShift; }
            set { _dieShift = value; }
        }
        private WarpageMeasure _WarpageMeasure = new WarpageMeasure();
        public WarpageMeasure WarpageMeasure
        {
            get { return _WarpageMeasure; }
            set { _WarpageMeasure = value; }
        }

        private DieGapOpreation _diegapopreation = new DieGapOpreation();
        public DieGapOpreation DieGapOpreation
        {
            get { return _diegapopreation; }
            set { _diegapopreation = value; }
        }

        private SOHModel _soh = new SOHModel();
        public SOHModel SOH
        {
            get { return _soh; }
            set { _soh = value; }
        }

        private CrackInfo crackInfo = new CrackInfo();

        public CrackInfo CrackInfo
        {
            get { return crackInfo; }
            set { crackInfo = value; }
        }

        private TTVMeasure _TTVMeasure = new TTVMeasure();
        public TTVMeasure TTVMeasure
        {
            get { return _TTVMeasure; }
            set { _TTVMeasure = value; }
        }

        public GlueMeasureInfo  Glue { get; set; }=new GlueMeasureInfo();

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
        public static MeasureRecipe LoadReicipe(string filePath)
        {
            try
            {
                MeasureRecipe recipe = XmlSerializationHelper.DeserializeFromXml<MeasureRecipe>(filePath);
                recipe.RecipeFullPath = filePath;
                return recipe;
            }
            catch (Exception ex)
            {
                throw new Exception($"反序列化XML文件到对象时发生错误: {ex.Message}", ex);
            }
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
                return true;
            }
            catch (Exception ex)
            {
                //throw new Exception($"序列化对象到XML文件时发生错误: {ex.Message}", ex);
                LogService.Instance.Error(ex.ToString(),"RecipeSave");
                return false;
            }
        }
    }
}
