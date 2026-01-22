using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Base;
using Microsoft.IdentityModel.Logging;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace JZNB.AOI.Controls.ViewModels.Recipe
{
    /// <summary>
    /// 主界面Recipe ViewModel
    /// </summary>
    public partial class SetModelFindArgViewModel : ViewModelBase
    {
        /// <summary>
        /// 模块名，打印Log用
        /// </summary>
        public string ModuleName { get; set; } = "Recipe";


        /// <summary>
        /// 绑定到UI的配方显示
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<RecipeItem>? recipes;


        /// <summary>
        /// 选择的配方
        /// </summary>
        [ObservableProperty]
        private RecipeItem? selectedRecipe;

        /// <summary>
        /// SelectCommand执行的动作
        /// </summary>
        /// <param name="obj"></param>
        [RelayCommand]
        private void Select(object obj)
        {
            TreeView tree = (TreeView)obj;
            var item = tree!.SelectedItem as RecipeItem;
            if (item != null)
            {
                SelectedRecipe = item;               
            }
        }
        public SetModelFindArgViewModel()
        {
            Recipes = new ObservableCollection<RecipeItem>();
            if (!Directory.Exists(Commons.RecipeDir))
            {
                Directory.CreateDirectory(Commons.RecipeDir);
            }
            PopulateRecipe(Commons.RecipeDir);

        }

        /// <summary>
        /// 遍历Recipe目录获取所有配方目录结构
        /// </summary>
        /// <param name="dir"></param>
        public void PopulateRecipe(string dir)
        {
            if (!Directory.Exists(dir))
            {
                var str = Utils.TryFindResource("CannotFindDirStr", "Can not find directory");
                LogService.Instance.Error($"{str}:{dir}", ModuleName);
                return;
            }

            var dirs = Directory.GetDirectories(dir);
            foreach (var subdir in dirs)
            {

                Recipes!.Add(new RecipeItem()
                {
                    Children = new ObservableCollection<RecipeItem>(),
                    GroupName = subdir,
                    DisplayName = subdir.Substring(subdir.LastIndexOf("\\") + 1),
                    RecipeName = "",
                    IsExpanded = true,
                    IsSelected = false,
                  
                });
                PopulateRecipe(subdir);
            }
            var files = Directory.GetFiles(dir);
            foreach (var filePath in files)
            {
                var rcp = Recipes!.FirstOrDefault(m => m.GroupName == dir);
                if (rcp == null)
                {
                    Recipes!.Add(new RecipeItem()
                    {
                        Children = new ObservableCollection<RecipeItem>(),
                        GroupName = filePath.Substring(0, filePath.LastIndexOf("\\")),
                        RecipeName = Path.GetFileName(filePath),
                        DisplayName = Path.GetFileName(filePath),
                        IsExpanded = false,
                        IsSelected = false,
                    });
                }
                else
                {
                    rcp?.Children?.Add(new RecipeItem()
                    {
                        Children = new ObservableCollection<RecipeItem>(),
                        GroupName = filePath.Substring(0, filePath.LastIndexOf("\\")),
                        RecipeName = Path.GetFileName(filePath),
                        DisplayName = Path.GetFileName(filePath),
                        IsExpanded = false,
                        IsSelected = false
                    });
                }



            }
        }
    }
}
