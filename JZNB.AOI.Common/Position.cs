using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Common
{
    public class RowColumnPos: ObservableObject
    {
        private double _row;
        public double Row 
        {
            get => _row;
            set => SetProperty(ref _row, value);
        }

        private double _column ;
        public double Column
        {
            get => _column;
            set => SetProperty(ref _column, value);
        }

        public RowColumnPos()
        {
        }
        public RowColumnPos(double row, double column)
        {
            Row = row;
            Column = column;
        }
        public override string ToString()
        {
            return $"{Row},{Column}";
        }
    }

    public class RowColumn : ObservableObject
    {
        private int _row;
        public int Row
        {
            get => _row;
            set => SetProperty(ref _row, value);
        }

        private int _column;
        public int Column
        {
            get => _column;
            set => SetProperty(ref _column, value);
        }

        public RowColumn()
        {
        }
        public RowColumn(int row, int column)
        {
            Row = row;
            Column = column;
        }
        public override string ToString()
        {
            return $"{Row},{Column}";
        }
    }

    public class Position2D: ObservableObject
    {
        private double x;
        public double X
        {
            get { return x; }
            set { SetProperty(ref x, value); }
        }
        private double y;
        public double Y
        {
            get { return y; }
            set { SetProperty(ref y, value); }
        }
        public Position2D()
        {
            X = 0;
            Y = 0;
        }
        public Position2D(double x, double y)
        {
            X = x;
            Y = y;
        }

        public virtual Position2D SetOffSetValue2D(Position2D offset,bool isAdd = false)
        {
            var pos = new Position2D(X - offset.X, Y - offset.Y);
            if (isAdd)
            {
                pos = new Position2D(X + offset.X, Y + offset.Y);
            }
            
            return pos;
        }
       
    }

    public class Position3D: Position2D
    {
        private double _Z;
        public double Z
        {
            get { return _Z; }
            set { SetProperty(ref _Z, value); }
        }
        public Position3D()
        {
            X = 0;
            Y = 0;
            Z = 0;
        }
        public Position3D(double x, double y, double z = 0)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public Position3D SetOffsetValue3D(Position3D offset, bool isAdd = false)
        {
            var pos = new Position3D(X - offset.X, Y - offset.Y, Z - offset.Z);
            if (isAdd)
            {
                pos = new Position3D(X + offset.X, Y + offset.Y, Z + offset.Z);
            }
            return pos;
        }
        public Position3D DeepCopy()
        {
            return new Position3D(X, Y, Z);
        }
        public override string ToString()
        {
            return $"{X.ToString("0.00000")},{Y.ToString("0.00000")},{Z.ToString("0.00000")}";
        }
    }

    public class Position: Position3D
    {
        private double _Theta;
        public double Theta
        {
            get { return _Theta; }
            set { SetProperty(ref _Theta, value); }
        }
        public Position()
        {
            X = 0;
            Y = 0;
            Z = 0;
            Theta = 0;
        }
        public Position(double x, double y, double z = 0, double theta = 0)
        {
            X = x;
            Y = y;
            Z = z;
            Theta = theta;
        }
        public Position Clone()
        {
            return (Position)this.MemberwiseClone();
        }

    }

    public class RectSize:ObservableObject
    {
        private double width;
        public double Width
        {
            get { return width; }
            set { SetProperty(ref width, value); OnPropertyChanged(); }
        }
        private double height;
        public double Height
        {
            get { return height; }
            set { SetProperty(ref height, value); OnPropertyChanged(); }
        }
        public RectSize()
        {
            Width = 0;
            Height = 0;
        }
        public RectSize(double width, double height)
        {
            Width = width;
            Height = height;
        }
    }
}
