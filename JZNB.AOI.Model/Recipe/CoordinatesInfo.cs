using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Recipe
{
    /// <summary>
    /// 坐标系信息，建立坐标系需要至少两个点(暂定两个点)
    /// </summary>
    public class CoordinatesInfo: ObservableObject
    {
        public string Name { get; set; }
        public CoordinatesType CoordinatesType { get; set; }
        public ReferencePoint _referencePoint1 = new ReferencePoint("Point1");
        public ReferencePoint ReferencePoint1
        {
            get=> _referencePoint1;
            set
            {
                if(value != _referencePoint1)
                {
                    _referencePoint1 = value;
                    OnPropertyChanged();
                }
                
            }
        }

        public ReferencePoint _referencePoint2 = new ReferencePoint("Point2");
        public ReferencePoint ReferencePoint2
        {
            get => _referencePoint2;
            set
            {
                if (value != _referencePoint2)
                {
                    _referencePoint2 = value;
                    OnPropertyChanged();
                }

            }
        }
        public CoordinatesInfo()
        {

        }
        public CoordinatesInfo(string name)
        {
            Name = name;
        }
        public override string ToString()
        {
            return Name;
        }
    }

    /// <summary>
    /// 建立坐标系的一个点，一个点可以是一个Mark 也可以是2个mark的中心
    /// </summary>
    public class ReferencePoint : ObservableObject
    {
        public ReferencePointType _referencePointType
        {
            get=>_referencePointType;
            set
            {
                if(value != _referencePointType)
                {
                    _referencePointType = value;
                    OnPropertyChanged();
                }
            }
        }
        private UnitInfo _unitInfo;
        public UnitInfo UnitInfo
        {
            get => _unitInfo;
            set
            {
                if (value != _unitInfo)
                {
                    _unitInfo = value;
                    OnPropertyChanged();
                }
            }
        }
        public string Name { get; set; }

        private MarkPosition _mark1;
        public MarkPosition Mark1
        {
            get => _mark1;
            set
            {
                if (value != _mark1)
                {
                    _mark1 = value;
                    OnPropertyChanged();
                }
            }
        }

        private MarkPosition _mark2;
        public MarkPosition Mark2
        {
            get => _mark2;
            set
            {
                if (value != _mark2)
                {
                    _mark2 = value;
                    OnPropertyChanged();
                }
            }
        }
        public ReferencePoint()
        {

        }
        public ReferencePoint(string name)
        {
            Name = name;
        }

        public override string ToString()
        {
            return Name;
        }
    }

}
