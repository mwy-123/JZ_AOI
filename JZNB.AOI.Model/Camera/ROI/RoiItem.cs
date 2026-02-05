using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using OpenCvSharp;
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Media;
using System.Xml.Serialization;
using Newtonsoft.Json;
using System.IO;

namespace JZNB.AOI.Model.Camera.ROI
{
    /// <summary>
    /// ROI项目 - 支持可见性控制
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public partial class RoiItem : ObservableObject, IDisposable
    {
        #region 基本属性

        private int roindex;

        /// <summary>
        /// ROI序号
        /// </summary>
        [JsonProperty]
        public int RoiIndex
        {
            get { return roindex; }
            set { roindex = value; OnPropertyChanged(); }
        }


        private string roiName = "";
        /// <summary>
        /// ROI名称
        /// </summary>
        [JsonProperty]
        public string RoiName
        {
            get { return roiName; }
            set { roiName = value; OnPropertyChanged(); }
        }


        /// <summary>
        /// ROI类型
        /// </summary>
        [JsonProperty]
        public RoiType RoiType { get; set; } = RoiType.None;

        /// <summary>
        /// 显示颜色（Halcon颜色名称）
        /// </summary>
        [JsonProperty]
        public string DrawColor { get; set; } = "green";

        /// <summary>
        /// 是否可见
        /// </summary>
        [JsonProperty]
        public bool IsVisible { get; set; } = true;

        [JsonProperty]
        public bool IsSelected { get; set; } = false;

        /// <summary>
        /// 线宽
        /// </summary>
        [JsonProperty]
        public int LineWidth { get; set; } = 2;

        /// <summary>
        /// 备注
        /// </summary>
        [JsonProperty]
        public string Description = string.Empty;

        #endregion

        #region Halcon区域对象

        /// <summary>
        /// Halcon Region对象
        /// </summary>
        [XmlIgnore]
        public HObject Region = new HObject();

        [XmlIgnore]
        public DrawArrowInfo DrawArrowInfo { get; set; } = new DrawArrowInfo();

        /// <summary>
        /// 绘制的halcon对象
        /// </summary>
        
        [XmlIgnore]
        public HDrawingObject DrawingObject;


        /// <summary>
        /// 箭头轮廓对象 (用于显示)
        /// </summary>
        [XmlIgnore]
        public HObject ArrowContour = new HObject();

        #endregion

        #region 矩形参数 (Rectangle)
        [JsonProperty]
        public int X { get; set; }
        [JsonProperty]
        public int Y { get; set; }
        [JsonProperty]
        public int Width { get; set; }
        [JsonProperty]
        public int Height { get; set; }

        public int Row1 => Y;              // 左上角 行坐标
        public int Col1 => X;              // 左上角 列坐标
        public int Row2 => Y + Height;     // 右下角 行坐标
        public int Col2 => X + Width;      // 右下角 列坐标
        #endregion

        #region 旋转矩形/圆/椭圆参数

        /// <summary>
        /// 中心点行坐标
        /// </summary>
        [JsonProperty]
        public double Row { get; set; }

        /// <summary>
        /// 中心点列坐标
        /// </summary>
        [JsonProperty]
        public double Col { get; set; }

        /// <summary>
        /// 旋转角度（弧度）
        /// </summary>
        [JsonProperty]
        public double Phi { get; set; }

        /// <summary>
        /// 旋转矩形半长1
        /// </summary>
        [JsonProperty]
        public double Length1 { get; set; }

        /// <summary>
        /// 旋转矩形半长2
        /// </summary>
        [JsonProperty]
        public double Length2 { get; set; }

        /// <summary>
        /// 圆形半径
        /// </summary>
        [JsonProperty]
        public double Radius { get; set; }

        /// <summary>
        /// 椭圆半径1
        /// </summary>
        [JsonProperty]
        public double Radius1 { get; set; }

        /// <summary>
        /// 椭圆半径2
        /// </summary>
        [JsonProperty]
        public double Radius2 { get; set; }

        #endregion


        #region 计算属性

        /// <summary>
        /// 获取ROI中心点行坐标
        /// </summary>
        public double CenterRow
        {
            get
            {
                switch (RoiType)
                {
                    case RoiType.Rectangle:
                        return Y + Height / 2;
                    case RoiType.RotatedRectangle:
                    case RoiType.Circle:
                    case RoiType.Ellipse:
                        return Row;
                    default:
                        return 0;
                }
            }
        }

        /// <summary>
        /// 获取ROI中心点列坐标
        /// </summary>
        public double CenterCol
        {
            get
            {
                switch (RoiType)
                {
                    case RoiType.Rectangle:
                        return X + Width / 2;
                    case RoiType.RotatedRectangle:
                    case RoiType.Circle:
                    case RoiType.Ellipse:
                        return Col;
                    default:
                        return 0;
                }
            }
        }

        /// <summary>
        /// 获取矩形的主轴(长边)
        /// </summary>
        /// <returns></returns>
        public double GetLength1()
        {
            switch (RoiType)
            {
                case RoiType.Rectangle:
                    return Width / 2.0;
                case RoiType.RotatedRectangle:
                    return Length1;
                default:
                    return 0;
            }
        }

        /// <summary>
        /// 获取矩形的副轴(短边)
        /// </summary>
        /// <returns></returns>
        public double GetLength2()
        {
            switch (RoiType)
            {
                case RoiType.Rectangle:
                    return Height / 2.0;
                case RoiType.RotatedRectangle:
                    return Length2;
                default:
                    return 0;
            }
        }


        /// <summary>
        /// 获取ROI的弧度值
        /// </summary>
        /// <returns></returns>
        public double GetPhi()
        {
            HTuple phi = new HTuple();
            try
            {
                switch (RoiType)
                {
                    case RoiType.None:
                        return double.NaN;
                    case RoiType.Rectangle:
                        phi = 0;
                        return phi;
                    case RoiType.RotatedRectangle:
                        return Phi;
                    case RoiType.Circle:
                    case RoiType.Ellipse:
                        return Phi;
                    default:
                        return double.NaN;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error("ex");
                return double.NaN;
            }
            finally
            {
                phi.Dispose();
            }
        }

        #endregion


        #region 绘制ROI
        public void CreateDrawingObject()
        {
            DrawingObject = new HDrawingObject();
            switch (RoiType)
            {
                case RoiType.Rectangle:
                    DrawingObject.CreateDrawingObjectRectangle1(Row1, Col1, Row2, Col2);
                    break;
                case RoiType.RotatedRectangle:
                    DrawingObject.CreateDrawingObjectRectangle2(Row, Col, Phi, Length1, Length2);
                    GetArrowParam();
                    GenArrowContour_xld(out ArrowContour, DrawArrowInfo);
                    break;
                case RoiType.Circle:
                    DrawingObject.CreateDrawingObjectCircle(Row, Col, Radius);
                    break;
                case RoiType.Ellipse:
                    DrawingObject.CreateDrawingObjectEllipse(Row, Col, Phi, Radius1, Radius2);
                    GetArrowParam();
                    GenArrowContour_xld(out ArrowContour, DrawArrowInfo);
                    break;
                default:
                    return;
            }
        }


        public DrawArrowInfo GetArrowParam()
        {
            switch (RoiType)
            {
                case RoiType.Rectangle:
                    double row = (Row1 + Row2) / 2.0; ;
                    double col = (Col1 + Col2) / 2.0;
                    double phi = 0;
                    double length2 = Math.Abs(Row2 - Row1); ;


                    double arrowAngle = phi + Math.PI;
                    double arrowLength = length2 * 0.95;
                    DrawArrowInfo.HeadLength = arrowLength * 0.15;
                    DrawArrowInfo.HeadWidth = arrowLength * 0.1;

                    DrawArrowInfo.StartRow = row - arrowLength * 0.5 * Math.Cos(arrowAngle);
                    DrawArrowInfo.StartCol = col - arrowLength * 0.5 * Math.Sin(arrowAngle);
                    DrawArrowInfo.EndRow = row + arrowLength * 0.5 * Math.Cos(arrowAngle);
                    DrawArrowInfo.EndCol = col + arrowLength * 0.5 * Math.Sin(arrowAngle);

                    return DrawArrowInfo;
                case RoiType.RotatedRectangle:
                    // 使用旋转矩形的旋转角度 Phi
                    arrowAngle = Phi + Math.PI;

                    // 箭头长度基于 Length1（主轴方向的半长度）
                    // Length1 是半长度，乘以 2 得到完整长度，再乘以 0.95
                    arrowLength = Length2 * 2 * 0.95;

                    DrawArrowInfo.HeadLength = arrowLength * 0.15;
                    DrawArrowInfo.HeadWidth = arrowLength * 0.1;

                    // 计算箭头的起点和终点
                    DrawArrowInfo.StartRow = Row - arrowLength * 0.5 * Math.Cos(arrowAngle);
                    DrawArrowInfo.StartCol = Col - arrowLength * 0.5 * Math.Sin(arrowAngle);
                    DrawArrowInfo.EndRow = Row + arrowLength * 0.5 * Math.Cos(arrowAngle);
                    DrawArrowInfo.EndCol = Col + arrowLength * 0.5 * Math.Sin(arrowAngle);
                    return DrawArrowInfo;
                case RoiType.Circle:
                    return DrawArrowInfo;
                case RoiType.Ellipse:
                    return DrawArrowInfo;
                default:
                    return DrawArrowInfo;
            }
        }

        public void GenerateParameter(bool isGenRegion = true)
        {
            try
            {
                switch (RoiType)
                {
                    case RoiType.Rectangle:
                        HTuple Row1 = DrawingObject.GetDrawingObjectParams("row1");
                        HTuple Col1 = DrawingObject.GetDrawingObjectParams("column1");
                        HTuple Row2 = DrawingObject.GetDrawingObjectParams("row2");
                        HTuple Col2 = DrawingObject.GetDrawingObjectParams("column2");
                        if (isGenRegion) HOperatorSet.GenRectangle1(out Region, Row1, Col1, Row2, Col2);

                        // 转换为 X, Y, Width, Height
                        X = (int)Col1.D;                    // X = 列坐标
                        Y = (int)Row1.D;                    // Y = 行坐标
                        Width = (int)(Col2.D - Col1.D);     // 宽度 = 右列 - 左列
                        Height = (int)(Row2.D - Row1.D);    // 高度 = 下行 - 上行
                        break;
                    case RoiType.RotatedRectangle:
                        Row = DrawingObject.GetDrawingObjectParams("row").D;
                        Col = DrawingObject.GetDrawingObjectParams("column").D;
                        Phi = DrawingObject.GetDrawingObjectParams("phi").D;
                        Length1 = DrawingObject.GetDrawingObjectParams("length1").D;
                        Length2 = DrawingObject.GetDrawingObjectParams("length2").D;
                        if (isGenRegion) HOperatorSet.GenRectangle2(out Region, Row, Col, Phi, Length1, Length2);
                        break;
                    case RoiType.Circle:
                        Row = DrawingObject.GetDrawingObjectParams("row").D;
                        Col = DrawingObject.GetDrawingObjectParams("column").D;
                        Radius = DrawingObject.GetDrawingObjectParams("radius").D;
                        if (isGenRegion) HOperatorSet.GenCircle(out Region, Row, Col, Radius);
                        break;
                    case RoiType.Ellipse:
                        Row = DrawingObject.GetDrawingObjectParams("row").D;
                        Col = DrawingObject.GetDrawingObjectParams("column").D;
                        Phi = DrawingObject.GetDrawingObjectParams("phi").D;
                        Radius1 = DrawingObject.GetDrawingObjectParams("radius1").D;
                        Radius2 = DrawingObject.GetDrawingObjectParams("radius2").D;
                        if (isGenRegion) HOperatorSet.GenEllipse(out Region, Row, Col, Phi, Radius1, Radius2);
                        break;
                    default:
                        return;
                }
            }
            catch (Exception)
            {

                throw;
            }
        }

        /// <summary>
        /// 绘制箭头
        /// </summary>
        /// <param name="ho_Arrow">输出的箭头轮廓</param>
        /// <param name="drawArrowInfo">输入绘制箭头参数</param>
        public void GenArrowContour_xld(out HObject Arrow, DrawArrowInfo drawArrowInfo)
        {
            HOperatorSet.GenEmptyObj(out Arrow);
            Arrow.Dispose();
            try
            {
                double row1 = drawArrowInfo.StartRow;
                double column1 = drawArrowInfo.StartCol;
                double row2 = drawArrowInfo.EndRow;
                double column2 = drawArrowInfo.EndCol;
                double headLength = drawArrowInfo.HeadLength;
                double headWidth = drawArrowInfo.HeadWidth;

                // 计算箭头长度
                HTuple length;
                HOperatorSet.DistancePp(row1, column1, row2, column2, out length);

                // 检查起点和终点是否相同
                if (length.D == 0)
                {
                    // 如果起点和终点相同，返回单点轮廓
                    HOperatorSet.GenContourPolygonXld(out Arrow, row1, column1);
                    return;
                }

                // 计算方向向量（单位向量）
                double dr = (row2 - row1) / length.D;
                double dc = (column2 - column1) / length.D;
                double halfHeadWidth = headWidth / 2.0;

                // 计算箭头头部的两个端点
                // RowP1, ColP1 - 箭头头部的一侧
                double rowP1 = row1 + (length.D - headLength) * dr + halfHeadWidth * dc;
                double colP1 = column1 + (length.D - headLength) * dc - halfHeadWidth * dr;

                // RowP2, ColP2 - 箭头头部的另一侧
                double rowP2 = row1 + (length.D - headLength) * dr - halfHeadWidth * dc;
                double colP2 = column1 + (length.D - headLength) * dc + halfHeadWidth * dr;

                // 创建箭头轮廓
                // 路径: 起点 -> 终点 -> 箭头左侧点 -> 终点 -> 箭头右侧点 -> 终点
                HTuple rows = new HTuple(new double[] { row1, row2, rowP1, row2, rowP2, row2 });
                HTuple cols = new HTuple(new double[] { column1, column2, colP1, column2, colP2, column2 });

                HOperatorSet.GenContourPolygonXld(out Arrow, rows, cols);
                return;

            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"生成箭头轮廓失败-{ex}");
            }
        }

        public HObject GetRegion()
        {
            if (Region == null)
            {
                RebuildRegion();
            }
            return Region;
        }
        #endregion

        #region 方法
        public void ManualMoveRoi()
        {
            DrawingObject.SetDrawingObjectParams(new HTuple("row", "column", "phi", "length1", "length2"), new HTuple(Row, Col, Phi, Length1, Length2));
            GenerateParameter(false);
            GetArrowParam();
            GenArrowContour_xld(out ArrowContour, DrawArrowInfo);
        }



        /// <summary>
        /// 重建Region对象
        /// </summary>
        /// <returns>是否成功重建</returns>
        public bool RebuildRegion()
        {
            try
            {
                // 释放旧的Region
                Region?.Dispose();

                switch (RoiType)
                {
                    case RoiType.Rectangle:
                        HOperatorSet.GenRectangle1(out HObject rect1, Y, X, Y + Height, X + Width);
                        Region = rect1;
                        break;

                    case RoiType.RotatedRectangle:
                        HOperatorSet.GenRectangle2(out HObject rect2, Row, Col, Phi, Length1, Length2);
                        Region = rect2;
                        break;

                    case RoiType.Circle:
                        HOperatorSet.GenCircle(out HObject circle, Row, Col, Radius);
                        Region = circle;
                        break;

                    case RoiType.Ellipse:
                        HOperatorSet.GenEllipse(out HObject ellipse, Row, Col, Phi, Radius1, Radius2);
                        Region = ellipse;
                        break;

                    default:
                        return false;
                }

                return Region != null;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"重建ROI Region失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 克隆ROI
        /// </summary>
        /// <returns>克隆的ROI对象</returns>
        public RoiItem Clone()
        {
            var clone = new RoiItem
            {
                RoiName = this.RoiName + "_Copy",
                RoiType = this.RoiType,
                DrawColor = this.DrawColor,
                IsVisible = this.IsVisible,
                LineWidth = this.LineWidth,
                Description = this.Description,
                X = this.X,
                Y = this.Y,
                Width = this.Width,
                Height = this.Height,
                Row = this.Row,
                Col = this.Col,
                Phi = this.Phi,
                Length1 = this.Length1,
                Length2 = this.Length2,
                Radius = this.Radius,
                Radius1 = this.Radius1,
                Radius2 = this.Radius2,
            };
            HOperatorSet.CopyObj(Region,out clone.Region,1,-1);


            return clone;
        }

        public void UpdateRoi(RoiItem roiItem)
        {
            if (roiItem == null)
                return;

            #region 基本属性
            RoiIndex = roiItem.RoiIndex;
            RoiName = roiItem.RoiName;
            RoiType = roiItem.RoiType;
            DrawColor = roiItem.DrawColor;
            IsVisible = roiItem.IsVisible;
            IsSelected = roiItem.IsSelected;
            LineWidth = roiItem.LineWidth;
            Description = roiItem.Description;
            #endregion

            #region 矩形参数
            X = roiItem.X;
            Y = roiItem.Y;
            Width = roiItem.Width;
            Height = roiItem.Height;
            #endregion

            #region 旋转矩形/圆/椭圆参数
            Row = roiItem.Row;
            Col = roiItem.Col;
            Phi = roiItem.Phi;
            Length1 = roiItem.Length1;
            Length2 = roiItem.Length2;
            Radius = roiItem.Radius;
            Radius1 = roiItem.Radius1;
            Radius2 = roiItem.Radius2;
            #endregion
            HOperatorSet.CopyObj(roiItem.Region, out Region, 1, -1);
        }

        public JZRect GetRectROI()
        {
            var rect = new JZRect();
            rect.x = (int)X;
            rect.y = (int)Y;
            rect.width = (int)Width;
            rect.height = (int)Height;
            return rect;
        }

        /// <summary>
        /// 保存ROI到JSON文件
        /// </summary>
        /// <param name="path">保存的文件夹路径</param>
        /// <returns>是否保存成功</returns>
        public bool SaveToFile(string path)
        {
            try
            {
                // 参数检查
                if (string.IsNullOrEmpty(path))
                    return false;

                // 确保目录存在
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                }

                // 拼接完整文件路径: path\RoiName.json
                string filePath = Path.Combine(path, $"{RoiName}.json");

                // 序列化并保存
                string json = JsonConvert.SerializeObject(this, Formatting.Indented);
                File.WriteAllText(filePath, json);

                // 保存Region文件: path\RoiName.reg
                if (Region != null && Region.IsInitialized())
                {
                    string regionPath = Path.Combine(path, $"{RoiName}.reg");
                    HOperatorSet.WriteRegion(Region, regionPath);
                }
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"保存ROI文件失败: {ex.Message}");
                return false;
            }
        }




        public override string ToString()
        {
            return RoiName;
        }
        #endregion

        #region IDisposable

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            DrawingObject?.Dispose();
            Region?.Dispose();
            ArrowContour?.Dispose();
            GC.SuppressFinalize(this);
        }
        #endregion
    }
}