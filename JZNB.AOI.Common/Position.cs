using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZ.AOI.Common
{
    public class Position: ObservableObject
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

        private double _Z;
        public double Z
        {
            get { return _Z; }
            set { SetProperty(ref _Z, value); }
        }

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
