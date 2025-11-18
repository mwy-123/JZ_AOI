using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.Model;
using JZNB.AOI.Recipe.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Xml.Linq;

namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class RecipeMainUCViewModel : ViewModelBase
    {
        [ObservableProperty]
        private ObservableCollection<RecipeTreeItem> _recipeEditTreeItems  = new ObservableCollection<RecipeTreeItem>();

        [ObservableProperty]
        private RecipeTreeItem _recipeEditSelectedItem;

        public SelectRecipeTreeView SelectRecipeTreeView {  get; set; }

        private RecipeDiretoryTreeItem _selectedRecipeTreeNode;

        [ObservableProperty]
        private UserControl _currentRecipeEditView;
        public RecipeMainUCViewModel()
        {

            Title = "Recipe Main ViewModel";
            Init();
        }
        private void Init()
        {
            WeakReferenceMessenger.Default.Register<RecipeSelectionChangedMessage>(this,(obj, objitem) =>
            {
                _selectedRecipeTreeNode = objitem.Value;
            });
            SelectRecipeTreeView = NavService.Services!.GetRequiredService<SelectRecipeTreeView>();
            RecipeTreeItem recipeTreeItem = new RecipeTreeItem(0,"node1");
            RecipeTreeItem recipeTreeItem1 = new RecipeTreeItem(1,"node2");
            RecipeEditTreeItems.Add(recipeTreeItem);
            RecipeEditTreeItems.Add(recipeTreeItem1);
            RecipeEditSelectedItem = RecipeEditTreeItems.FirstOrDefault();
        }
        // private RelayCommand? submitCommand;
        // public IRelayCommand SubmitCommand => submitCommand ??= new RelayCommand(new Action(Submit), CanSubmit);
        private bool CanSubmit() => true;

        [RelayCommand(CanExecute = nameof(CanSubmit))]
        private void Submit()
        {
           
        }


        /// <summary>
        /// recipe编辑界面选择变化
        /// </summary>
        /// <param name="selectedItem"></param>
        [RelayCommand()]
        private void RecipeEditSelectionChanged(RecipeTreeItem selectedItem)
        {

            

        }


        #region select recipe command

        bool CanAddRecipe() => true;
        [RelayCommand(CanExecute =nameof(CanAddRecipe))]
        private void AddRecipe()
        {
            if(_selectedRecipeTreeNode == null)
            {

            }
        }

        [RelayCommand()]
        private void DeleteRecipe()
        {

        }
        [RelayCommand()]
        private void EditRecipe()
        {

        }

        [RelayCommand()]
        private void CopyRecipe()
        {

        }
        #endregion




    }
}
