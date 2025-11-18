using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Recipe.Model
{
    public partial class RecipeDiretoryTreeItem: TreeItemBase
    {
        [ObservableProperty]
        private bool _isRecipeFile;

        [ObservableProperty]
        private string _path = string.Empty;

        [ObservableProperty]
        private RecipeModel _recipeModel = null;

        public RecipeDiretoryTreeItem(uint index,string name,string path, bool isRecipeFile=false)
        {
            Index = index;
            Name = name;
            DisplayName = name;
            _path = path;
            IsRecipeFile = isRecipeFile;
            RecipeModel = GetRecipe();
        }

        private RecipeModel GetRecipe()
        {
            if (IsRecipeFile && !string.IsNullOrEmpty(_path))
            {
                //这里添加加载配方文件的逻辑
                return RecipeModel.EditLoad(_path);
            }
            return null;
        }
        

    }
}
