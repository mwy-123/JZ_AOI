using Dm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Recipe
{

    public class DieShiftResultInfo
    {
        public DieShiftResultInfo(int iD, int row, int col, int dieID, double angle, double midPointX, double midPointY)
        {
            ID = iD;
            Row = row;
            Col = col;
            DieNo = dieID;
            DeltaR = angle;
            DeltaX = midPointX;
            DeltaY = midPointY;

        }
        public DieShiftResultInfo()
        {

        }
        public DateTime Time { get; set; }
        public int ID { get; set; }
        public int Row { get; set; }
        public int Col { get; set; }
        public int DieNo { get; set; }
        public string Methods { get; set;}
        public double DeltaX { get; set; }
        public double DeltaY { get; set; }
        public double DeltaR { get; set; }
        public double StageX { get; set; }
        public double StageY { get; set; }

    }
}
