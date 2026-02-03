using CommunityToolkit.Mvvm.ComponentModel;
using Dm.util;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.ViewTool.RecipeTool;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.ViewTool.ViewModel
{
    public partial class TextEditViewModel : ViewModelBase, INavigationService
    {
        [ObservableProperty]
        private string headerStr;

        private dynamic textValue;
        public dynamic TextValue
        {
            get { return textValue; }
            set
            {
                textValue = value;
                OnPropertyChanged();
                try
                {
                    editNode.NodePropertyInfo.SetValue(editNode.ParentObject, value);
                    editNode.NodeObject = value;
                }
                catch(Exception ex)
                {
                    LogService.Error(ex.Message, "TextEditView");
                }
            }
        }

        public event EventHandler NavigationChanged;
        private CoordTreeItem editNode;
        public void NavigateTo(Dictionary<string, object> parameters = null)
        {
            var param = parameters.FirstOrDefault();
            editNode = param.Value as CoordTreeItem;
            if(editNode != null)
            {
                HeaderStr = editNode.Name;
                var typeInfo = editNode.NodePropertyInfo.PropertyType;
                try
                {
                    if (typeInfo == typeof(string))
                    {
                        TextValue = editNode.NodeObject.ToString();
                    }
                    else if (typeInfo == typeof(int))
                    {
                        TextValue = int.Parse(editNode.NodeObject.ToString());
                    }
                    else if (typeInfo == typeof(double))
                    {
                        TextValue = double.Parse(editNode.NodeObject.ToString());
                    }
                }
                catch (Exception ex)
                {
                    LogService.Error(ex.Message, "TextEditView");
                }
            }
            else
            {
                LogService.Error("参数错误","TextEditView");
            }
            
        }
    }
}
