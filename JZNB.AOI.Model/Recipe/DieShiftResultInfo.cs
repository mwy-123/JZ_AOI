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

        public DieShiftResultInfo()
        {

        }

        public DieShiftResultInfo(DateTime time, int id, int row, int col, int dieNo, 
            string methods, string referencePoint1, string referencePoint2, string measurePoint1, 
            string measurePoint2, bool result, double deltaXBase, double deltaYBase, double deltaRBase,
            double deltaDistanceBase, double deltaXRange, double deltaYRange, double deltaRRange,
            double deltaDistanceRange, double deltaX, double deltaY, double deltaR,
            double deltaDistance, double xOffset, double yOffset, double rOffset, double distanceOffset)
        {
            Time = time;
            ID = id;
            Row = row;
            Col = col;
            DieNo = dieNo;
            Methods = methods;
            ReferencePoint1 = referencePoint1;
            ReferencePoint2 = referencePoint2;
            MeasurePoint1 = measurePoint1;
            MeasurePoint2 = measurePoint2;
            Result = result;
            DeltaXBase = deltaXBase;
            DeltaYBase = deltaYBase;
            DeltaRBase = deltaRBase;
            DeltaDistanceBase = deltaDistanceBase;
            DeltaXRange = deltaXRange;
            DeltaYRange = deltaYRange;
            DeltaRRange = deltaRRange;
            DeltaDistanceRange = deltaDistanceRange;
            DeltaX = deltaX;
            DeltaY = deltaY;
            DeltaR = deltaR;
            DeltaDistance = deltaDistance;
            XOffset = xOffset;
            YOffset = yOffset;
            ROffset = rOffset;
            DistanceOffset = distanceOffset;
        }

        public DateTime Time { get; set; }
        public int ID { get; set; }
        public int Row { get; set; }
        public int Col { get; set; }
        public int DieNo { get; set; }
        public string Methods { get; set; }
        public string ReferencePoint1 { get; set; }
        public string ReferencePoint2 { get; set; }
        public string MeasurePoint1 { get; set; }
        public string MeasurePoint2 { get; set; }
        public bool Result { get; set; }
        public double DeltaXBase { get; set; }
        public double DeltaYBase { get; set; }
        public double DeltaRBase { get; set; }
        public double DeltaDistanceBase { get; set; }
        public double DeltaXRange { get; set; }
        public double DeltaYRange { get; set; }
        public double DeltaRRange { get; set; }
        public double DeltaDistanceRange { get; set; }
        public double DeltaX { get; set; }
        public double DeltaY { get; set; }
        public double DeltaR { get; set; }
        public double DeltaDistance { get; set; }
        public double XOffset { get; set; }
        public double YOffset { get; set; }
        public double ROffset { get; set; }
        public double DistanceOffset { get; set; }

        public double GetXOffset(bool isAbsolute = true)
        {
            if(isAbsolute)
            {
                return Math.Abs(DeltaX - DeltaXBase);
            }
            else
            {
                return DeltaX - DeltaXBase;
            }
        }
        public double GetYOffset(bool isAbsolute = true)
        {
            if(isAbsolute)
                return Math.Abs(DeltaY - DeltaYBase);
            else
                return DeltaY - DeltaYBase;
        }
        public double GetROffset(bool isAbsolute = true)
        {
            if (isAbsolute)
                return Math.Abs(DeltaR - DeltaRBase);
            else
                return DeltaR - DeltaRBase;
        }
        public double GetDistanceOffset(bool isAbsolute = true)
        {
            if (isAbsolute)
                return Math.Abs(DeltaDistance - DeltaDistanceBase);
            else
                return DeltaDistance - DeltaDistanceBase;
        }

        public bool GetResult()
        {
            if(GetXOffset() < DeltaXRange && GetYOffset() < DeltaYRange && GetROffset() < DeltaRRange && GetDistanceOffset() < DeltaDistanceRange)
            {
                return true;
            }
            return false;
        }

    }

    public class DieShiftUnitResultInfo
    {

        public int Row { get; set; }
        public int Column { get; set; }
        public string Discription { get; set; }
        public double XOffset { get; set; }
        public double YOffset { get; set; }
        public double ROffset { get; set; }
        //尚不清楚
        public double DistanceOffset { get; set; }
        public DieShiftUnitResultInfo(int row, int column, string discription, double offsetX, double offsetY, double offsetR, double offsetDistance)
        {
            Row = row;
            Column = column;
            Discription = discription;
            XOffset = offsetX;
            YOffset = offsetY;
            ROffset = offsetR;
            DistanceOffset = offsetDistance;
        }
        public DieShiftUnitResultInfo()
        {

        }

    }

}
