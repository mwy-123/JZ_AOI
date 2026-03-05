using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Map.HeatMapAndDotMap;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.VisionService;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace JZNB.AOI.Controls.ViewModels.Warpage
{
    public partial class WaferImageViewModel : ViewModelBase
    {
        public string ModuleName { get; set; } = "WarpageMapViewModel";
        /// <summary>
        /// Canvas 项目集合
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<CanvasItemViewModel> canvasItems = new();


        // 测量点专用集合（方便筛选）
        public ObservableCollection<MeasurePointViewModel> MeasurePoints { get; } = new();

        /// <summary>
        /// 图片源
        /// </summary>
        [ObservableProperty]
        public BitmapImage mapImage;

        public string waferMatPath;


        // 缩放
        private double _scale = 1.0;
        public double Scale
        {
            get => _scale;
            set
            {
                _scale = Math.Clamp(value, 0.5, 10.0);
                OnPropertyChanged();
            }
        }
        // Canvas 尺寸
        public double CanvasWidth { get; set; } = 600;
        public double CanvasHeight { get; set; } = 600;


        private bool _isAllowClick;
        /// <summary>
        /// 是否允许点击
        /// </summary>
        public bool IsAllowClick
        {
            get => _isAllowClick;
            set { _isAllowClick = value; OnPropertyChanged(); }
        }

        // 提示信息
        private TooltipViewModel _tooltip = new();
        public TooltipViewModel Tooltip
        {
            get => _tooltip;
            set { _tooltip = value; OnPropertyChanged(); }
        }


        DotMapViewModel? dotMapVM;

        public WaferImageViewModel()
        {
            // 初始化集合
            CanvasItems = new ObservableCollection<CanvasItemViewModel>();
            dotMapVM = NavService.Services!.GetRequiredKeyedService<DotMapViewModel>("Warpage");
        }

        // 鼠标滚轮 - 缩放
        private void OnMouseWheel(MouseWheelEventArgs e)
        {
            if (MapImage == null)
                return;


        }
        public void HandleMouseWheel(int delta, Point position)
        {
            // 处理缩放逻辑
            if (delta > 0)
            {
                Scale *= 1.1;
            }
            else
            {
                Scale *= 0.9;
            }
        }

        /// <summary>
        /// 图片点击 - 添加点
        /// </summary>
        /// <param name="clickPoint"></param>
        [RelayCommand]
        public void OnImageClick(Point clickPoint)
        {
            if (!IsAllowClick) return;

            // 图像坐标转换为像素坐标
            var pixelPoint = GetImagePixel(clickPoint);

            //pixelPoint = new Point(156,2461);
            // 像素坐标转换为机械坐标
            var stagePoint = GetStageCoordinate(pixelPoint);
            stagePoint = new Position2D(stagePoint.X, stagePoint.Y - 64.887);
            // 创建点
            var point = new MeasurePointViewModel
            {
                Index = MeasurePoints.Count,
                Name = $"Point_{MeasurePoints.Count}",
                X = clickPoint.X - 2.5,
                Y = clickPoint.Y - 2.5,
                ImagePoint = clickPoint,
                StagePoint = stagePoint,
                IsMeasured = false,
                ZIndex = 30
            };

            // 添加到集合
            MeasurePoints.Add(point);
            CanvasItems.Add(point);
            dotMapVM!.DrawRandomDot(point.X, point.Y);
        }

        /// <summary>
        /// 点击 - 删除点
        /// </summary>
        /// <param name="point"></param>
        [RelayCommand]
        private void OnPointClick(MeasurePointViewModel point)
        {
            if (!IsAllowClick) return;

            CanvasItems.Remove(point);
            MeasurePoints.Remove(point);
            dotMapVM!.DeleteRandomDot(point.Index);
            // 重新索引
            for (int i = 0; i < MeasurePoints.Count; i++)
            {
                MeasurePoints[i].Index = i;
            }
        }

        /// <summary>
        /// 点鼠标进入 - 显示提示
        /// </summary>
        /// <param name="point"></param>
        //[RelayCommand]
        private void OnPointEnter(MeasurePointViewModel point)
        {
            Tooltip.Content = $"变形值: {point.WarpageValue:F5}";

            double size = 100;
            if (point.X + size > 600)
            {
                Tooltip.X = point.X - size - 10;
            }
            else
                Tooltip.X = point.X + 20;
            Tooltip.Y = point.Y;
            Tooltip.IsVisible = true;
        }

        //// 点鼠标离开 - 隐藏提示
        //[RelayCommand]
        private void OnPointLeave(MeasurePointViewModel point)
        {
            Tooltip.IsVisible = false;
        }

        /// <summary>
        /// 加载地图图片
        /// </summary>
        /// <param name="mapPath"></param>
        public void LoadMapImage(string mapPath)
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(mapPath);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();

                double x = bitmap.PixelWidth;
                double y = bitmap.PixelHeight;

                Point point = new Point(0, 0);

                var stagePoint = GetStageCoordinate(point);
                MapImage = bitmap;
            }
            catch (Exception ex)
            {
                LogService.Warn("加载图片异常" + ex.Message, ModuleName);
            }
        }

        /// <summary>
        /// 清除画布
        /// </summary>
        public void ClearCanvas()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                CanvasItems.Clear();
                MeasurePoints.Clear();
                Tooltip.IsVisible = false;
            });
        }


        /// <summary>
        /// 绘制同心圆
        /// </summary>
        /// <param name="radius"></param>
        public void DrawConcentricCircles(double radius)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                // 绘制新的同心圆
                var circle = new CircleViewModel
                {
                    X = 300 - radius,
                    Y = 300 - radius,
                    Radius = radius,
                    Stroke = Brushes.Gray,
                    StrokeThickness = 1,
                    IsDashed = true,
                    ZIndex = 20
                };
                CanvasItems.Add(circle);
            });
        }

        /// <summary>
        /// 绘制水平线
        /// </summary>
        /// <param name="radius"></param>
        public void DrawLine(double x)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                var line = new LineViewModel
                {
                    X1 = x,
                    Y1 = 0,
                    X2 = x,
                    Y2 = 600,
                    Stroke = Brushes.Red,
                    StrokeThickness = 1,
                    IsDashed = false,
                    ZIndex = 20
                };
                CanvasItems.Add(line);

            });
        }

        // 更新测量点
        public void UpdateMeasurePoints(MeasurePointViewModel point)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                MeasurePoints.Add(point);
                CanvasItems.Add(point);
            });
        }

        // 更新点颜色
        public void UpdatePointColor(int pointIndex, bool isMeasured)
        {
            var point = MeasurePoints.FirstOrDefault(p => p.Index == pointIndex);
            if (point != null)
            {
                point.IsMeasured = isMeasured;
            }
        }

        /// <summary>
        /// 获取像素坐标
        /// </summary>
        /// <param name="controlPoint"></param>
        /// <returns></returns>
        private Point GetImagePixel(Point controlPoint)
        {
            if (MapImage == null)
                return new Point(0, 0);

            // 获取显示区域的尺寸
            double displayWidth = 600;
            double displayHeight = 600;

            // 计算 Uniform 拉伸的比例
            double scaleX = displayWidth / MapImage.PixelWidth;
            double scaleY = displayHeight / MapImage.PixelHeight;
            double scale = Math.Min(scaleX, scaleY); // Uniform 使用较小的比例

            // 计算实际显示尺寸
            double scaledWidth = MapImage.PixelWidth * scale;
            double scaledHeight = MapImage.PixelHeight * scale;

            // 计算居中偏移
            double offsetX = (displayWidth - scaledWidth) / 2;
            double offsetY = (displayHeight - scaledHeight) / 2;

            // 转换为像素坐标
            double pixelX = (controlPoint.X - offsetX) / scale;
            double pixelY = (controlPoint.Y - offsetY) / scale;

            // 限制在图片范围内
            pixelX = Math.Max(0, Math.Min(MapImage.PixelWidth - 1, pixelX));
            pixelY = Math.Max(0, Math.Min(MapImage.PixelHeight - 1, pixelY));

            return new Point(pixelX, pixelY);

        }

        /// <summary>
        /// 获取机械坐标
        /// </summary>
        private Position2D GetStageCoordinate(Point pixelPoint)
        {
            HTuple mat = new HTuple();
            string matPath = waferMatPath;
            if (!File.Exists(matPath))
            {
                LogService.Error($"文件不存在: {matPath}", ModuleName);
            }
            //读取矩阵
            bool res = HalconService.ReadTupele(matPath, out mat);
            if (!res)
            {
                LogService.Error($"Mat读取失败: {matPath}", ModuleName);
            }
            HalconService.TileImgTrans(mat, pixelPoint.Y, pixelPoint.X, out double y, out double x);
            Position2D position = new Position2D(x, y);
            mat.Dispose();
            return position;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
    public abstract class CanvasItemViewModel : ViewModelBase
    {
        public Guid Id { get; } = Guid.NewGuid();

        private double _x;
        public double X
        {
            get => _x;
            set { _x = value; OnPropertyChanged(); }
        }

        private double _y;
        public double Y
        {
            get => _y;
            set { _y = value; OnPropertyChanged(); }
        }

        private int _zIndex;
        public int ZIndex
        {
            get => _zIndex;
            set { _zIndex = value; OnPropertyChanged(); }
        }
    }

    // MeasurePointViewModel.cs - 测量点
    public class MeasurePointViewModel : CanvasItemViewModel
    {
        private int _index;
        public int Index
        {
            get => _index;
            set { _index = value; OnPropertyChanged(); }
        }

        private string _name = string.Empty;
        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); }
        }

        private double _warpageValue;
        public double WarpageValue
        {
            get => _warpageValue;
            set { _warpageValue = value; OnPropertyChanged(); }
        }

        private Point _imagePoint = new Point();
        public Point ImagePoint
        {
            get => _imagePoint;
            set { _imagePoint = value; OnPropertyChanged(); }
        }

        private Position2D _stagePoint = new Position2D();
        public Position2D StagePoint
        {
            get => _stagePoint;
            set { _stagePoint = value; OnPropertyChanged(); }
        }

        private bool _isMeasured;
        public bool IsMeasured
        {
            get => _isMeasured;
            set
            {
                _isMeasured = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(PointColor));
            }
        }

        public SolidColorBrush PointColor => IsMeasured ? Brushes.Green : Brushes.Red;

        private double _angle;
        public double Angle
        {
            get => _angle;
            set { _angle = value; OnPropertyChanged(); }
        }

        private double _radius;
        public double Radius
        {
            get => _radius;
            set { _radius = value; OnPropertyChanged(); }
        }
    }

    // CircleViewModel.cs - 同心圆
    public class CircleViewModel : CanvasItemViewModel
    {
        private double _radius;
        public double Radius
        {
            get => _radius;
            set
            {
                _radius = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Diameter));
            }
        }

        public double Diameter => Radius * 2;

        private SolidColorBrush _stroke = Brushes.Gray;
        public SolidColorBrush Stroke
        {
            get => _stroke;
            set { _stroke = value; OnPropertyChanged(); }
        }

        private double _strokeThickness = 1;
        public double StrokeThickness
        {
            get => _strokeThickness;
            set { _strokeThickness = value; OnPropertyChanged(); }
        }

        private bool _isDashed = true;
        public bool IsDashed
        {
            get => _isDashed;
            set { _isDashed = value; OnPropertyChanged(); }
        }
    }

    // TooltipViewModel.cs - 提示信息
    public class TooltipViewModel : ViewModelBase
    {
        private bool _isVisible;
        public bool IsVisible
        {
            get => _isVisible;
            set { _isVisible = value; OnPropertyChanged(); }
        }

        private double _x;
        public double X
        {
            get => _x;
            set { _x = value; OnPropertyChanged(); }
        }

        private double _y;
        public double Y
        {
            get => _y;
            set { _y = value; OnPropertyChanged(); }
        }

        private string _content = string.Empty;
        public string Content
        {
            get => _content;
            set { _content = value; OnPropertyChanged(); }
        }
    }
    public class LineViewModel : CanvasItemViewModel
    {
        private double _x1;
        public double X1
        {
            get => _x1;
            set { _x1 = value; OnPropertyChanged(); }
        }

        private double _y1;
        public double Y1
        {
            get => _y1;
            set { _y1 = value; OnPropertyChanged(); }
        }

        private double _x2;
        public double X2
        {
            get => _x2;
            set { _x2 = value; OnPropertyChanged(); }
        }

        private double _y2;
        public double Y2
        {
            get => _y2;
            set { _y2 = value; OnPropertyChanged(); }
        }

        private Brush _stroke = Brushes.Gray;
        public Brush Stroke
        {
            get => _stroke;
            set { _stroke = value; OnPropertyChanged(); }
        }

        private double _strokeThickness = 1;
        public double StrokeThickness
        {
            get => _strokeThickness;
            set { _strokeThickness = value; OnPropertyChanged(); }
        }

        private bool _isDashed;
        public bool IsDashed
        {
            get => _isDashed;
            set { _isDashed = value; OnPropertyChanged(); }
        }
    }
}
