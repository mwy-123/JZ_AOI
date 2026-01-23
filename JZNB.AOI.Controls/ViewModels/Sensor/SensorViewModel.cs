using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dm;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Sensor;
using JZNB.AOI.Service.Sensor;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Controls.ViewModels.Sensor
{
    public partial class SensorViewModel : ViewModelBase
    {
        [ObservableProperty]
        public STILSensorInfo _STILData;

        [ObservableProperty]
        public string _TextSTILComm = "连接";

        [ObservableProperty]
        public string _TextSTILAcquisition = "采集";

        [ObservableProperty]
        public string _TextMICComm = "连接";

        [ObservableProperty]
        public string _TextMICAcquisition = "采集";

        IHeightMeasureSensorService sensor;
        public SensorViewModel(IHeightMeasureSensorService sensor)
        {
            this.sensor = sensor;
            TextSTILComm = sensor.IsConnected ? "断开" : "连接";
        }

        #region STIL
        [RelayCommand]
        public void BtnSTILCommunicate()
        {
            if (TextSTILComm == "连接")
            {
                if (!sensor.Connect("192.168.81.150"))
                    return;
                TextSTILComm = "断开";

            }
            else
            {
                sensor.Disconnect();
                TextSTILComm = "连接";
            }


        }

        [RelayCommand]
        public void BtnSTILAcquisition()
        {
            STILData = sensor.StartOneAcquisition();
        }

        #endregion



    }
}
