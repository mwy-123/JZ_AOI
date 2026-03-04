using Dm.util;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Recipe
{
    public class DieShiftArgs
    {
        public DieShiftFunc FuncName { get; set;}
        public bool IsEnable { get; set; }

        //坐标系
        public CoordinatesInfo Coordinates { get; set; } = new CoordinatesInfo();

        public List<Position2D> ReferencePoints { get; set; } = new List<Position2D>();
        public MarkPosition DieMark1 { get; set; } = new MarkPosition();
        public MarkPosition DieMark2 { get; set; } = new MarkPosition();

        //坐标系旋转角度
        public double ReferenceAngle { get; set; } = 0;
        public double XBase { get; set;}
        public double YBase { get; set; }
        public double RBase { get; set; }
        public double DistanceBase { get; set; } 

        public List<MarkPosition> GetAllMarks()
        {
            List<MarkPosition> marks = new List<MarkPosition>();

            if(Coordinates.ReferencePoint1.ReferencePointType == ReferencePointType.ReferenceByDie)
            {
                if (Coordinates.ReferencePoint1.Mark2 != null)
                    marks.Add(Coordinates.ReferencePoint1.Mark2);
            }
            if (Coordinates.ReferencePoint2.ReferencePointType == ReferencePointType.ReferenceByDie)
            {
                if (Coordinates.ReferencePoint2.Mark2 != null)
                    marks.Add(Coordinates.ReferencePoint2.Mark2);
            }
            if (Coordinates.ReferencePoint1.Mark1 != null)
                marks.Add(Coordinates.ReferencePoint1.Mark1);
            if (Coordinates.ReferencePoint2.Mark1 != null)
                marks.Add(Coordinates.ReferencePoint2.Mark1);
            marks.Add(DieMark1);
            marks.Add(DieMark2);
            return marks;
        }

    }
}
