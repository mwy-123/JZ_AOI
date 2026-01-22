using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Recipe
{
    public class OffsetMarkPosition:MarkPosition
    {
        private bool isCheckMark;
        public bool IsCheckMark
        { 
            get=> isCheckMark;
            set
            {
                SetProperty(ref isCheckMark, value);
            }
        }
        public Position2D StagePosition { get; set; }
        public OffsetMarkPosition(string name,bool isCheckMark)
        {
            this.IsCheckMark = isCheckMark;
            this.Name = name;
        }
        public OffsetMarkPosition()
        {

        }
    }
}
