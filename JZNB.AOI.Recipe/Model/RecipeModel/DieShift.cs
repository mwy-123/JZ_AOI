using CommunityToolkit.Mvvm.ComponentModel;
using Dm.util;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Recipe.Model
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
        
        private bool _isOneDie;
        public bool IsOneDie
        {
            get => _isOneDie;
            set
            {
                SetProperty(ref _isOneDie, value);
            }
        }

        private CaliperType _referenceMarkType;
        public CaliperType ReferenceMarkType
        {
            get => _referenceMarkType;
            set
            {
                SetProperty(ref _referenceMarkType, value);
            }
        }

        private CaliperType _measureMarkType;
        public CaliperType MeasureMarkType
        {
            get => _measureMarkType;
            set
            {
                SetProperty(ref _measureMarkType, value);
            }
        }

        private List<DieInfo> _measureDies;
        public List<DieInfo> MeasureDies
        {
            get => _measureDies;
            set
            {
                SetProperty(ref _measureDies, value);
            }
        }

        private List<UnitInfo> _referenceUnits;
        public List<UnitInfo> ReferenceUnits
        { 
            get => _referenceUnits;
            set
            {
                SetProperty(ref _referenceUnits, value);
            }
        }
        public string MeasureDiesSaveName { get; set; } = "MeasureDies";
        public string ReferenceUnitsSaveName { get; set; } = "ReferenceUnits";
        public DieShift()
        {
            Name = "DieShift";
            DisplayName = "Die Shift";
            InitMarks();
        }

        public override void InitMarks()
        {
            
        }

        public override void SaveMarkTempelates(string documentPath)
        {

        }

        public override void LoadMarkTempelates(string documentPath)
        {

        }

        /*public void SaveMarkTempelates(string dirPath)
        {
            foreach (var die in _measureDies)
            {
                string name = die.LeftTopPosition.TemplatePath;
                var templateName = die.LeftTopPosition?.GetType().GetCustomAttribute<TemplateNameAttribute>().TemplateName+".bmp";
                var path = Path.Combine(dirPath, templateName);

                die.LeftTopPosition.SaveTemplate(path);
            }

            foreach (var unit in _referenceUnits)
            {
                string name = unit.LeftTopPosition.TemplatePath;
                var templateName = unit.LeftTopPosition?.GetType().GetCustomAttribute<TemplateNameAttribute>().TemplateName + ".bmp";
                var path = Path.Combine(dirPath, templateName);

                unit.LeftTopPosition.SaveTemplate(path);
            }
        }

        public void LoadMarkTempelates(string dirPath)
        {
            foreach (var die in _measureDies)
            {
                die.LeftTopPosition.Template = die.LeftTopPosition.GetTemplate();
            }

            foreach (var unit in _referenceUnits)
            {
                unit.LeftTopPosition.Template = unit.LeftTopPosition.GetTemplate();
            }
        }*/
    }
}
