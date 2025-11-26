using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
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
                OnPropertyChanged(nameof(RecipeName));
            }
        }
       

        private string _recipeDescription = string.Empty;


        public string RecipeFullPath { get; set; } = string.Empty;
        private DateTime _createDate = DateTime.Now;
        private DateTime _updateDate = DateTime.Now;
        private WaferInfo _waferInfo = new WaferInfo();
        public WaferInfo WaferInfo
        {
            get { return _waferInfo; }
            set { _waferInfo = value; }
        }
        private WaferThetaAlignment _waferThetaAlignment = new WaferThetaAlignment();

        public WaferThetaAlignment WaferThetaAlignment
        {
            get { return _waferThetaAlignment; }
            set { _waferThetaAlignment = value; }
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
            return LoadReicipe(filePath);
        }
        private static MeasureRecipe LoadReicipe(string filePath)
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
                throw new Exception($"序列化对象到XML文件时发生错误: {ex.Message}", ex);
            }
        }
    }
}
