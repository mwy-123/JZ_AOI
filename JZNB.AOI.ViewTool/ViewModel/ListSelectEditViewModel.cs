using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dm.util;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.ViewTool.RecipeTool;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.ViewTool.ViewModel
{
    public partial class ListSelectEditViewModel : ViewModelBase, INavigationService
    {
        [ObservableProperty]
        private string headerStr;

        [ObservableProperty]
        private ObservableCollection<object> listSource = new ObservableCollection<object>();

        private object selectedItem;
        public object SelectedItem
        {
            get { return selectedItem; }
            set
            {
                if(selectedItem != value)
                {
                    selectedItem = value;
                    OnPropertyChanged();
                }
            }
        }

        [ObservableProperty]
        private string queryText;
        [RelayCommand]
        private void Query()
        {


        }

        public event EventHandler NavigationChanged;
        private CoordTreeItem editNode;
        public void NavigateTo(Dictionary<string, object> parameters = null)
        {
            editNode = parameters["NodeParam"] as CoordTreeItem;
            headerStr = editNode.NodePropertyInfo.Name;
            var list = parameters["ListSource"] as IEnumerable; 
            foreach(var item in list)
            {
                ListSource.Add(item);
            }

        }
    }
}
