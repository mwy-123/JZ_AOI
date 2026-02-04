using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using CommunityToolkit.Mvvm.Messaging.Messages;
using JZNB.AOI.Common;
using System.Collections.ObjectModel;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.Model.RecipeModel;
using System.IO;

namespace JZNB.AOI.Controls.ViewModels.Recipe
{
    public partial class SelectRecipeTreeViewModel : ViewModelBase
    {
        private const string RecipeDirectoryRootFolderName = "Recipes";
        private string _recipeDirectoryRootPath;

        public event Action<MeasureRecipe> RecipeSelectionChanged;
        //private string _recipeDirectoryRootPath = Path.Combine(AppContext.BaseDirectory, RecipeDirectoryRootFolderName);
        [ObservableProperty]
        private ObservableCollection<RecipeDiretoryTreeItem> _recipeDirectoryTreeItems = new ObservableCollection<RecipeDiretoryTreeItem>();

        [ObservableProperty]
        private RecipeDiretoryTreeItem _treeSelectedItem;

        [ObservableProperty]
        private MeasureRecipe _selectedRecipe = null;


        public SelectRecipeTreeViewModel()
        {
            _recipeDirectoryRootPath = "D:\\AB1Config\\Recipes";
            Init();
        }

        private void Init()
        {
            if (!Directory.Exists(_recipeDirectoryRootPath))
            {
                Directory.CreateDirectory(_recipeDirectoryRootPath);
            }
            else
            {
                LoadRecipeDirectory();

            }
        }


        public void RefreshTreeView()
        {
            Init();
        }
        private void LoadRecipeDirectory()
        {
            RecipeDirectoryTreeItems.Clear();
            //创建指向指定路径的文件夹对象
            var rootDirectoryInfo = new DirectoryInfo(_recipeDirectoryRootPath);
            foreach (var dir in rootDirectoryInfo.GetDirectories())
            {
                var rootTreeItem = new RecipeDiretoryTreeItem(0, dir.Name, dir.Parent.FullName, false, true);
                LoadFiles(dir, rootTreeItem);
                RecipeDirectoryTreeItems.Add(rootTreeItem);
                LoadChildDirectories(dir, rootTreeItem);
            }
        }

        private void LoadChildDirectories(DirectoryInfo parentDirectoryInfo, RecipeDiretoryTreeItem parentTreeItem)
        {
            uint index = 0;
            var subDirectories = parentDirectoryInfo.GetDirectories();
            foreach (var dir in subDirectories)
            {
                var childTreeItem = new RecipeDiretoryTreeItem(index, dir.Name, dir.Parent.FullName, false);
                LoadFiles(dir, childTreeItem);
                childTreeItem.SetParent(parentTreeItem);
                parentTreeItem.Children.Add(childTreeItem);
                LoadChildDirectories(dir, childTreeItem);
                index++;
            }
        }



        private void LoadFiles(DirectoryInfo parentDirectoryInfo, RecipeDiretoryTreeItem parentTreeItem)
        {
            uint index = 0;
            FileInfo[] files = parentDirectoryInfo.GetFiles();
            foreach (var file in files)
            {
                if (file.Extension == ".rcp")
                {
                    var childTreeItem = new RecipeDiretoryTreeItem(index, file.Name, file.DirectoryName, true);
                    childTreeItem.SetParent(parentTreeItem);
                    try
                    {
                        MeasureRecipe recipe = MeasureRecipe.EditLoad(Path.Combine(childTreeItem.Path, childTreeItem.Name));
                        childTreeItem.RecipeModel = recipe;
                    }
                    catch (Exception ex)
                    {
                        LogService.Error($"加载配方文件 {Path.Combine(childTreeItem.Path, childTreeItem.Name)} 失败，异常信息：{ex.Message}", "RecipeModule");
                        continue;
                    }
                    parentTreeItem.Children.Add(childTreeItem);
                    index++;
                }
            }
        }

        /// <summary>
        /// recipe编辑界面选择变化
        /// </summary>
        /// <param name="selectedItem"></param>
        [RelayCommand()]
        private void RecipeDirectorySelectionChanged(RecipeDiretoryTreeItem selectedItem)
        {
            if (selectedItem == null)
            {
                SelectedRecipe = null;
                TreeSelectedItem = null;
                return;
            }
            if (selectedItem.IsRecipeFile)
            {
                SelectedRecipe = selectedItem.RecipeModel;
                RecipeSelectionChanged?.Invoke(SelectedRecipe);
            }
            else
            {
                SelectedRecipe = null;
            }
            TreeSelectedItem = selectedItem;
            // 发送用户登录消息
            WeakReferenceMessenger.Default.Send(new RecipeSelectionChangedMessage(selectedItem));
        }

        public void AddTreeNode(RecipeDiretoryTreeItem chlidItem, RecipeDiretoryTreeItem parentItem)
        {
            if (chlidItem == null || parentItem == null)
            {
                return;
            }
            chlidItem.SetParent(parentItem);
            parentItem.Children.Add(chlidItem);
        }
        public void AddTreeNode(RecipeDiretoryTreeItem chlidItem)
        {
            if (chlidItem == null)
            {
                return;
            }
            _recipeDirectoryTreeItems?.Add(chlidItem);
        }
    }

    // recipe treeView 选择更改消息
    public class RecipeSelectionChangedMessage : ValueChangedMessage<RecipeDiretoryTreeItem>
    {
        public RecipeSelectionChangedMessage(RecipeDiretoryTreeItem recipeNode) : base(recipeNode) { }
    }
}
