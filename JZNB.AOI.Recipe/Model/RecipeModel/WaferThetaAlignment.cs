using Cognex.VisionPro.PMAlign;
using JZNB.AOI.Common;
using JZNB.AOI.Model.VisionHardware;
using JZNB.AOI.Recipe.Model;
using JZNB.AOI.Service.Light;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Xml.Serialization;

namespace JZNB.AOI.Recipe.Model
{
    // 做晶圆角度校正的参数模块
    public class WaferThetaAlignment : RecipeModuleBase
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
        public Position LeftStaPos
        {
            get { return leftStaPos; }
            set { leftStaPos = value; OnPropertyChanged(); }
        }
        private Position leftStaPos = new Position();

        /// <summary>
        /// 左位置模板匹配图像坐标
        /// </summary>
        public Position LeftImgPos
        {
            get { return leftImgPos; }
            set { leftImgPos = value; OnPropertyChanged(); }
        }
        private Position leftImgPos = new Position();

        /// <summary>
        /// 右位置Stage坐标
        /// </summary>
        public Position RightStaPos
        {
            get { return rightStaPos; }
            set { rightStaPos = value; OnPropertyChanged(); }
        }
        private Position rightStaPos = new Position();

        /// <summary>
        /// 右位置模板匹配图像坐标
        /// </summary>
        public Position RightImgPos
        {
            get { return rightImgPos; }
            set { rightImgPos = value; OnPropertyChanged(); }
        }
        private Position rightImgPos = new Position();

        //视觉训练模板文件路径
        public string TemplateFullPath
        {
            get { return templateFullPath; }
            set { templateFullPath = value; OnPropertyChanged(); }
        }
        private string templateFullPath;

/*        /// <summary>
        /// 角度校准模板，对应Key值和模板文件地址
        /// </summary>
        private Dictionary<string,string> _visionTemplate;
        public Dictionary<string,string> VisionTemplate
        {
            get
            {
                return _visionTemplate;
            }
            set
            {
                _visionTemplate = value;
                OnPropertyChanged();
            }
        }*/

        public WaferThetaAlignment()
        {
            Name = "WaferThetaAlignment";
            DisplayName = "Wafer Theta Alignment";
        }



        /// <summary>
        /// 模板匹配工具,如果为空则创建新的
        /// </summary>
        [XmlIgnore]
        //[ParaFile(FileNameWithExten = "AlignAlg.vpp")]
        public CogPMAlignTool AlignTool
        {
            get
            {
                if (null == alignTool) alignTool = new CogPMAlignTool();
                alignTool.RunParams.SaveMatchInfo = true;
                return alignTool;
            }
            set { alignTool = value; OnPropertyChanged(); }
        }
        private CogPMAlignTool alignTool = new CogPMAlignTool
        {
            //    LastRunRecordDiagEnable = CogPMAlignLastRunRecordDiagConstants.InputImageByReference | CogPMAlignLastRunRecordDiagConstants.ResultsMatchFeatures,
            //LastRunRecordEnable=CogPMAlignLastRunRecordConstants.ResultsCoordinateAxes| CogPMAlignLastRunRecordConstants.ResultsMatchRegion
        };



        /// <summary>
        /// 运行角度校准
        /// </summary>
        /// <param name="thetaOffset">如果执行成功，返回偏移角度</param>
        /// <returns>执行是否成功</returns>
        public bool RunThetaAlignment(ref double thetaOffset)
        {
            thetaOffset = 0;
            IsCompleted = true;
            return true;
        }
    }
}
