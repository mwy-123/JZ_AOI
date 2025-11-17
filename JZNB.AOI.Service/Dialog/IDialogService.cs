using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Dialog
{
    public interface IDialogService
    {
        public bool? ShowDialog(string title, string message);
    }
}
