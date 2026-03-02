using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Recipe
{
    public class ImageRectangle : INotifyPropertyChanged
    {
        private double _x;
        private double _y;
        private double _width;
        private double _height;
        private string _name;
        private bool _isOnImage = true;

        public double X
        {
            get => _x;
            set
            {
                if (_x != value)
                {
                    _x = value;
                    OnPropertyChanged(nameof(X));
                }
            }
        }

        public double Y
        {
            get => _y;
            set
            {
                if (_y != value)
                {
                    _y = value;
                    OnPropertyChanged(nameof(Y));
                }
            }
        }

        public double Width
        {
            get => _width;
            set
            {
                if (_width != value)
                {
                    _width = value;
                    OnPropertyChanged(nameof(Width));
                }
            }
        }

        public double Height
        {
            get => _height;
            set
            {
                if (_height != value)
                {
                    _height = value;
                    OnPropertyChanged(nameof(Height));
                }
            }
        }

        public string Name
        {
            get => _name;
            set
            {
                if (_name != value)
                {
                    _name = value;
                    OnPropertyChanged(nameof(Name));
                }
            }
        }

        public bool IsOnImage
        {
            get => _isOnImage;
            set
            {
                if (_isOnImage != value)
                {
                    _isOnImage = value;
                    OnPropertyChanged(nameof(IsOnImage));
                }
            }
        }
        public ImageRectangle()
        {

        }

        public ImageRectangle(double x, double y, double width, double height, string name = null)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Name = name ?? $"Rect_{Guid.NewGuid():N}".Substring(0, 8);
        }

        public Point Center => new Point(X , Y );

        public event PropertyChangedEventHandler PropertyChanged;
      
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        public ImageRectangleData GetData()
        {
            return new ImageRectangleData(X,Y,Width,Height,Name,IsOnImage);
        }
        public override string ToString()
        {
            return $"{Name}: [{X:F1}, {Y:F1}, {Width:F1}, {Height:F1}]";
        }
    }

    public class ImageRectangleData
    {
        public ImageRectangleData(double x, double y, double width, double height, string name, bool isOnImage)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Name = name;
            IsOnImage = isOnImage;
        }
        public ImageRectangleData()
        {

        }

        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public string Name{ get; set; }
        public bool IsOnImage { get; set; } = true;
        public ImageRectangle GetRect()
        {
            return new ImageRectangle(X, Y, Width, Height, Name );
        }
    }


}
