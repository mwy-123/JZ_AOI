using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace JZNB.AOI.Recipe.Model
{
    public class Recipe: ObservableObject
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

        public static Recipe RunningLoad(string filePath)
        {
            return LoadReicipe(filePath);
        }

        public static Recipe EditLoad(string filePath)
        {
            return LoadReicipe(filePath);
        }
        private static Recipe LoadReicipe(string filePath)
        {
            try
            {
                return XmlSerializationHelper.DeserializeFromXml<Recipe>(filePath);
            }
            catch (Exception ex)
            {
                throw new Exception($"反序列化XML文件到对象时发生错误: {ex.Message}", ex);
            }

        }

        public static bool SaveRecipe(Recipe recipe, string filePath)
        {

            return true;
        }
    }
}
