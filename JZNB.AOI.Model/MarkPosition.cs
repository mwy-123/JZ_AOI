using HalconDotNet;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using System.Drawing;
using System.Drawing.Imaging;
using System.Xml.Serialization;


namespace JZNB.AOI.Model
{
    /// <summary>
    /// Mark点位数据
    /// </summary>
    public class MarkPosition: Position
    {
        public MarkPosition(string name)
        {
            Name = name;
        }
        public MarkPosition()
        {

        }
        public bool IsActive { get; set; } = false;
        /// <summary>
        /// 标记点位序号
        /// </summary>
        public int Index { get; set; }
        /// <summary>
        /// 标记点位名称
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 标记点位相机键值
        /// </summary>
        public string CameraKey { get; set; }

        /// <summary>
        /// 镜头Key值
        /// </summary>
        public string LensKey { get; set; }

        /// <summary>
        /// Die所在的Unit行列坐标
        /// </summary>
        public RowColumnPos UnitRowColumn { get; set; }

        public bool IsUseShapeModel {  get; set; } = true;
        public LightArg LightArg { get; set; } = new LightArg();
        public VisionArg VisionArg { get; set; } = new VisionArg();
        public ShapeModelFindArg FindShapeModelArg { get; set;} = new ShapeModelFindArg();
        public NCCModelFindArg FindNCCModelArg { get; set;} = new NCCModelFindArg();
        /// <summary>
        /// Die所在的Die行列坐标
        /// </summary>
        public RowColumnPos DieRowColumn { get; set; }

        /// <summary>
        /// 卡尺检测阈值
        /// </summary>
        public double VisionThreshold { get; set;}

        public CaliperNumber CaliperNumber { get; set; }
        public CaliperSave CaliperInfo { get; set; } = new CaliperSave();

        /// <summary>
        /// 测高位置相对本mark拍照位置偏移量
        /// </summary>
        public Position2D HeightMeasurePos { get; set; } = new Position2D();

        /// <summary>
        /// 模板中心在原图图像中的像素位置
        /// </summary>
        public Position2D TemplatePos { get; set; } = new Position2D();

        public string TemplatePath { get; set; } = "";

        public override string ToString()
        {
            return Name;
        }

    }

    public class RepositionMark: MarkPosition
    {
        private Position2D offsetFromUnitCenter = new Position2D();
        // 新makr位置- Offset = 新unit位置
        public Position2D OffsetFromUnitCenter
        {
            get
            {
                return offsetFromUnitCenter;
            }
            set
            {
                SetProperty(ref offsetFromUnitCenter, value);
            }
        }
        public RepositionMark(string name)
        {
            Name = name;
        }
        public RepositionMark()
        {
        }
        public override string ToString()
        {
            return Name;
        }

    }

}
