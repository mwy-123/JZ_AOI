using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Emgu.CV.Dnn;
using JZNB.AOI.Common;
using JZNB.AOI.Model.DbModel.Job;
using JZNB.AOI.Service.DbService;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace JZNB.AOI.Controls.ViewModels.Job
{
    public partial class WaferPresenceViewModel:ViewModelBase
    {
        [ObservableProperty]
        private ObservableCollection<WaferPresence>? wafers;

        [ObservableProperty]
        private ObservableCollection<string>? loadPorts;

        [ObservableProperty]
        private ObservableCollection<string> slots;

        [ObservableProperty]
        private ObservableCollection<string> positions;

        [ObservableProperty]
        private bool result = false;

        public WaferPresenceViewModel()
        {
            var list = JobDBService<WaferPresence>.Instance!.AsQueryable()
                .Where(m => m.Position != eEFEMDevice.LP1.ToString() && m.Position != eEFEMDevice.LP2.ToString()).ToList();
            wafers = new ObservableCollection<WaferPresence>(list);

            var lps = Enum.GetNames(typeof(eLoadPort));
            LoadPorts = new ObservableCollection<string>(lps);

            Slots = new ObservableCollection<string>();
            for (int i = 1;i<=25;i++)
            {
                Slots.Add(i.ToString());
            }

            var devices = Enum.GetNames(typeof(eEFEMDevice));
            Positions = new ObservableCollection<string>(devices);
        }
    }
}
