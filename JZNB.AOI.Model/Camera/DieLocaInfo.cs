using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Camera
{
    public class DieLocaInfo : ObservableObject
    {
        public int Index { get; set; }
        public ulong DieCol { get; set; }

        public ulong DirRow { get; set; }

        public ulong UnityCol { get; set; }

        public ulong UnityRow { get; set; }
    }
}
