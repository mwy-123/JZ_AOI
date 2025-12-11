using JZNB.AOI.Common;
using SqlSugar;
using System;

namespace JZNB.AOI.Model.Turret
{
    /// <summary>
    /// 镜头配置
    /// </summary>
    public class LensConfig
    {
        #region 基本信息

        /// <summary>
        /// 镜头ID（数据库主键）
        /// </summary>
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int LensId { get; set; }

        /// <summary>
        /// 是否启用
        /// </summary>
        private bool enable = true;
        public bool Enable
        {
            get { return enable; }
            set { enable = value; }
        }

        /// <summary>
        /// 所属转塔ID（外键）
        /// </summary>
        private int turretId = 0;
        public int TurretId
        {
            get { return turretId; }
            set { turretId = value; }
        }

        /// <summary>
        /// 镜头名称
        /// </summary>
        private string name = "";
        public string Name
        {
            get { return name; }
            set { name = value; }
        }

        /// <summary>
        /// 镜头位置（脉冲位置，用于转塔切换镜头）
        /// </summary>
        private long pos = 0;
        public long Pos
        {
            get { return pos; }
            set { pos = value; }
        }

        /// <summary>
        /// 倍率 (如: 1.0, 2.5, 5.0, 10.0)
        /// </summary>
        private Magnification magnification = Magnification.Lens_2X;
        public Magnification Magnification
        {
            get { return magnification; }
            set { magnification = value; }
        }

        /// <summary>
        /// 是否为基准镜头（偏移量参照基准）
        /// </summary>
        private bool isReference = false;
        public bool IsReference
        {
            get { return isReference; }
            set { isReference = value; }
        }

        #endregion

        #region 镜头偏移量（用于光轴补偿）

        /// <summary>
        /// X方向偏移量 (mm)
        /// <para>相对于基准镜头的X方向机械偏差</para>
        /// </summary>
        private double offsetX = 0.0;
        public double OffsetX
        {
            get { return offsetX; }
            set { offsetX = value; }
        }

        /// <summary>
        /// Y方向偏移量 (mm)
        /// <para>相对于基准镜头的Y方向机械偏差</para>
        /// </summary>
        private double offsetY = 0.0;
        public double OffsetY
        {
            get { return offsetY; }
            set { offsetY = value; }
        }

        /// <summary>
        /// Z方向偏移量/焦距补偿 (mm)
        /// <para>不同倍率镜头的焦距差异补偿</para>
        /// </summary>
        private double offsetZ = 0.0;
        public double OffsetZ
        {
            get { return offsetZ; }
            set { offsetZ = value; }
        }

        /// <summary>
        /// 旋转偏移角度 (度)
        /// <para>镜头安装角度偏差</para>
        /// </summary>
        private double offsetAngle = 0.0;
        public double OffsetAngle
        {
            get { return offsetAngle; }
            set { offsetAngle = value; }
        }

        #endregion

        #region 像素当量（像素坐标与机械坐标转换）

        /// <summary>
        /// X方向像素当量 (mm/pixel)
        /// <para>1个像素对应的实际物理距离</para>
        /// </summary>
        private double pixelSizeX = 0.001;
        public double PixelSizeX
        {
            get { return pixelSizeX; }
            set { pixelSizeX = value; }
        }

        /// <summary>
        /// Y方向像素当量 (mm/pixel)
        /// <para>1个像素对应的实际物理距离</para>
        /// </summary>
        private double pixelSizeY = 0.001;
        public double PixelSizeY
        {
            get { return pixelSizeY; }
            set { pixelSizeY = value; }
        }

        /// <summary>
        /// 像素当量是否已标定
        /// </summary>
        private bool isCalibrated = false;
        public bool IsCalibrated
        {
            get { return isCalibrated; }
            set { isCalibrated = value; }
        }

        #endregion

        #region 视野信息（运行时计算）

        /// <summary>
        /// 视野宽度 (mm) - 根据图像宽度和像素当量计算
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public double FieldOfViewX { get; set; }

        /// <summary>
        /// 视野高度 (mm) - 根据图像高度和像素当量计算
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public double FieldOfViewY { get; set; }

        /// <summary>
        /// 计算视野大小
        /// </summary>
        /// <param name="imageWidth">图像宽度（像素）</param>
        /// <param name="imageHeight">图像高度（像素）</param>
        public void CalculateFieldOfView(long imageWidth, long imageHeight)
        {
            FieldOfViewX = imageWidth * PixelSizeX;
            FieldOfViewY = imageHeight * PixelSizeY;
        }

        #endregion

        #region 坐标转换方法

        /// <summary>
        /// 像素坐标转机械坐标 X
        /// </summary>
        public double PixelToMechanicalX(double pixelX, long imageWidth)
        {
            double centerX = imageWidth / 2.0;
            return (pixelX - centerX) * PixelSizeX + OffsetX;
        }

        /// <summary>
        /// 像素坐标转机械坐标 Y
        /// </summary>
        public double PixelToMechanicalY(double pixelY, long imageHeight)
        {
            double centerY = imageHeight / 2.0;
            return (pixelY - centerY) * PixelSizeY + OffsetY;
        }

        /// <summary>
        /// 机械坐标转像素坐标 X
        /// </summary>
        public double MechanicalToPixelX(double mechX, long imageWidth)
        {
            double centerX = imageWidth / 2.0;
            return (mechX - OffsetX) / PixelSizeX + centerX;
        }

        /// <summary>
        /// 机械坐标转像素坐标 Y
        /// </summary>
        public double MechanicalToPixelY(double mechY, long imageHeight)
        {
            double centerY = imageHeight / 2.0;
            return (mechY - OffsetY) / PixelSizeY + centerY;
        }

        /// <summary>
        /// 像素距离转机械距离 X
        /// </summary>
        public double PixelDistanceToMechanicalX(double pixelDistance)
        {
            return pixelDistance * PixelSizeX;
        }

        /// <summary>
        /// 像素距离转机械距离 Y
        /// </summary>
        public double PixelDistanceToMechanicalY(double pixelDistance)
        {
            return pixelDistance * PixelSizeY;
        }

        /// <summary>
        /// 机械距离转像素距离 X
        /// </summary>
        public double MechanicalDistanceToPixelX(double mechDistance)
        {
            return mechDistance / PixelSizeX;
        }

        /// <summary>
        /// 机械距离转像素距离 Y
        /// </summary>
        public double MechanicalDistanceToPixelY(double mechDistance)
        {
            return mechDistance / PixelSizeY;
        }

        /// <summary>
        /// 克隆配置
        /// </summary>
        public LensConfig Clone()
        {
            return new LensConfig
            {
                LensId = LensId,
                TurretId = TurretId,
                Name = Name,
                Pos = Pos,
                Magnification = Magnification,
                Enable = Enable,
                IsReference = IsReference,
                OffsetX = OffsetX,
                OffsetY = OffsetY,
                OffsetZ = OffsetZ,
                OffsetAngle = OffsetAngle,
                PixelSizeX = PixelSizeX,
                PixelSizeY = PixelSizeY,
                IsCalibrated = IsCalibrated,
            };
        }

        public override string ToString()
        {
            return $"{Name} ({Magnification}X) - 位置:{LensId} - Pos:{Pos}";
        }

        #endregion
    }
}