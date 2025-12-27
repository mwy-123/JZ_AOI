using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Security.AccessControl;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;

namespace JZNB.AOI.Common.Map.Entity
{
    public partial class BinCode : ObservableObject, IEquatable<BinCode>
    {
        [ObservableProperty]
        private int dieType;

        [ObservableProperty]
        private string code = "";

        [ObservableProperty]
        private SolidColorBrush colorBrush= new SolidColorBrush(Colors.White);

        public BinCode()
        {
            
        }
        public BinCode(int dieType,string code,SolidColorBrush brush)
        {
            this.DieType = dieType;
            this.Code = code;
            this.ColorBrush = brush;
        }

        public bool Equals(BinCode? other)
        {
            if (null == other) return false;
            if (ReferenceEquals(this, other)) return true;
            return DieType == other.DieType && Code == other.Code;
        }
    }
}
