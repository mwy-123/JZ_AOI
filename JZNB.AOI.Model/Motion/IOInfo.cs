using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Motion
{
    public partial class IOInfo : ObservableObject
    {
        private string name = "";
        public string Name
        {
            get { return name; }
            set { name = value; }
        }

        private string tag = "";
        public string Tag
        {
            get { return tag; }
            set { tag = value; }
        }

        private int card = 0;
        public int Card
        {
            get { return card; }
            set { card = value; }
        }
        private int bit = 0;
        public int Bit
        {
            get { return bit; }
            set { bit = value; }
        }
        private bool state;
        public bool State
        {
            get { return state; }
            set { state = value; OnPropertyChanged(); }
        }
    }
}
