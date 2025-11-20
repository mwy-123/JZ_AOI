using JZ.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace JZNB.AOI.Recipe.Model
{
    public class RecipeModel
    {

        private string _recipeName = string.Empty;
        public string RecipeName
        {
            get { return _recipeName; }
            set { _recipeName = value; }
        }
        private string _recipeDescription = string.Empty;
        private DateTime _createDate = DateTime.Now;
        private DateTime _updateDate = DateTime.Now;
        private WaferInfoModel _waferInfo = new WaferInfoModel();
        public WaferInfoModel WaferInfo
        {
            get { return _waferInfo; }
            set { _waferInfo = value; }
        }

        public static RecipeModel RunningLoad(string filePath)
        {
            return LoadReicipe(filePath);
        }

        public static RecipeModel EditLoad(string filePath)
        {
            return LoadReicipe(filePath);
        }
        private static RecipeModel LoadReicipe(string filePath)
        {
            try
            {
                return XmlSerializationHelper.DeserializeFromXml<RecipeModel>(filePath);
            }
            catch (Exception ex)
            {
                throw new Exception($"反序列化XML文件到对象时发生错误: {ex.Message}", ex);
            }

        }

        public static bool SaveRecipe(RecipeModel recipe, string filePath)
        {

            return true;
        }
    }
}
