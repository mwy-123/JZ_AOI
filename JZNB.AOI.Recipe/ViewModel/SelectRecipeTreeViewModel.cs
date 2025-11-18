using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using CommunityToolkit.Mvvm.Messaging.Messages;
using JZ.AOI.Common;
using JZNB.AOI.Common;
using JZNB.AOI.Recipe.Model;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Dynamic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class SelectRecipeTreeViewModel : ViewModelBase
    {
        private const string RecipeDirectoryRootFolderName = "Recipes";
        private string _temporaryRecipeDirectoryRootPath = "D:\\AB1Config\\Recipes";

        private string _recipeDirectoryRootPath = Path.Combine(AppContext.BaseDirectory, RecipeDirectoryRootFolderName);
        [ObservableProperty]
        private ObservableCollection<RecipeDiretoryTreeItem> _recipeDirectoryTreeItems = new ObservableCollection<RecipeDiretoryTreeItem>();

        [ObservableProperty]
        private RecipeDiretoryTreeItem _recipeDirectorySelectedItem;

        public SelectRecipeTreeViewModel()
        {
            Init();
        }

        private void Init()
        {
            if(!Directory.Exists(_temporaryRecipeDirectoryRootPath))
            {
                Directory.CreateDirectory(_temporaryRecipeDirectoryRootPath);
            }
            else
            {
                LoadRecipeDirectory();
                  
            }
        }

        private void LoadRecipeDirectory()
        {
            RecipeDirectoryTreeItems.Clear();
            var rootDirectoryInfo = new DirectoryInfo(_temporaryRecipeDirectoryRootPath);
            foreach (var dir in rootDirectoryInfo.GetDirectories())
            {
                var rootTreeItem = new RecipeDiretoryTreeItem(0, dir.Name, dir.FullName, false);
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
                var childTreeItem = new RecipeDiretoryTreeItem(index,dir.Name, dir.FullName, false);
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
                if(file.Extension == ".rcp")
                {
                    var childTreeItem = new RecipeDiretoryTreeItem(index, file.Name + file.Extension, file.FullName, true);
                    childTreeItem.SetParent(parentTreeItem);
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
            // 发送用户登录消息
            WeakReferenceMessenger.Default.Send(new RecipeSelectionChangedMessage(selectedItem));
        }
        public void AddTreeNode(RecipeDiretoryTreeItem chlidItem, RecipeDiretoryTreeItem parentItem)
        {
            if(chlidItem == null || parentItem == null)
            {
                return;
            }
            chlidItem.SetParent(parentItem);
            parentItem.Children.Add(chlidItem);
        }
        public void AddTreeNode(RecipeDiretoryTreeItem chlidItem)
        {
            if (chlidItem == null )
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
