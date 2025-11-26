using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using JZNB.AOI.Common;

namespace JZNB.AOI.Model.VisionHardware
{
    //镜头模型
    public class LensInfo : ObservableObject
    {
        //放大倍数
        private uint _magnification = 2;
        public uint Magnificatoion 
        { 
            get => _magnification;
            set
            {
                SetProperty(ref _magnification, value);
                OnPropertyChanged();
            }
        }


        //镜头名称
        private string _name = "Lens1";
        public string Name
        { 
            get => _name;
            set
            {
                SetProperty(ref _name, value);
                OnPropertyChanged();
            }   
        }

        //镜头名称
        private string _description;

        public string Description
        {
            get => _description;
            set
            {
                SetProperty(ref _description, value);
                OnPropertyChanged();
            }
        }

        //这个镜头相对默认镜头的偏移量
        private Position _lensOffset;

        public Position LensOffset
        {
            get => _lensOffset;
            set
            {
                SetProperty(ref _lensOffset, value);
                OnPropertyChanged();
            }
        }

        //这个镜头在转塔的位置
        private double _turretPosition;
        public double TurretPosition
        {
            get => _turretPosition;
            set
            {
                SetProperty(ref _turretPosition, value);
                OnPropertyChanged();
            }
        }

        public void SetTurretPosition(double turretPosition)
        {
            TurretPosition = turretPosition;
        }

        public LensInfo(string name, uint magnification, string description="" )
        {
            Name = name;
            Magnificatoion = magnification;
            Description = description;
            LensOffset = new Position();
        }

    }
}
