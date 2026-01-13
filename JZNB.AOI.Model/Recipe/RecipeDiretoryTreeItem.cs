using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using JZNB.AOI.Model.RecipeModel;

namespace JZNB.AOI.Model.Recipe
{
    public partial class RecipeDiretoryTreeItem: TreeItemBase
    {
        [ObservableProperty]
        private bool _isRecipeFile;

        [ObservableProperty]
        private string _path = string.Empty;

        [ObservableProperty]
        private MeasureRecipe _recipeModel = null;

        public RecipeDiretoryTreeItem(uint index,string name,string path, RecipeDiretoryTreeItem parent, bool isRecipeFile=false)
        {
            Index = index;
            Name = name;
            DisplayName = name;
            Path = path;
            IsRecipeFile = isRecipeFile;
            Parent = parent;
            RecipeModel = GetRecipe();
        }
        public RecipeDiretoryTreeItem(uint index, string name, string path, bool isRecipeFile = false, bool isRoot = false)
        {
            Index = index;
            Name = name;
            DisplayName = name;
            Path = path;
            IsRecipeFile = isRecipeFile;
            IsRoot = isRoot;
        }
        private MeasureRecipe GetRecipe()
        {
            if (IsRecipeFile && !string.IsNullOrEmpty(Path))
            {
                //这里添加加载配方文件的逻辑
                return MeasureRecipe.EditLoad(Path);
            }
            return null;
        }
    }
}
