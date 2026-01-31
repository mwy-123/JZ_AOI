using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.RecipeModel
{
    public class TTVMeasure : RecipeModuleBase
    {
        private bool _isEnable;

        /// <summary>
        /// 是否启用 WarpageMeasure 功能
        /// </summary>
        public bool IsEnable
        {
            get => _isEnable;
            set
            {
                if (value != _isEnable)
                {
                    _isEnable = value;
                    OnPropertyChanged();
                }
            }
        }


        public TTVMeasure()
        {
            Name = "TTVMeasure";
            DisplayName = "TTV Measure";
        }
        public override bool Cancel()
        {
            return true;
        }

        public override bool Run(MeasureRecipe recipe)
        {
            return true;
        }
        /// <summary>
        /// 一圈测点的测量值集合（角度位置）
        /// </summary>
        private ObservableCollection<TTVMeasureLoopData> _measureLoopData = new();
        public ObservableCollection<TTVMeasureLoopData> MeasureLoopData
        {
            get { return _measureLoopData; }
            set { _measureLoopData = value; OnPropertyChanged(); }

        }

    }
    public partial class TTVMeasureLoopData : ViewModelBase
    {
        /// <summary>
        /// 环号
        /// </summary>
        private int _index = 0;
        public int Index
        {
            get { return _index; }
            set { _index = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// X轴位置
        /// </summary>
        private double _xAxisPosition = 0.0;
        public double XAxisPosition
        {
            get { return _xAxisPosition; }
            set { _xAxisPosition = value; OnPropertyChanged(); }

        }
        /// <summary>
        /// 角度间隔
        /// </summary>
        private double _angleSpace = 0.0;
        public double AngleSpace
        {
            get { return _angleSpace; }
            set { _angleSpace = value; OnPropertyChanged(); UpdateMeasuringPoints(); }

        }
        /// <summary>
        /// 一圈测点的测量值集合（角度位置）
        /// </summary>
        private ObservableCollection<double> _measurepoints = new();
        public ObservableCollection<double> Measurepoints
        {
            get { return _measurepoints; }
            set { _measurepoints = value; OnPropertyChanged(); }

        }
        private int _measuringPointCount = 0;
        [JsonIgnore]
        public int MeasuringPointCount
        {
            get { return _measuringPointCount; }
            set { _measuringPointCount = value; OnPropertyChanged(); }

        }
        private int _allPointCount = 0;
        [JsonIgnore]
        public int AllPointCount
        {
            get { return _allPointCount; }
            set { _allPointCount = value; OnPropertyChanged(); }

        }
        private void UpdateMeasuringPoints()
        {
            Measurepoints.Clear();
            if (AngleSpace <= 0 || AngleSpace >= 360)
            {
                Measurepoints.Add(0);
                AllPointCount = 1;
                MeasuringPointCount = 1;
                return;
            }
            AllPointCount = (int)(360 / AngleSpace);
            for (int i = 0; i < AllPointCount; i++)
            {
                Measurepoints.Add(i * AngleSpace);
            }
            MeasuringPointCount = Measurepoints.Count;
        }
    }
}
