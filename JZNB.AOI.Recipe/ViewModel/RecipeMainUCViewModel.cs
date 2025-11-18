using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Recipe.Model;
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
    internal partial class RecipeMainUCViewModel : ViewModelBase
    {
        [ObservableProperty]
        private ObservableCollection<RecipeTreeItem> _recipeTreeItems  = new ObservableCollection<RecipeTreeItem>();

        [ObservableProperty]
        private RecipeTreeItem _treeSelectedItem;

        [ObservableProperty]
        private UserControl _currentRecipeEditView;
        public RecipeMainUCViewModel()
        {
            Title = "Recipe Main ViewModel";
            Init();
        }
        private void Init()
        {
            //var xml = XElement.Load("C:\\Users\\Administrator\\Desktop\\Recipe\\Recipe.xml");
            //var root = xml.Element("Recipe");
            //var items = root.Elements("Item");
            //foreach (var item in items)
            //{
            //    var itemName = item.Attribute("Name").Value;
            //    var itemType = item.Attribute("Type").Value;
            //    var itemDescription = item.Attribute("Description").Value;
            //    var itemValue = item.Attribute("Value").Value;
            //    var itemValueType = item.Attribute("ValueType").Value;
            //    var itemValueUnit = item.Attribute("ValueUnit").Value;
            //    var itemValueRange = item.Attribute("ValueRange").Value;
            //}
            RecipeTreeItem recipeTreeItem = new RecipeTreeItem(0,"node1");
            RecipeTreeItem recipeTreeItem1 = new RecipeTreeItem(1,"node2");
            RecipeTreeItems.Add(recipeTreeItem);
            RecipeTreeItems.Add(recipeTreeItem1);
            TreeSelectedItem = RecipeTreeItems.FirstOrDefault();

        }
        // private RelayCommand? submitCommand;
        // public IRelayCommand SubmitCommand => submitCommand ??= new RelayCommand(new Action(Submit), CanSubmit);
        private bool CanSubmit() => true;

        [RelayCommand(CanExecute = nameof(CanSubmit))]
        private void Submit()
        {
           
        }

        #region select recipe command


        [RelayCommand()]
        private void AddRecipe()
        {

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


        /// <summary>
        /// recipe编辑界面选择变化
        /// </summary>
        /// <param name="selectedItem"></param>
        [RelayCommand()]
        private void RecipeEditSelectionChanged(RecipeTreeItem selectedItem)
        {

            

        }
    }
}
