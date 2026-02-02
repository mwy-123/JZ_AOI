using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.ViewTool.RecipeTool
{
    public interface INavigationService
    {
        //public void NavigateTo<TViewModel>(Dictionary<string, object> parameters = null)where TViewModel : class;

        public void NavigateTo(Dictionary<string, object> parameters = null);

        //public bool CanGoBack { get; }
       // public bool CanGoForward { get; }

        //public void GoBack();
        //public void GoForward();

        public event EventHandler NavigationChanged;
    }
}
