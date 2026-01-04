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
            DieID = dieID;
            Angle = angle;
            MidPointX = midPointX;
            MidPointY = midPointY;

        }
        public DieShiftResultInfo()
        {

        }
        public int ID { get; set; }
        public int Row { get; set; }
        public int Col { get; set; }
        public int DieID { get; set; }
        public double Angle { get; set; }
        public double MidPointX { get; set; }
        public double MidPointY { get; set; }
        public double StageX { get; set; }
        public double StageY { get; set; }

    }
}
