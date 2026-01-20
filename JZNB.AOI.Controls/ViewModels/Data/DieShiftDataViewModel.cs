using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Recipe;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Controls.ViewModels.Data
{
    public partial class DieShiftDataViewModel:ViewModelBase
    {
        public DieShiftDataViewModel()
        {
            Task.Run(() =>
            {
                for (int i = 0; i < 10; i++)
                {
                    results.Add(new DieShiftResultInfo()
                    {
                        ID = i + 1,
                        XOffset = Math.Round(new Random().NextDouble() * 10, 2),
                        YOffset = Math.Round(new Random().NextDouble() * 10, 2),
                        Methods = "CenterOffsetAndAngle",
                        ReferencePoint1 = "ReferencePoint1",
                        ReferencePoint2 = "ReferencePoint2",
                        MeasurePoint1= "MeasurePoint1",
                        MeasurePoint2= "MeasurePoint2",
                        DistanceOffset = Math.Round(new Random().NextDouble() * 10, 2),

                    });
                }
            });
           
        }

        [ObservableProperty]
        private ObservableCollection<DieShiftResultInfo> results = new();
    }
}
