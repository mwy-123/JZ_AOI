using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Model.DbModel.Tower;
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
        /// <summary>
        /// 是否启用EFEM
        /// </summary>
        public bool EFEMEnable
        {
            get { return efemEnable; }
            set { SetProperty(ref efemEnable, value); OnPropertyChanged(); }
        }

        private bool redCameraEnable = false;
        /// <summary>
        /// 是否启用红光相机
        /// </summary>
        public bool RedCameraEnable
        {
            get { return redCameraEnable; }
            set { SetProperty(ref redCameraEnable, value); OnPropertyChanged(); }
        }

        private bool whiteCameraEnable = false;
        /// <summary>
        /// 是否启用白光相机
        /// </summary>
        public bool WhiteCameraEnable
        {
            get { return whiteCameraEnable; }
            set { SetProperty(ref whiteCameraEnable, value); OnPropertyChanged(); }
        }

        private bool redLightEnable = false;
        /// <summary>
        /// 是否启用红光光源
        /// </summary>
        public bool RedLightEnable
        {
            get { return redLightEnable; }
            set { SetProperty(ref redLightEnable, value); OnPropertyChanged(); }
        }

        private bool whiteLightEnable = false;
        /// <summary>
        /// 是否启用白光光源
        /// </summary>
        public bool WhiteLightEnable
        {
            get { return whiteLightEnable; }
            set { SetProperty(ref whiteLightEnable, value); OnPropertyChanged(); }
        }

        private bool acsEnable = false;
        /// <summary>
        /// 是否启用ACS
        /// </summary>
        public bool ACSEnable
        {
            get { return acsEnable; }
            set { SetProperty(ref acsEnable, value); OnPropertyChanged(); }
        }

        private bool redSwitcherEnable = false;
        /// <summary>
        /// 是否启用红光转塔
        /// </summary>
        public bool RedSwitcherEnable
        {
            get { return redSwitcherEnable; }
            set { SetProperty(ref redSwitcherEnable, value); OnPropertyChanged(); }
        }

        private bool whiteSwitcherEnable = false;
        /// <summary>
        /// 是否启用白光转塔
        /// </summary>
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

        private bool checkEFEMIOEnable = false;
        public bool CheckEFEMIOEnable
        {
            get { return checkEFEMIOEnable; }
            set { SetProperty(ref checkEFEMIOEnable, value); OnPropertyChanged(); }
        }

        private bool checkDeviceIOEnable = false;
        public bool CheckDeviceIOEnable
        {
            get { return checkDeviceIOEnable; }
            set { SetProperty(ref checkDeviceIOEnable, value); OnPropertyChanged(); }
        }


        private bool english = true;
       
        public bool English
        {
            get { return english; }
            set { SetProperty(ref english, value); OnPropertyChanged(); }
        }



        private string customer = "Default";

        public string Customer
        {
            get { return customer; }
            set { SetProperty(ref customer, value); OnPropertyChanged(); }
        }

        public CommonConfigInfo Clone()
        {
            return (CommonConfigInfo)this.MemberwiseClone();
        }

    }
}
