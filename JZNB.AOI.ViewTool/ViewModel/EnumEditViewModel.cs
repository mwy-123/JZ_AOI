using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.ViewTool.RecipeTool;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.ViewTool.ViewModel
{
    public partial class EnumEditViewModel : ViewModelBase, INavigationService
    {
        [ObservableProperty]
        private string headerStr;
        [ObservableProperty]
        private Type enumType;
        private object enumValue;
        public object EnumValue
        {
            get=> enumValue;
            set
            {
                enumValue = value;
                OnPropertyChanged();
            }
        }

        public event EventHandler NavigationChanged;

        public void NavigateTo(Dictionary<string, object> parameters = null)
        {
            
        }
    }
}
