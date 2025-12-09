using JZ.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Recipe.Model
{
    public class WaferThetaAlignmentByMark : RecipeModuleBase
    {
        #region 光源视觉参数
        //转塔对象的Key值，通过key从容器获取
        private string _turret;
        public string Turret
        {
            get
            {
                return _turret;
            }
            set
            {
                _turret = value;
                OnPropertyChanged();
            }
        }

        //光源对象的Key值，通过key从容器获取
        private string _lightKey;
        public string LightKey
        {
            get
            {
                return _lightKey;
            }
            set
            {
                _lightKey = value;
                OnPropertyChanged();
            }
        }

        //拍照时光源亮度
        private int _lightValue;
        public int LightValue
        {
            get
            {
                return _lightValue;
            }
            set
            {
                _lightValue = value;
                OnPropertyChanged();
            }
        }

        //做校准时的镜头对象Key值，通过key从容器获取
        private string _selectLensKey;
        public string SelectLensKey
        {
            get
            {
                return _selectLensKey;
            }
            set
            {
                _selectLensKey = value;
                OnPropertyChanged();
            }
        }

        //拍照镜头对象Key值，通过key从容器获取
        private string _cameraKey;
        public string CameraKey
        {
            get
            {
                return _cameraKey;
            }
            set
            {
                _cameraKey = value;
                OnPropertyChanged();
            }
        }

        // 图像阈值
        private int _visionThreshold = 50;

        public int VisionThreshold
        {
            get
            {
                return _visionThreshold;
            }
            set
            {
                _visionThreshold = value;
                OnPropertyChanged();
            }
        }

        #endregion
        /// <summary>
        /// 左位置Stage坐标
        /// </summary>
        public Position LeftPosition
        {
            get { return _leftPosition; }
            set { _leftPosition = value; OnPropertyChanged(); }
        }
        private Position _leftPosition = new Position();

        /// <summary>
        /// 左位置模板匹配图像坐标
        /// </summary>
        public Position2D LeftImgPos
        {
            get { return _leftImgPos; }
            set { SetProperty(ref _leftImgPos, value); }
        }
        private Position2D _leftImgPos = new Position();

        /// <summary>
        /// 右位置Stage坐标
        /// </summary>
        public Position RightPosition
        {
            get { return _rightPosition; }
            set { SetProperty(ref _rightPosition, value); }
        }
        private Position _rightPosition = new Position();

        /// <summary>
        /// 右位置模板匹配图像坐标
        /// </summary>
        public Position2D RightImgPos
        {
            get { return _rightImgPos; }
            set { SetProperty(ref _rightImgPos, value);}
        }
        private Position2D _rightImgPos = new Position();

        //视觉训练模板文件路径
        public string LeftTemplateFullPath
        {
            get { return _leftTemplateFullPath; }
            set { SetProperty(ref _leftTemplateFullPath, value);}
        }
        private string _leftTemplateFullPath;

        public WaferThetaAlignmentByMark()
        {
            Name = "WaferThetaAlignmentByMark";
            DisplayName = "Wafer theta alignment by mark";
        }
    }
}
