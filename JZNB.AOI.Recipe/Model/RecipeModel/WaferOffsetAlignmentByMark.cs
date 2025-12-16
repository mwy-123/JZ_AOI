using Cognex.VisionPro;
using Cognex.VisionPro.PMAlign;
using JZNB.AOI.Common;
using JZNB.AOI.Model;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Xml.Serialization;

namespace JZNB.AOI.Recipe.Model.RecipeModel
{
    public class WaferOffsetAlignmentByMark: RecipeModuleBase
    {
        // 识别到mark点的偏移范围 um
        private double _offsetRange;
        public double OffsetRange
        {
            get { return _offsetRange; }
            set { SetProperty(ref _offsetRange, value); }
        }




   
        public WaferOffsetAlignmentByMark()
        {
            Name = "WaferOffsetAlignmentByMark";
            DisplayName = "Wafer Offset Alignment By Mark";
            InitMarks();
        }

        public override void InitMarks()
        {
            MarkPosition OffsetMark = new MarkPosition();
            Marks.Add("OffsetMark", OffsetMark); 
        }

        public void SetCheckMark(List<MarkPosition> checks)
        {
            foreach (var item in Marks)
            {
                if (item.Key.StartsWith("CheckMark"))
                {
                    Marks.Remove(item.Key);
                }
            }
            int i = 0;
            foreach (var check in checks)
            {
                string key = "CheckMark" + i.ToString();
                AddMark(key, check);
            }

        }

        public List<MarkPosition> GetCheckMarks()
        {
            List<MarkPosition> CheckMarks = new List<MarkPosition>();
            foreach (var mark in Marks)
            {
                if (mark.Key.StartsWith("CheckMark"))
                {
                    CheckMarks.Add(mark.Value);
                }
            }
            return CheckMarks;
        }

    }

}
