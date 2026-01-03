using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Common
{
    public class RowColumn: ObservableObject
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

        public RowColumn()
        {
        }
        public RowColumn(double row, double column)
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
        private double _X;
        public double X
        {
            get { return _X; }
            set { SetProperty(ref _X, value); }
        }
        private double _Y;
        public double Y
        {
            get { return _Y; }
            set { SetProperty(ref _Y, value); }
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


    }

    public class RectSize:ObservableObject
    {
        private double _Width;
        public double Width
        {
            get { return _Width; }
            set { SetProperty(ref _Width, value); OnPropertyChanged(); }
        }
        private double _Height;
        public double Height
        {
            get { return _Height; }
            set { SetProperty(ref _Height, value); OnPropertyChanged(); }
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
