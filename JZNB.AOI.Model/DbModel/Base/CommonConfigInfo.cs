using CommunityToolkit.Mvvm.ComponentModel;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel.Base
{
    public class CommonConfigInfo : ObservableObject
    {
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
        public int Id { get; set; }


        private bool efemEnable = false;
        public bool EFEMEnable
        {
            get { return efemEnable; }
            set { SetProperty(ref efemEnable, value); OnPropertyChanged(); }
        }

        private bool redCameraEnable = false;
        public bool RedCameraEnable
        {
            get { return redCameraEnable; }
            set { SetProperty(ref redCameraEnable, value); OnPropertyChanged(); }
        }

        private bool whiteCameraEnable = false;
        public bool WhiteCameraEnable
        {
            get { return whiteCameraEnable; }
            set { SetProperty(ref whiteCameraEnable, value); OnPropertyChanged(); }
        }

        private bool redLightEnable = false;
        public bool RedLightEnable
        {
            get { return redLightEnable; }
            set { SetProperty(ref redLightEnable, value); OnPropertyChanged(); }
        }

        private bool whiteLightEnable = false;
        public bool WhiteLightEnable
        {
            get { return whiteLightEnable; }
            set { SetProperty(ref whiteLightEnable, value); OnPropertyChanged(); }
        }

        private bool acsEnable = false;
        public bool ACSEnable
        {
            get { return acsEnable; }
            set { SetProperty(ref acsEnable, value); OnPropertyChanged(); }
        }

        private bool redSwitcherEnable = false;
        public bool RedSwitcherEnable
        {
            get { return redSwitcherEnable; }
            set { SetProperty(ref redSwitcherEnable, value); OnPropertyChanged(); }
        }

        private bool whiteSwitcherEnable = false;
        public bool WhiteSwitcherEnable
        {
            get { return whiteSwitcherEnable; }
            set { SetProperty(ref whiteSwitcherEnable, value); OnPropertyChanged(); }
        }

        private bool micSensorEnable = false;
        public bool MICSensorEnable
        {
            get { return micSensorEnable; }
            set { SetProperty(ref micSensorEnable, value); OnPropertyChanged(); }
        }

        private bool stilSensorEnable = false;
        public bool STILSensorEnable
        {
            get { return stilSensorEnable; }
            set { SetProperty(ref stilSensorEnable, value); OnPropertyChanged(); }
        }


        private bool english = true;
       
        public bool English
        {
            get { return english; }
            set { SetProperty(ref english, value); OnPropertyChanged(); }
        }


    }
}
