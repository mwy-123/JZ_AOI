using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using JZNB.AOI.Model.RecipeModel;

namespace JZNB.AOI.Model.Recipe
{
    public partial class RecipeDiretoryTreeItem: TreeItemBase
    {
        /// <summary>
        /// 是否是配方文件
        /// </summary>
        [ObservableProperty]
        private bool _isRecipeFile;


        /// <summary>
        /// 文件/文件夹路径
        /// </summary>
        [ObservableProperty]
        private string _path = string.Empty;


        /// <summary>
        /// // 配方模型对象
        /// </summary>
        [ObservableProperty]
        private MeasureRecipe _recipeModel = null;


        /// <summary>
        /// 构造函数1（有父节点）
        /// 使用场景：创建子节点时使用
        /// </summary>
        /// <param name="index">节点索引</param>
        /// <param name="name">节点名称</param>
        /// <param name="path">路径</param>
        /// <param name="parent">父节点</param>
        /// <param name="isRecipeFile">是否是配方文件</param>
        public RecipeDiretoryTreeItem(uint index,string name,string path, RecipeDiretoryTreeItem parent, bool isRecipeFile=false)
        {
            Index = index;
            Name = name;
            DisplayName = name;  // 显示名称
            Path = path;
            IsRecipeFile = isRecipeFile;
            Parent = parent;
            RecipeModel = GetRecipe();  // 如果是配方文件，加载配方
        }


        /// <summary>
        /// 构造函数2（根节点）
        /// </summary>
        /// <param name="index">节点索引</param>
        /// <param name="name">节点名称</param>
        /// <param name="path"></param>
        /// <param name="isRecipeFile">是否是配方文件</param>
        /// <param name="isRoot">是否是根节点</param>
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
            // 如果是配方文件 且 路径不为空
            if (IsRecipeFile && !string.IsNullOrEmpty(Path))
            {
                // 加载并返回配方对象
                return MeasureRecipe.EditLoad(Path);
            }
            return null;
        }
    }
}
