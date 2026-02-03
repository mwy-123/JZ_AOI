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
                if (selectedItem != value)
                {
                    selectedItem = value;
                    OnPropertyChanged();
                    //赋值
                    editNode.NodePropertyInfo.SetValue(editNode.ParentObject, selectedItem);
                    editNode.NodeObject = selectedItem;
                }
            }
        }

        [ObservableProperty]
        private string queryText;
        [RelayCommand]
        private void Query()
        {
            ListSource.Clear();
            if (QueryText == "" || QueryText == null)
            {
                //默认排序
                foreach(var item in listValue)
                {
                    ListSource.Add(item);
                }
            }
            else
            {
                // 模糊查询（不区分大小写）并按名称排序
                var result = listValue
                    .Where(item => item.toString().Contains(QueryText, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(item => item.toString())
                    .ToList();
                foreach (var item in result)
                {
                    ListSource.Add(item);
                }
                ;
            }
        }
        private List<object> listValue =new List<object>();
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
                listValue.Add(item);
            }
            if(editNode.NodeObject != null)
            {
                SelectedItem = editNode.NodeObject;
            }

        }
    }
}
