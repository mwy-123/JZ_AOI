using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.NinePointCali;
using JZNB.AOI.Model.Camera.RotationCenterCali;
using SqlSugar;
using System;

namespace JZNB.AOI.Model.Turret
{
    /// <summary>
    /// 镜头配置
    /// </summary>
    public class LensConfig: ObservableObject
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
        private Magnification magnification = Magnification.Lens_5X;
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
        /// <para>同倍率镜头的焦距差异补偿</para>
        /// </summary>
        private double offsetX = 0.0;
        public double OffsetX
        {
            get { return offsetX; }
            set { offsetX = value; }
        }

        /// <summary>
        /// Y方向偏移量 (mm)
        /// <para>同倍率镜头的焦距差异补偿</para>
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
        [SugarColumn(IsIgnore = true)]
        public RoiItem CurrentItem { get; set; }

        public int PixelSizeCaliID { get; set; }

        public int RotationCenterCaliID { get; set; }

        #region 像素当量（像素坐标与机械坐标转换）
        //NavigateType.OneToOne：表示 “一对一” 关系（一个用户对应一个角色）
        //nameof(RoleId)：指定关联的外键字段为当前类的 RoleId，即通过 UserInfo.RoleId 与 RoleInfo.RoleId 进行关联
        /// <summary>
        /// 九点标定结果
        /// </summary>
        [Navigate(NavigateType.OneToOne, nameof(PixelSizeCaliID))]
        public PixelSizeCaliResult PixelSizeCaliResult { get; set; }

        /// <summary>
        /// 旋转中心标定结果
        /// </summary>
        [Navigate(NavigateType.OneToOne, nameof(RotationCenterCaliID))]
        public RotationCenterCaliResult RotationCenterCaliResult { get; set; }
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
            FieldOfViewX = imageWidth * PixelSizeCaliResult.PixelSizeX;
            FieldOfViewY = imageHeight * PixelSizeCaliResult.PixelSizeY;
        }

        #endregion

        #region 坐标转换方法

        /// <summary>
        /// 像素坐标转机械坐标 X
        /// </summary>
        public double PixelToMechanicalX(double pixelX, long imageWidth)
        {
            double centerX = imageWidth / 2.0;
            return (pixelX - centerX) * PixelSizeCaliResult.PixelSizeX + OffsetX;
        }

        /// <summary>
        /// 像素坐标转机械坐标 Y
        /// </summary>
        public double PixelToMechanicalY(double pixelY, long imageHeight)
        {
            double centerY = imageHeight / 2.0;
            return (pixelY - centerY) * PixelSizeCaliResult.PixelSizeY + OffsetY;
        }

        /// <summary>
        /// 机械坐标转像素坐标 X
        /// </summary>
        public double MechanicalToPixelX(double mechX, long imageWidth)
        {
            double centerX = imageWidth / 2.0;
            return (mechX - OffsetX) / PixelSizeCaliResult.PixelSizeX + centerX;
        }

        /// <summary>
        /// 机械坐标转像素坐标 Y
        /// </summary>
        public double MechanicalToPixelY(double mechY, long imageHeight)
        {
            double centerY = imageHeight / 2.0;
            return (mechY - OffsetY) / PixelSizeCaliResult.PixelSizeY + centerY;
        }

        /// <summary>
        /// 像素距离转机械距离 X
        /// </summary>
        public double PixelDistanceToMechanicalX(double pixelDistance)
        {
            return pixelDistance * PixelSizeCaliResult.PixelSizeX;
        }

        /// <summary>
        /// 像素距离转机械距离 Y
        /// </summary>
        public double PixelDistanceToMechanicalY(double pixelDistance)
        {
            return pixelDistance * PixelSizeCaliResult.PixelSizeY;
        }

        /// <summary>
        /// 机械距离转像素距离 X
        /// </summary>
        public double MechanicalDistanceToPixelX(double mechDistance)
        {
            return mechDistance / PixelSizeCaliResult.PixelSizeX;
        }

        /// <summary>
        /// 机械距离转像素距离 Y
        /// </summary>
        public double MechanicalDistanceToPixelY(double mechDistance)
        {
            return mechDistance / PixelSizeCaliResult.PixelSizeY;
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
                PixelSizeCaliResult = PixelSizeCaliResult,
            };
        }

        public override string ToString()
        {
            return $"{Magnification}";
        }

        #endregion
    }
}