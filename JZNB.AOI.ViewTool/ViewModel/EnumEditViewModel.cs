using CommunityToolkit.Mvvm.ComponentModel;
using Dm.util;
using JZNB.AOI.Common;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.ViewTool.RecipeTool;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.ViewTool.ViewModel
{
    public partial class EnumEditViewModel : ViewModelBase, INavigationService
    {
        [ObservableProperty]
        private string headerStr;
        [ObservableProperty]
        private Type enumType;
        private Enum enumValue;
        public Enum EnumVale
        {
            get=> enumValue;
            set
            {
                enumValue = value;
                OnPropertyChanged();
                nodeItem.NodePropertyInfo.SetValue(nodeItem.ParentObject, enumValue);
                nodeItem.NodeObject = enumValue;
                if(nodeItem.NodePropertyInfo.PropertyType == typeof(ReferencePointType))
                {
                    var unitInfoNodeVisibility = Visibility.Visible;
                    if (enumValue.toString() == ReferencePointType.ReferenceByMark.toString())
                    {
                        unitInfoNodeVisibility = Visibility.Collapsed;
                    }
                    else
                    {
                        unitInfoNodeVisibility = Visibility.Visible;
                    }
                    foreach (CoordTreeItem item in nodeItem.Parent.Children)
                    {
                        if (item.NodePropertyInfo.PropertyType == typeof(UnitInfo))
                        {
                            item.Visibility = unitInfoNodeVisibility;
                        }
                    }
                      
                }
            }
        }

        public event EventHandler NavigationChanged;
        private CoordTreeItem nodeItem;
        public void NavigateTo(Dictionary<string, object> parameters = null)
        {
            nodeItem = parameters.FirstOrDefault().Value as CoordTreeItem;

            Type type = nodeItem.NodePropertyInfo.PropertyType;
            HeaderStr = nodeItem.NodePropertyInfo.Name;
            enumType = type;
            EnumVale = (Enum)nodeItem.NodeObject;
        }
    }
}
