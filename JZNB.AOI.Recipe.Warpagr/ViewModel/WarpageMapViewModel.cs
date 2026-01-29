using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Model;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;
using static Emgu.Util.Platform;
using Point = System.Windows.Point;

namespace JZNB.AOI.Recipe.Warpage.ViewModel
{
    public partial class WarpageMapViewModel : ObservableObject
    {
        #region 属性

        [ObservableProperty]
        private ObservableCollection<UnitInfo>? _itemsSource;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(SelectedUnitBrush))]
        [NotifyPropertyChangedFor(nameof(IsUnitSelected))]
        private UnitInfo? _selectedUnit;

        [ObservableProperty]
        private double _scale = 1.0;

        [ObservableProperty]
        private Point _circleCenter;

        [ObservableProperty]
        private double _circleRadius;

        [ObservableProperty]
        private Point _gridSize;

        [ObservableProperty]
        private int _rows;

        [ObservableProperty]
        private int _cols;

        public bool isCustom;

        // 只读属性
        public SolidColorBrush SelectedUnitBrush => SelectedUnit != null ?
            new SolidColorBrush(Colors.Red) : new SolidColorBrush(Colors.Transparent);

        public bool IsUnitSelected => SelectedUnit != null;

        public List<UnitInfo> unitInfos = new List<UnitInfo>();

        public List<Rectangle> rects = new List<Rectangle>();

        #endregion

        #region 命令


        [RelayCommand]
        private void CellSelected(string cellName)
        {
            if (string.IsNullOrEmpty(cellName) || ItemsSource == null)
                return;

            // 解析单元格名称，格式为 "cell_row_column"
            var parts = cellName.Split('_');
            if (parts.Length != 3 ||
                !int.TryParse(parts[1], out int row) ||
                !int.TryParse(parts[2], out int column))
                return;

            var unit = GetUnitByRowCol(row, column);
            if (unit == null)
                return;

            var existingUnit = unitInfos.FirstOrDefault(u => u.Row == row && u.Column == column);

            if (existingUnit != null)
            {
                // 取消选择
                unitInfos.Remove(existingUnit);
                SelectedUnit = null;
                OnCellSelectionChanged?.Invoke(row, column, false);
            }
            else
            {
                // 选择
                unitInfos.Add(unit);
                SelectedUnit = unit;
                OnCellSelectionChanged?.Invoke(row, column, true);
            }
        }




        public void UpdateCellColor(int row, int column, double value)
        {

            OnCellColorUpdateRequested?.Invoke(row, column, value);
        }


        public void DrawPositionCircle(double centerX, double centerY, double radius, int value)
        {
            OnDrawCircleRequested?.Invoke(centerX, centerY, radius, value);
        }

        public void ClearAll()
        {
            OnClearAll?.Invoke();
        }
        public void UpdataCircleColor(int index, Position2D Pos, double value)
        {
            OnUpdataCirCleColor?.Invoke(index, Pos,  value);
        }
        public void DrawInit()
        {
            OnDrawInit?.Invoke();
        }


        #endregion

        #region 事件（用于View监听）

        public event Action<int, int, bool>? OnCellSelectionChanged;
        public event Action<Point, double>? OnZoomChanged;
        public event Action<int, int, double>? OnCellColorUpdateRequested;
        public event Action<double, double, double, int>? OnDrawCircleRequested;
        public event Action? OnClearAll;
        public event Action<int, int>? GridSizeChanged;
        public event Action<int, Position2D, double>? OnUpdataCirCleColor;
        public event Action? OnDrawInit;

        #endregion

        #region 公共方法

        public UnitInfo? GetUnitByRowCol(int row, int column)
        {
            if (ItemsSource == null)
                return null;

            return ItemsSource.FirstOrDefault(u => u.Row == row && u.Column == column);
        }

        public void InitializeGrid(int rows, int cols)
        {
            Rows = rows;
            Cols = cols;
            Task.Run(() => { OnDrawInit?.Invoke(); });
            //GridSizeChanged?.Invoke(rows, cols);
        }

        public void InitializeCanvas(double width, double height)
        {
            double radius = Math.Min(width, height) / 2;
            CircleCenter = new Point(width / 2, height / 2);
            CircleRadius = radius;
        }

        #endregion
    }
}
