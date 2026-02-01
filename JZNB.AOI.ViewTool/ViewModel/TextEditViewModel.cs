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
    public partial class TextEditViewModel : ViewModelBase, INavigationService
    {
        [ObservableProperty]
        private string headerStr;

        private string textValue;
        public string TextValue
        {
            get { return textValue; }
            set
            {
                textValue = value;
                OnPropertyChanged();


            }
        }

        public event EventHandler NavigationChanged;

        public void NavigateTo(Dictionary<string, object> parameters = null)
        {
            
        }
    }
}
