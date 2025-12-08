using JZ.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Recipe.Model.RecipeModel
{
    public class DieShift: RecipeModuleBase
    {
        private bool _isEnable;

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
        //die的量测点
        private List<Position> _dieMark = new List<Position>();
        public List<Position> DieMark
        { 
            get { return _dieMark; }
            set 
            {
                if (value != _dieMark)
                {
                    _dieMark = value;
                    OnPropertyChanged();
                }
            }
        }
        public List<object> DieTemplate = new List<object>();

        #region 视觉参数
        public string Lenskey { get; set; }

        public string CameraKey {  get; set; }
        #endregion
        //基准点
        private List<Position> _benchmark = new List<Position>();
        public List<Position> Benchmark
        {
            get { return _benchmark; }
            set
            {
                if (value != _benchmark)
                {
                    _benchmark = value;
                    OnPropertyChanged();
                }
            }
        }
        public List<object> BenchTemplate = new List<object>();

        private double _shiftRange;
        public double ShiftRange
        {
            get => _shiftRange;
            set
            {
                SetProperty(ref _shiftRange, value);
                OnPropertyChanged();
            }
        }


        public DieShift()
        {
            Name = "DieShift";
            DisplayName = "Die Shift";
            
        }
    }
}
