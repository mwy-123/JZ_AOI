using Emgu.CV;
using Emgu.CV.Structure;
using Emgu.CV.Util;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.ROI;
using JZNB.AOI.Model.RecipeModel.Crack;
using OpenCvSharp;
using ScottPlot.PathStrategies;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Mat = Emgu.CV.Mat;

namespace JZNB.AOI.Recipe.Crack.Helpers
{
    /// <summary>
    /// Halcon二值图像处理辅助类 - 对应原Cognex的BinaryImgHelper
    /// 提供图像合并、移动、二值化等功能
    /// </summary>
    public class BinaryImgHelper
    {
        private static string LogSoure => "BinaryImgHelper";
        #region 图像比较
        /// <summary>
        /// 比较两张图像是否相等
        /// </summary>
        public static bool AreEqual(HObject image1, HObject image2)    {
            if (image1 == null && image2 == null)
                return true;
            if (image1 == null || image2 == null)
                return false;
            if (!image1.IsInitialized() || !image2.IsInitialized())
                return false;

            try
            {
                HOperatorSet.GetImageSize(image1, out HTuple w1, out HTuple h1);
                HOperatorSet.GetImageSize(image2, out HTuple w2, out HTuple h2);

                if (w1.I != w2.I || h1.I != h2.I)
                    return false;

                // 计算差异
                HOperatorSet.AbsDiffImage(image1, image2, out HObject diffImage, 1);
                HOperatorSet.MinMaxGray(diffImage, diffImage, 0, out HTuple min, out HTuple max, out _);
                diffImage.Dispose();

                return max.D == 0;
            }
            catch
            {
                return false;
            }
        }
        #endregion


        #region 图像反转
        /// <summary>
        /// Halcon 图像反转
        /// </summary>
        public static HObject InverseImage(HObject image)
        {
            if (image == null || !image.IsInitialized())
                return null;

            try
            {
                HOperatorSet.InvertImage(image, out HObject invertedImage);
                return invertedImage;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"图像反转失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Open CV 图像格式 二值图反转：黑变白，白变黑
        /// </summary>
        /// <param name="_image">OpenCV格式的灰度二值图</param>
        /// <returns>反转后的二值化图</returns>
        public static Image<Gray, byte> InverseImage(Image<Gray, byte> _image)
        {
            if (null == _image)
            {
                return null;
            }

            // 获取图像的Mat矩阵（OpenCV的核心数据结构）
            Mat mat1 = _image.Mat;

            // 核心操作：按位取反（BitwiseNot）
            //    - 原来是 0（黑色）→ 变成 255（白色）
            //    - 原来是 255（白色）→ 变成 0（黑色）
            CvInvoke.BitwiseNot(mat1, mat1);

            //  把Mat转回Emgu CV的Image格式
            Image<Gray, byte> image = mat1.ToImage<Gray, byte>();
            return image;
        }
        #endregion

        #region 图像移动

        /// <summary>
        /// Halcon 把小图贴到大图的 (x, y) 位置
        /// </summary>
        /// <param name="x">X方向平移多少像素。正数=向右移，负数=向左移</param>
        /// <param name="y">Y方向平移多少像素。正数=向下移，负数=向上移</param>
        /// <param name="smallImg">要被移动的小图</param>
        /// <param name="bigImg">大画布，小图平移后画到这张图上</param>
        public static void MoveImage(int x, int y, HObject smallImg, ref HObject bigImg)
        {
            HTuple bigWidth = new HTuple(), bigHeight = new HTuple();
            HTuple homMat = new HTuple();
            HTuple homMatTranslate = new HTuple();
            try
            {
                //获取大图（画布）的宽高
                HOperatorSet.GetImageSize(bigImg, out bigWidth, out bigHeight);

                //创建单位矩阵
                HOperatorSet.HomMat2dIdentity(out homMat);

                //加上平移
                HOperatorSet.HomMat2dTranslate(homMat, y, x, out homMatTranslate);

                HOperatorSet.AffineTransImageSize(
                    smallImg,                       // 输入：小图
                    out bigImg,         // 输出：变换后的图
                    homMatTranslate,        // 变换矩阵
                    "constant",                     // 插值方式（边界外填0，即黑色）
                    bigWidth,                       // 输出图宽 = 大画布宽
                    bigHeight);                     // 输出图高 = 大画布高
            }
            catch (Exception ex)
            {
                LogService.Instance.Error("报错：{ex} !", LogSoure);
                return;
            }
            finally
            {
                homMat?.Dispose();
                homMatTranslate?.Dispose();
                bigWidth?.Dispose();
                bigHeight?.Dispose();
            }

        }


        /// <summary>
        /// Open CV 把小图贴到大图的 (x, y) 位置
        /// </summary>
        /// <param name="x">X方向平移多少像素。正数=向右移，负数=向左移</param>
        /// <param name="y">Y方向平移多少像素。正数=向下移，负数=向上移</param>
        /// <param name="smallImg">要被移动的小图</param>
        /// <param name="bigImg">大画布，小图平移后画到这张图上</param>
        public static void MoveImage(int x, int y, Image<Gray, byte> smallImg, ref Image<Gray, byte> bigImg)
        {
            // 定义2×3的仿射变换矩阵：
            // | 1  0  x |    意思是：
            // | 0  1  y |    新X = 1×旧X + 0×旧Y + x  （X方向平移x像素）
            //                新Y = 0×旧X + 1×旧Y + y  （Y方向平移y像素）
            Matrix<float> map_matrix = new Matrix<float>(new float[,] { { 1, 0, x }, { 0, 1, y } });
            //CvInvoke.GetRotationMatrix2D(new PointF((float)x, (float)y), 45, 1.0, map_matrix_temp);


            // WarpAffine：应用仿射变换
            // smallImg：原图
            // bigImg：变换后的输出图（ref，会被修改）
            // map_matrix：变换矩阵
            // bigImg.Size：输出图的大小
            // 效果：把smallImg整体向右移x像素、向下移y像素，画到bigImg上
            CvInvoke.WarpAffine(smallImg, bigImg, map_matrix, bigImg.Size);
            //CvInvoke.WarpAffine(smallImg, bigImg, translationMatrix, bigImg.Size, Inter.Cubic, Warp.Default, BorderType.Constant);
        }


        /// <summary>
        /// 把小图贴到大图的指定位置（像贴纸一样）
        /// 用ROI方式把小图贴到大图上
        /// </summary>
        /// <param name="x">小图要贴到大图的X坐标位置（距离左边多少像素）</param>
        /// <param name="y">	小图要贴到大图的Y坐标位置（距离上边多少像素）</param>
        /// <param name="smallImg">要贴上去的小图（像一张贴纸）</param>
        /// <param name="bigImg">被贴的大图（像一面墙）。贴完后这张图会被修改</param>
        /// <returns>true=贴成功，false=x或y超出范围</returns>
        public static bool MergeImages(int x, int y, Image<Gray, byte> smallImg, ref Image<Gray, byte> bigImg)
        {
            // 安全检查：偏移量不能超过小图的尺寸
            if (x > smallImg.Width || y > smallImg.Height)
            {
                return false;
            }

            // 设置大图的ROI：从(x,y)位置开始，大小=小图的尺寸
            // 就像在大图上用框框圈出一块区域，后续操作只影响这块区域
            bigImg.ROI = new Rectangle(x, y, smallImg.Width, smallImg.Height);
            smallImg.ROI = new Rectangle(0, 0, bigImg.Width, bigImg.Height);
            smallImg.CopyTo(bigImg);
            bigImg.ROI = Rectangle.Empty;
            return true;
        }
        #endregion

        #region ROI的转换
        /// <summary>
        /// 将矩形 HDrawingObject 转换为可交互的多边形 HDrawingObject
        /// 支持 rectangle1（正矩形）和 rectangle2（旋转矩形）
        /// 转换后的多边形可拖拽、移动、缩放、拖动顶点
        /// </summary>
        /// <param name="rectObj">矩形绘图对象</param>
        /// <returns>可交互的多边形绘图对象，失败返回null</returns>
        public static HDrawingObject ConvertFromRectangle2Polygon(HDrawingObject rectObj)
        {
            if (rectObj == null) return null;

            try
            {
                //获取矩形类型
                string type = rectObj.GetDrawingObjectParams("type").S;

                //根据类型提取四个角点
                HTuple rows, cols;
                switch (type)
                {
                    case "rectangle1":
                        GetRectangle1Corners(rectObj, out rows, out cols);
                        break;

                    case "rectangle2":
                        GetRectangle2Corners(rectObj, out rows, out cols);
                        break;
                    default:
                        LogService.Instance.Warn($"不支持的绘图对象类型: {type} !", LogSoure);
                        return null;
                }

                //创建多边形对象
                HDrawingObject polygonObj = new HDrawingObject();
                polygonObj.CreateDrawingObjectXld(rows, cols);

                return polygonObj;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"矩形转多边形失败: {ex.Message}", LogSoure);
                return null;
            }
        }


        /// <summary>
        /// 从 rectangle1（正矩形）提取4个角点
        /// 
        ///  (row1,col1) ──── (row1,col2)    左上 → 右上
        ///      │                  │
        ///      │                  │
        ///  (row2,col1) ──── (row2,col2)    左下 → 右下
        /// </summary>
        public static void GetRectangle1Corners(HDrawingObject rectObj, out HTuple rows, out HTuple cols)
        {
            double row1 = rectObj.GetDrawingObjectParams("row1").D;
            double col1 = rectObj.GetDrawingObjectParams("col1").D;
            double row2 = rectObj.GetDrawingObjectParams("row2").D;
            double col2 = rectObj.GetDrawingObjectParams("col2").D;

            // 左上 → 右上 → 右下 → 左下（顺时针）
            rows = new HTuple(row1, row1, row2, row2);
            cols = new HTuple(col1, col2, col2, col1);
        }



        /// <summary>
        /// 从 rectangle2（旋转矩形）提取4个角点
        /// 利用 Halcon 自带的 GenRectangle2ContourXld 精确计算
        /// 
        ///      顶点0 ──────── 顶点1
        ///        │          中心               │
        ///        │         (row,col)         │
        ///      顶点3 ──────── 顶点2
        /// </summary>
        public static void GetRectangle2Corners(HDrawingObject rectObj, out HTuple rows, out HTuple cols)
        {
            // 获取旋转矩形参数
            double row = rectObj.GetDrawingObjectParams("row").D;
            double col = rectObj.GetDrawingObjectParams("column").D;
            double phi = rectObj.GetDrawingObjectParams("phi").D;
            double len1 = rectObj.GetDrawingObjectParams("length1").D;
            double len2 = rectObj.GetDrawingObjectParams("length2").D;

            // 用 Halcon 自带方法生成旋转矩形的XLD轮廓（最精确，不用手算三角函数）
            HOperatorSet.GenRectangle2ContourXld(out HObject contour, row, col, phi, len1, len2);

            // 提取轮廓上的点坐标
            HOperatorSet.GetContourXld(contour, out HTuple allRows, out HTuple allCols);
            contour.Dispose();

            // GenRectangle2ContourXld 返回5个点（第5个 = 第1个，闭合用）
            // 我们只需要4个角点
            if (allRows.Length >= 5)
            {
                rows = new HTuple(allRows[0].D, allRows[1].D, allRows[2].D, allRows[3].D);
                cols = new HTuple(allCols[0].D, allCols[1].D, allCols[2].D, allCols[3].D);
            }
            else
            {
                // 安全兜底：直接用返回的所有点
                rows = allRows;
                cols = allCols;
            }
        }


        /// <summary>
        /// 把 Halcon 圆形绘图对象离散化为多边形（用N个点近似一个圆）
        /// 原理：在圆周上等间隔取点，点越多越接近圆形
        /// </summary>
        /// <param name="circle">Halcon 的圆形绘图对象（HDrawingObject，类型为 circle）</param>
        /// <param name="seg">用多少个点来近似圆。seg=100表示用100个点（正100边形），越大越圆</param>
        /// <returns>圆周上等距分布的点坐标数组。长度=seg。返回null表示失败</returns>
        public static RowColumnPos[] DiscretizeCircle(HDrawingObject circle, int seg)
        {
            if (circle == null || seg <= 0)
                return null;

            try
            {
                // 1. 验证是否为圆形绘图对象
                string type = circle.GetDrawingObjectParams("type").S;
                if (type != "circle")
                {
                    LogService.Instance.Warn($"不支持的绘图对象类型: {type}，仅支持 circle", LogSoure);
                    return null;
                }

                // 2. 从 HDrawingObject 获取圆的参数
                //    注意：Halcon 是 (Row, Column) = (Y, X)
                //
                //         ← Column(X) →
                //    ↑        ___
                //   Row    /       \
                //   (Y)   |  (r,c)  |  ← 圆心
                //    ↓     \  ___  /
                //              ↑ radius
                //
                double centerRow = circle.GetDrawingObjectParams("row").D;       // 圆心 Row = Y
                double centerCol = circle.GetDrawingObjectParams("column").D;    // 圆心 Col = X
                double radius = circle.GetDrawingObjectParams("radius").D;    // 半径

                // 3. 在圆周上等间隔取 seg 个点
                //    一个圆是 2π 弧度（360°），分成 seg 份
                //    例如 seg=100：每份 = 2π/100 = 0.0628弧度 ≈ 3.6°
                RowColumnPos[] points = new RowColumnPos[seg];

                double angleShift = 2 * Math.PI / seg;  // 每份的角度间隔
                double phi = 0;                          // 当前角度，从0开始

                for (int i = 0; i < seg; i++)
                {
                    // 每次增加一个角度间隔
                    phi += angleShift;

                    // 圆的参数方程：
                    //   X = 圆心X + 半径 × cos(角度)    对应 Halcon 的 Column
                    //   Y = 圆心Y + 半径 × sin(角度)    对应 Halcon 的 Row
                    //
                    //         (phi=90°)
                    //            ●
                    //          / | \
                    //   (180°)●──●──● (0°)
                    //          \ | /
                    //            ●
                    //         (270°)
                    //
                    double col = centerCol + radius * Math.Cos(phi);  // Column方向 = X
                    double row = centerRow + radius * Math.Sin(phi);  // Row方向    = Y

                    points[i] = new RowColumnPos(row, col);
                }

                return points;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"圆形离散化失败: {ex.Message}", LogSoure);
                return null;
            }
        }



        /// <summary>
        /// 将 Halcon 的椭圆 HDrawingObject 离散化为 seg 个等角度分布的点
        /// </summary>
        /// <param name="ellipse">Halcon 的椭圆绘图对象</param>
        /// <param name="seg">离散点数量</param>
        /// <returns>椭圆周上等角度分布的点坐标数组 (Row, Column)</returns>
        public static RowColumnPos[] DiscretizeEllipse(HDrawingObject ellipse, int seg)
        {
            // ============================================================
            // 第1步：从 HDrawingObject 中提取椭圆的5个参数
            // ============================================================
            // row, column  —— 椭圆中心坐标
            // phi          —— 椭圆主轴旋转角度（弧度）
            // radius1      —— 半长轴长度（主轴方向）
            // radius2      —— 半短轴长度（副轴方向）
            // ============================================================
            double centerRow = ellipse.GetDrawingObjectParams("row").D;
            double centerCol = ellipse.GetDrawingObjectParams("column").D;
            double phi = ellipse.GetDrawingObjectParams("phi").D;
            double radius1 = ellipse.GetDrawingObjectParams("radius1").D;
            double radius2 = ellipse.GetDrawingObjectParams("radius2").D;

            // ============================================================
            // 第2步：预计算旋转角度的 sin / cos（避免循环内重复计算）
            // ============================================================
            double cosPhi = Math.Cos(phi);
            double sinPhi = Math.Sin(phi);

            // ============================================================
            // 第3步：逐点计算椭圆上的坐标
            // ============================================================
            RowColumnPos[] points = new RowColumnPos[seg];
            double angleShift = 2.0 * Math.PI / seg;  // 每份的角度增量

            for (int i = 0; i < seg; i++)
            {
                // 当前参数角度 t（0 ~ 2π）
                double t = i * angleShift;

                // ---------------------------------------------------------
                // 步骤 A：在"原点、无旋转"的标准椭圆上求点
                //   对应 Halcon 坐标系：
                //     x 方向 → Column 方向（水平）
                //     y 方向 → Row    方向（垂直）
                // ---------------------------------------------------------
                double x = radius1 * Math.Cos(t);  // 沿主轴方向的分量
                double y = radius2 * Math.Sin(t);  // 沿副轴方向的分量

                // ---------------------------------------------------------
                // 步骤 B：应用 2D 旋转矩阵，再平移到椭圆中心
                //
                //   旋转矩阵：
                //   | cos(φ)  -sin(φ) |   | x |
                //   | sin(φ)   cos(φ) | × | y |
                //
                //   newCol = centerCol + x·cos(φ) - y·sin(φ)
                //   newRow = centerRow + x·sin(φ) + y·cos(φ)
                // ---------------------------------------------------------
                double rotatedCol = centerCol + (x * cosPhi - y * sinPhi);
                double rotatedRow = centerRow + (x * sinPhi + y * cosPhi);

                points[i] = new RowColumnPos(rotatedRow, rotatedCol);
            }

            return points;
        }


        /// <summary>
        /// 将圆形 HDrawingObject 转换为可交互的多边形 HDrawingObject
        /// 用100个点近似圆形，转换后的多边形可拖拽、移动、缩放、拖动顶点
        /// </summary>
        /// <param name="circleObj">圆形绘图对象（HDrawingObject，类型为 circle）</param>
        /// <param name="seg">离散点数量，默认100个点（正100边形），越大越圆</param>
        /// <returns>可交互的多边形绘图对象，失败返回null</returns>
        ///
        ///  转换示意：
        ///
        ///       原始圆形（不可编辑顶点）         转换后多边形（可拖动每个顶点）
        ///
        ///            ●●●●●                         ● ─ ● ─ ●
        ///          ●         ●                    / |         | \
        ///         ●     ●     ●                 ●   |    ●    |   ●
        ///          ●  (中心)  ●                  \  |  (中心) |  /
        ///           ●       ●                     ● ─ ● ─ ● ─ ●
        ///            ●●●●●
        ///
        ///      只能整体拖动/缩放              每个顶点都可以单独拖动编辑
        ///
        public static HDrawingObject ConvertFromCircle2Polygon(HDrawingObject circleObj, int seg = 100)
        {
            if (circleObj == null) return null;

            try
            {
                // ============================================================
                // 第1步：验证是否为圆形绘图对象
                // ============================================================
                string type = circleObj.GetDrawingObjectParams("type").S;
                if (type != "circle")
                {
                    LogService.Instance.Warn($"不支持的绘图对象类型: {type}，仅支持 circle", LogSoure);
                    return null;
                }

                // ============================================================
                // 第2步：调用已有的离散化方法，获取圆周上的点
                // ============================================================
                //
                //  DiscretizeCircle 的工作原理：
                //
                //         (90°) ●
                //              / \
                //    (180°) ● ─ ● ─ ● (0°)     ← 100个点均匀分布在圆周上
                //              \ /
                //         (270°) ●
                //
                RowColumnPos[] points = DiscretizeCircle(circleObj, seg);
                if (points == null || points.Length == 0)
                {
                    LogService.Instance.Error("圆形离散化返回空结果", LogSoure);
                    return null;
                }

                // ============================================================
                // 第3步：将 RowColumnPos[] 拆分为 HTuple rows 和 HTuple cols
                //        CreateDrawingObjectXld 需要分开的 Row数组 和 Column数组
                // ============================================================
                //
                //  points[0] = (Row0, Col0)  ──┐
                //  points[1] = (Row1, Col1)    │   拆分    rows = {Row0, Row1, ..., Row99}
                //  points[2] = (Row2, Col2)    ├────────→
                //      ...                     │           cols = {Col0, Col1, ..., Col99}
                //  points[99]= (Row99,Col99) ──┘
                //
                HTuple rows = new HTuple();
                HTuple cols = new HTuple();

                for (int i = 0; i < points.Length; i++)
                {
                    rows.Append(points[i].Row);
                    cols.Append(points[i].Column);
                }

                // ============================================================
                // 第4步：创建可交互的多边形绘图对象（XLD）
                //        与 ConvertFromRectangle2Polygon 完全一致的方式
                // ============================================================
                HDrawingObject polygonObj = new HDrawingObject();
                polygonObj.CreateDrawingObjectXld(rows, cols);

                return polygonObj;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"圆形转多边形失败: {ex.Message}", LogSoure);
                return null;
            }
        }


        /// <summary>
        /// 将椭圆 HDrawingObject 转换为可交互的多边形 HDrawingObject
        /// 用100个点近似椭圆，转换后的多边形可拖拽、移动、缩放、拖动顶点
        /// </summary>
        /// <param name="ellipseObj">椭圆绘图对象（HDrawingObject，类型为 ellipse）</param>
        /// <param name="seg">离散点数量，默认100个点，越大越平滑</param>
        /// <returns>可交互的多边形绘图对象，失败返回null</returns>
        public static HDrawingObject ConvertFromEllipse2Polygon(HDrawingObject ellipseObj, int seg = 100)
        {
            if (ellipseObj == null) return null;

            try
            {
                // 验证是否为椭圆绘图对象
                string type = ellipseObj.GetDrawingObjectParams("type").S;
                if (type != "ellipse")
                {
                    LogService.Instance.Warn($"不支持的绘图对象类型: {type}，仅支持 ellipse", LogSoure);
                    return null;
                }

                // 调用已有的离散化方法，获取椭圆周上的点
                //  1. 在标准椭圆（中心在原点，无旋转）上取点：
                //     x = radius1 × cos(t)
                //     y = radius2 × sin(t)
                //
                //  2. 应用旋转矩阵（旋转φ角度）+ 平移到中心点
                RowColumnPos[] points = DiscretizeEllipse(ellipseObj, seg);
                if (points == null || points.Length == 0)
                {
                    LogService.Instance.Error("椭圆离散化返回空结果", LogSoure);
                    return null;
                }

                // 将 RowColumnPos[] 拆分为 HTuple rows 和 HTuple cols
                HTuple rows = new HTuple();
                HTuple cols = new HTuple();

                for (int i = 0; i < points.Length; i++)
                {
                    rows.Append(points[i].Row);
                    cols.Append(points[i].Column);
                }

                // 创建可交互的多边形绘图对象（XLD）
                HDrawingObject polygonObj = new HDrawingObject();
                polygonObj.CreateDrawingObjectXld(rows, cols);

                return polygonObj;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"椭圆转多边形失败: {ex.Message}", LogSoure);
                return null;
            }
        }


        /// <summary>
        /// 将 XLD 轮廓绘图对象 转换成 可交互的多边形 HDrawingObject
        /// 抽稀示意（approxMaxError 越大，点越少，越"粗糙"）：
        /// </summary>
        /// <param name="contour">XLD 轮廓绘图对象（HDrawingObject，类型为 xld_contour）</param>
        /// <param name="approxMaxError">
        /// 抽稀容差（像素）。
        ///   - 值越小：保留越多点，越贴合原始轮廓，但点多
        ///   - 值越大：保留越少点，越"粗糙"，但点少、交互轻量
        ///   - 推荐值：1.0 ~ 5.0
        /// </param>
        /// <returns>可交互的多边形绘图对象，失败返回null</returns>
        public static HDrawingObject ConvertFromContour2Polygon(HDrawingObject contour, double approxMaxError = 3.0)
        {
            if (contour == null) return null;

            HObject xldContour = null;
            HObject polygonContour = null;

            try
            {
                // 验证是否为 XLD 轮廓类型的绘图对象
                string type = contour.GetDrawingObjectParams("type").S;
                if (type != "xld_contour")
                {
                    LogService.Instance.Warn($"不支持的绘图对象类型: {type}，仅支持 xld_contour", LogSoure);
                    return null;
                }

                //从 HDrawingObject 中提取 HObject（XLD 轮廓）
                xldContour = contour.GetDrawingObjectIconic();

                HTuple count;
                HOperatorSet.CountObj(xldContour, out count);
                if (count.I < 1)
                {
                    LogService.Instance.Warn("XLD轮廓对象为空", LogSoure);
                    return null;
                }

                // 多边形近似（抽稀） —— 把密集采样点 → 少量关键端点
                HOperatorSet.GenPolygonsXld(xldContour, out polygonContour, "ramer", approxMaxError);

                // 提取抽稀后的所有端点坐标
                HTuple allRows = new HTuple();
                HTuple allCols = new HTuple();

                HOperatorSet.CountObj(polygonContour, out count);
                for (int i = 1; i <= count.I; i++)
                {
                    HObject single = null;
                    try
                    {
                        HOperatorSet.SelectObj(polygonContour, out single, i);

                        HTuple rows, cols;
                        HOperatorSet.GetContourXld(single, out rows, out cols);

                        if (rows.Length > 0)
                        {
                            allRows = allRows.TupleConcat(rows);
                            allCols = allCols.TupleConcat(cols);
                        }
                    }
                    finally
                    {
                        single?.Dispose();
                    }
                }

                // 至少需要2个点才能构成多边形
                if (allRows.Length < 2)
                {
                    LogService.Instance.Warn("抽稀后点数不足，无法创建多边形", LogSoure);
                    return null;
                }

                // 用端点坐标创建新的可交互多边形绘图对象
                HDrawingObject polygonObj = new HDrawingObject();
                polygonObj.CreateDrawingObjectXld(allRows, allCols);

                return polygonObj;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"轮廓转多边形失败: {ex.Message}", LogSoure);
                return null;
            }
            finally
            {
                xldContour?.Dispose();
                polygonContour?.Dispose();
            }
        }


        /// <summary>
        /// 多功能 ROI → 多边形 转换器
        /// 可以将 矩形、旋转矩形、圆、椭圆、XLD轮廓 统一转换成可交互的多边形对象
        /// </summary>
        /// <param name="roiItem">ROI 项，包含 HDrawingObject 和相关参数</param>
        /// <returns>可交互的多边形绘图对象，失败或不支持的类型返回 null</returns>
        public static HDrawingObject ConvertToPolygon(RoiItem roiItem)
        {
            // 参数校验
            if (roiItem == null || roiItem.DrawingObject == null)
            {
                LogService.Instance.Warn("RoiItem 或其 DrawingObject 为空", LogSoure);
                return null;
            }

            try
            {
                //获取 HDrawingObject 的类型
                HDrawingObject drawObj = roiItem.DrawingObject;
                string type = drawObj.GetDrawingObjectParams("type").S;

                // 根据类型分发到对应的转换方法
                switch (type)
                {
                    case "rectangle1":
                    case "rectangle2":
                        return ConvertFromRectangle2Polygon(drawObj);

                    case "circle":
                        return ConvertFromCircle2Polygon(drawObj);

                    case "ellipse":
                        return ConvertFromEllipse2Polygon(drawObj);

                    case "xld_contour":
                        return ConvertFromContour2Polygon(drawObj);

                    default:
                        LogService.Instance.Warn($"ConvertToPolygon 不支持的 ROI 类型: {type}", LogSoure);
                        return null;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"ROI 转多边形失败: {ex.Message}", LogSoure);
                return null;
            }
        }
        #endregion

        #region Halcon多边形 → OpenCV 填充

        /// <summary>
        /// 把 Halcon 的多边形绘图对象（HDrawingObject），转成 OpenCV 能识别的点集合，
        /// 然后填充成白色到黑底的灰度图上
        /// 
        /// 工作流程：
        /// 
        ///   HDrawingObject (xld_contour 多边形)
        ///        │
        ///        │  GetDrawingObjectIconic()    ← 从交互层提取数据层
        ///        ▼
        ///   HObject (XLD 轮廓数据)
        ///        │
        ///        │  GetContourXld()             ← 提取所有顶点坐标
        ///        ▼
        ///   HTuple rows, cols (浮点坐标数组)
        ///        │
        ///        │  (int)四舍五入                ← 浮点→整数像素坐标
        ///        ▼
        ///   System.Drawing.Point[] (整数坐标数组)
        ///        │
        ///        │  VectorOfPoint → VectorOfVectorOfPoint
        ///        ▼
        ///   CvInvoke.FillPoly()                 ← 在灰度图上填充白色(255)
        /// 
        /// 
        /// 坐标系对应关系：
        /// 
        ///   Halcon:                                       OpenCV:
        ///     Row  = Y方向（垂直↓）      Y = 垂直↓
        ///     Col  = X方向（水平→）      X = 水平→
        /// 
        ///   所以：  Point.X = Col,   Point.Y = Row
        /// </summary>
        /// <param name="polygonObj">
        /// Halcon 的多边形绘图对象（类型为 xld_contour）
        /// 通常由 CreateDrawingObjectXld(rows, cols) 创建
        /// 或由 ConvertToPolygon() 从矩形/圆/椭圆转换而来
        /// </param>
        /// <param name="emguImage">
        /// 画布（引用传递）
        /// 进来时：黑底灰度图（或已有部分白色区域）
        /// 出去时：多了一块白色的多边形区域
        /// </param>
        private static void ConvertBinaryImgFromPolygon(HDrawingObject polygonObj, ref Image<Gray, byte> emguImage)
        {
            if (polygonObj == null || emguImage == null) return;

            HObject xldContour = null;

            try
            {
                //验证是否为多边形（XLD轮廓）类型的绘图对象
                string type = polygonObj.GetDrawingObjectParams("type").S;
                if (type != "xld_contour")
                {
                    LogService.Instance.Warn($"不支持的绘图对象类型: {type}，仅支持 xld_contour", LogSoure);
                    return;
                }

                //从 HDrawingObject（交互层）提取 HObject（数据层）
                xldContour = polygonObj.GetDrawingObjectIconic();

                // 从 HObject 中提取所有顶点坐标（Row[], Col[]）
                //  GetContourXld 返回两个数组：
                //    rows = { row0, row1, row2, ..., rowN }   ← Y坐标（垂直方向）
                //    cols = { col0, col1, col2, ..., colN }   ← X坐标（水平方向）

                HTuple rows, cols;
                HOperatorSet.GetContourXld(xldContour, out rows, out cols);

                // 检查是否有足够的顶点构成多边形（至少3个点才能围成面积）
                if (rows.Length < 3)
                {
                    LogService.Instance.Warn($"多边形顶点数不足: {rows.Length}，至少需要3个点", LogSoure);
                    return;
                }

                // 把 Halcon 的浮点坐标 → OpenCV 的整数像素坐标
                System.Drawing.Point[] polygon_points = new System.Drawing.Point[rows.Length];

                for (int i = 0; i < rows.Length; i++)
                {
                    // cols[i] → X（水平方向）,  rows[i] → Y（垂直方向）
                    // 使用 Math.Round 四舍五入，比直接 (int) 截断更精确
                    int x = (int)Math.Round(cols[i].D);  // Halcon Col = OpenCV X
                    int y = (int)Math.Round(rows[i].D);  // Halcon Row = OpenCV Y

                    polygon_points[i] = new System.Drawing.Point(x, y);
                }

                // 第5步：把 C# 的点数组转成 OpenCV 能识别的点集合，然后填充
                //
                //  OpenCV 的 FillPoly 需要的参数结构：
                //
                //  Point[]  →  VectorOfPoint  →  VectorOfVectorOfPoint
                //                                    ↑
                //                              FillPoly 要求这个！
                //                              （因为它支持一次填充多个多边形）
                //
                //  为什么要包两层？
                //    VectorOfPoint = 一个多边形的所有顶点
                //    VectorOfVectorOfPoint = 多个多边形的集合
                //    即使只画1个多边形，也要包成"集合"的形式
                using (VectorOfPoint vp = new VectorOfPoint(polygon_points))
                using (VectorOfVectorOfPoint vvp = new VectorOfVectorOfPoint(vp))
                {
                    // 核心：调用 OpenCV 的填充多边形方法，在灰度图上填充白色！
                    //
                    // 参数说明：
                    //   emguImage.Mat  → 目标图像（灰度图的Mat矩阵）
                    //   vvp            → 要填充的多边形点集合
                    //   new MCvScalar(255) → 填充颜色 = 255（灰度图的纯白）
                    //
                    // 效果：多边形内部的所有像素值变成 255（白色）
                    //       多边形外部保持 0（黑色）不变
                    //
                    CvInvoke.FillPoly(emguImage.Mat, vvp, color: new MCvScalar(255));
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Halcon多边形填充到OpenCV图像失败: {ex.Message}", LogSoure);
            }
            finally
            {
                // 释放 HObject 的非托管资源（重要！避免内存泄漏）
                xldContour?.Dispose();
            }
        }


        /// <summary>
        /// 【通用版本】把任意类型的 Halcon ROI 绘图对象，填充成白色到黑底的灰度图上
        /// 支持：矩形、旋转矩形、圆、椭圆、XLD轮廓（多边形）
        ///   输入的各种 ROI 类型              统一转换              填充到图上
        /// </summary>
        /// <param name="drawingObj">任意类型的 Halcon 绘图对象</param>
        /// <param name="emguImage">画布（黑底灰度图）</param>
        private static void ConvertBinaryImgFromAnyROI(HDrawingObject drawingObj, ref Image<Gray, byte> emguImage)
        {
            if (drawingObj == null || emguImage == null) return;

            HDrawingObject polygonToDispose = null;  // 用于记录是否需要释放转换后的多边形

            try
            {
                // 判断绘图对象的类型
                string type = drawingObj.GetDrawingObjectParams("type").S;

                HDrawingObject polygonObj;

                switch (type)
                {
                    // ─────────── 已经是多边形 → 直接使用 ───────────
                    case "xld_contour":
                        polygonObj = drawingObj;  // 无需转换，直接用
                        break;

                    // ─────────── 矩形类 → 转换为多边形 ───────────
                    case "rectangle1":
                    case "rectangle2":
                        polygonObj = ConvertFromRectangle2Polygon(drawingObj);
                        polygonToDispose = polygonObj;  // 标记需要释放
                        break;

                    // ─────────── 圆形 → 转换为多边形 ───────────
                    case "circle":
                        polygonObj = ConvertFromCircle2Polygon(drawingObj);
                        polygonToDispose = polygonObj;
                        break;

                    // ─────────── 椭圆 → 转换为多边形 ───────────
                    case "ellipse":
                        polygonObj = ConvertFromEllipse2Polygon(drawingObj);
                        polygonToDispose = polygonObj;
                        break;

                    default:
                        LogService.Instance.Warn($"不支持的ROI类型: {type}", LogSoure);
                        return;
                }

                if (polygonObj == null)
                {
                    LogService.Instance.Error("ROI 转多边形失败，无法填充", LogSoure);
                    return;
                }

                //调用多边形填充方法
                ConvertBinaryImgFromPolygon(polygonObj, ref emguImage);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"ROI填充到OpenCV图像失败: {ex.Message}", LogSoure);
            }
            finally
            {
                polygonToDispose?.ClearDrawingObject();
            }
        }


        /// <summary>
        /// 【批量版本】把多个 Halcon ROI 绘图对象，全部填充到同一张黑底灰度图上
        /// 使用场景：多个 ROI 区域合并成一个 Mask（掩膜）
        /// </summary>
        /// <param name="drawingObjects">多个 Halcon 绘图对象</param>
        /// <param name="imageWidth">灰度图宽度（像素）</param>
        /// <param name="imageHeight">灰度图高度（像素）</param>
        /// <returns>填充后的灰度图（黑底白色区域），失败返回 null</returns>
        public static Image<Gray, byte> CreateMaskFromROIs(List<HDrawingObject> drawingObjects, int imageWidth, int imageHeight)
        {
            if (drawingObjects == null || drawingObjects.Count == 0)
                return null;

            try
            {
                // 创建黑底灰度图（所有像素 = 0）
                Image<Gray, byte> maskImage = new Image<Gray, byte>(imageWidth, imageHeight);

                // 逐个 ROI 填充到同一张图上
                foreach (var drawObj in drawingObjects)
                {
                    if (drawObj != null)
                    {
                        ConvertBinaryImgFromAnyROI(drawObj, ref maskImage);
                    }
                }

                return maskImage;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"批量创建Mask失败: {ex.Message}", LogSoure);
                return null;
            }
        }

        #endregion

        #region 图像合并
        /// <summary>
        /// Open CV 图像OR合并（并集）
        /// </summary>
        /// <param name="_image1">第一张二值图（白色=区域1）</param>
        /// <param name="_image2">第二张二值图（白色=区域2）</param>
        /// <returns>OR运算结果（并集）：任何一张图是白的地方，结果就是白的</returns>
        public static Mat AddImages(Image<Gray, byte> _image1, Image<Gray, byte> _image2)
        {
            if (null == _image1 && null != _image2)
            {
                return _image2.Mat;
            }
            if (null != _image1 && null == _image2)
            {
                return _image1.Mat;
            }
            if (null == _image1 && null == _image2)
            {
                return null;
            }
            if (_image1.Width != _image2.Width || _image1.Height != _image2.Height)
            {
                return null;
            }

            // 取出两张图的Mat矩阵
            Mat mat1 = _image1.Mat;
            Mat mat2 = _image2.Mat;
            Mat mergedImg = new Mat();

            // 按位或运算（OR）：
            // 只要任一张图的像素是白色(255)，结果就是白色
            // 两张都是黑色(0)，结果才是黑色
            //
            // 图1像素 | 图2像素 | 结果
            //    0    |    0    |   0   （都黑→黑）
            //    0    |   255   |  255  （一白→白）
            //   255   |    0    |  255  （一白→白）
            //   255   |   255   |  255  （都白→白）
            mergedImg = mat1 | mat2;

            // Merge通道合并（灰度图只有1个通道，这步其实多余但无害）
            VectorOfMat mergedChannels = new VectorOfMat(mergedImg);
            CvInvoke.Merge(mergedChannels, mergedImg);
            return mergedImg;
        }

        /// <summary>
        /// 将两张 Halcon 灰度图像进行按位或（OR）合并，返回合并后的 Bitmap
        /// <param name="_image1">第一张二值图（白色=区域1）</param>
        /// <param name="_image2">第二张二值图（白色=区域2）</param>
        /// <returns>
        /// 合并后的 Bitmap（灰度图）
        /// - 两者都为null → 返回null
        /// - 一个为null → 返回另一个的Bitmap
        /// - 尺寸不匹配 → 返回null
        /// - 正常情况 → 返回按位或合并后的Bitmap
        /// </returns>
        public static Bitmap AddImages(HObject _image1, HObject _image2)
        {
            // 处理 null 的边界情况

            // 情况1：只有 image2 有效 → 直接返回 image2 的 Bitmap
            if (null == _image1 && null != _image2)
            {
                return FrameData.HImageToBitmap(new HImage(_image2));
            }

            // 情况2：只有 image1 有效 → 直接返回 image1 的 Bitmap
            if (null != _image1 && null == _image2)
            {
                return FrameData.HImageToBitmap(new HImage(_image1));
            }

            // 情况3：两个都为空 → 无图可合并
            if (null == _image1 && null == _image2)
            {
                return null;
            }

            // 验证两张图像的尺寸是否一致
            HOperatorSet.GetImageSize(_image1, out HTuple w1, out HTuple h1);
            HOperatorSet.GetImageSize(_image2, out HTuple w2, out HTuple h2);

            if (w1.I != w2.I || h1.I != h2.I)
            {
                LogService.Instance.Warn(
                    $"AddImages: 图像尺寸不匹配 ({w1.I}×{h1.I} vs {w2.I}×{h2.I})，无法合并");
                return null;
            }

            // 执行按位或（OR）合并
            HObject result = null;

            try
            {
                // 核心：Halcon 的 BitOr 算子，逐像素按位或
                HOperatorSet.BitOr(_image1, _image2, out result);

                // 将合并结果转换为 Bitmap 输出
                return FrameData.HImageToBitmap(new HImage(result));
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"AddImages 合并失败: {ex.Message}");
                return null;
            }
            finally
            {
                // 释放 BitOr 产生的中间结果（Bitmap 已经拷贝了数据，安全释放）
                result?.Dispose();
            }
        }


        /// <summary>
        /// Open CV图像合并（取交集）
        /// 取两张二值图的交集：只有两张图都是白色的地方才保留白色
        /// 实现方式：反转→OR→反转 = AND效果
        /// </summary>
        /// <param name="image1">第一张二值图（白色=区域1）</param>
        /// <param name="image2">第二张二值图（白色=区域2）</param>
        /// <returns>AND运算结果（交集）：两张图都是白的地方，结果才是白的</returns>
        public static Image<Gray, byte> MergeZoneImages(Image<Gray, byte> image1, Image<Gray, byte> image2)
        {
            if (null == image1 && null != image2)
            {
                return image2;
            }
            if (null != image1 && null == image2)
            {
                return image1;
            }
            if (null == image1 && null == image2)
            {
                return null;
            }
            if (image1.Width != image2.Width || image1.Height != image2.Height)
            {
                return null;
            }


            Mat mat1 = image1.Mat;
            CvInvoke.BitwiseNot(mat1, mat1);   // 反转：白→黑，黑→白
            Mat mat2 = image2.Mat;
            CvInvoke.BitwiseNot(mat2, mat2);  // 反转
            Mat mergedImg = new Mat();

            //OR运算
            mergedImg = mat1 | mat2;     // 按位或（黑色区域的并集）
            CvInvoke.BitwiseNot(mergedImg, mergedImg);   // 再反转回来

            // 格式转换
            VectorOfMat mergedChannels = new VectorOfMat(mergedImg);
            CvInvoke.Merge(mergedChannels, mergedImg);
            Image<Gray, byte> image = mergedImg.ToImage<Gray, byte>();
            return image;
        }


        /// <summary>
        /// Halcon 图像合并（取交集 / AND 运算）
        /// 取两张二值图的交集：只有两张图都是白色的地方才保留白色
        /// <param name="_image1">第一张灰度/二值图</param>
        /// <param name="_image2">第二张灰度/二值图</param>
        /// <returns>
        /// AND运算结果的 Bitmap（交集）：
        /// - 两者都为null → 返回null
        /// - 一个为null → 返回另一个的Bitmap
        /// - 尺寸不匹配 → 返回null
        /// - 正常情况 → 返回两张图都是白色的区域
        /// </returns>
        public static Bitmap MergeZoneImages(HObject _image1, HObject _image2)
        {
            //处理 null 的边界情况（与 VisionPro 版本逻辑一致）

            // 情况1：只有 image2 有效
            if (null == _image1 && null != _image2)
            {
                return FrameData.HImageToBitmap(new HImage(_image2));
            }

            // 情况2：只有 image1 有效
            if (null != _image1 && null == _image2)
            {
                return FrameData.HImageToBitmap(new HImage(_image1));
            }

            // 情况3：两个都为空
            if (null == _image1 && null == _image2)
            {
                return null;
            }

            // 验证两张图像的尺寸是否一致
            //  AND 运算是逐像素操作，要求尺寸完全一致
            HOperatorSet.GetImageSize(_image1, out HTuple w1, out HTuple h1);
            HOperatorSet.GetImageSize(_image2, out HTuple w2, out HTuple h2);

            if (w1.I != w2.I || h1.I != h2.I)
            {
                LogService.Instance.Warn(
                    $"MergeZoneImages: 图像尺寸不匹配 ({w1.I}×{h1.I} vs {w2.I}×{h2.I})，无法合并");
                return null;
            }

            //执行按位与（AND）合并
            HObject result = null;

            try
            {
                HOperatorSet.BitAnd(_image1, _image2, out result);

                //将合并结果转换为 Bitmap 输出
                return FrameData.HImageToBitmap(new HImage(result));
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"MergeZoneImages 合并失败: {ex.Message}");
                return null;
            }
            finally
            {
                result?.Dispose();
            }
        }
        #endregion

        #region Halcon 彩色叠加（红色/蓝色标记区域）

        /// <summary>
        /// 在灰度背景图上，将二值掩膜指定的区域叠加红色标记
        /// 通道计算：
        ///   R通道 = 原始灰度 + zone × 0.95  ← 红色分量增强
        ///   G通道 = 原始灰度               ← 不变
        ///   B通道 = 原始灰度               ← 不变
        ///   /// </summary>
        public static HImage MergeImagesWithRed(HImage resourceImage, Bitmap binaryImage)
        {
            if (null != resourceImage && null == binaryImage)
            {
                return resourceImage;
            }
            if (null == resourceImage || null == binaryImage)
            {
                return null;
            }

            resourceImage.GetImageSize(out int imgW, out int imgH);
            if (imgW != binaryImage.Width || imgH != binaryImage.Height)
            {
                LogService.Instance.Warn(
                    $"MergeImagesWithRed: 尺寸不匹配 ({imgW}×{imgH} vs {binaryImage.Width}×{binaryImage.Height})");
                return null;
            }

            HObject zoneHObj = null;       // Bitmap → HObject
            HObject zoneScaled = null;     // zone × 0.95
            HObject redChannel = null;     // gray + zoneScaled
            HObject resultObj = null;      // Compose3 结果

            try
            {
                // Bitmap 掩膜 → Halcon 灰度图
                zoneHObj = BitmapToGrayHObject(binaryImage);

                // 缩放掩膜亮度 → zone × 0.95
                HOperatorSet.ScaleImage(zoneHObj, out zoneScaled, 0.95, 0);

                // 红色通道 = 缩放掩膜 + 原始灰度
                HOperatorSet.AddImage(zoneScaled, resourceImage, out redChannel, 1, 0);

                // 合成 RGB 三通道彩色图
                HOperatorSet.Compose3(redChannel,resourceImage, resourceImage, out resultObj);

                return new HImage(resultObj);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"MergeImagesWithRed 失败: {ex.Message}");
                return null;
            }
            finally
            {
                zoneHObj?.Dispose();
                zoneScaled?.Dispose();
                redChannel?.Dispose();
            }
        }


        /// <summary>
        /// 在灰度背景图上，将二值掩膜指定的区域叠加蓝色标记
        /// 通道计算：
        ///   R通道 = 原始灰度               ← 不变
        ///   G通道 = 原始灰度               ← 不变
        ///   B通道 = 原始灰度 + zone × 0.8  ← 蓝色分量增强
        /// </summary>
        public HImage MergeImagesWithBlue(HImage resourceImage, Bitmap binaryImage)
        {
            if (null != resourceImage && null == binaryImage)
            {
                return resourceImage;
            }
            if (null == resourceImage || null == binaryImage)
            {
                return null;
            }

            resourceImage.GetImageSize(out int imgW, out int imgH);
            if (imgW != binaryImage.Width || imgH != binaryImage.Height)
            {
                LogService.Instance.Warn(
                    $"MergeImagesWithBlue: 尺寸不匹配 ({imgW}×{imgH} vs {binaryImage.Width}×{binaryImage.Height})");
                return null;
            }

            HObject zoneHObj = null;
            HObject zoneScaled = null;
            HObject blueChannel = null;
            HObject resultObj = null;

            try
            {
                //Bitmap 掩膜 → Halcon 灰度图
                zoneHObj = BitmapToGrayHObject(binaryImage);

                // 缩放掩膜亮度 → zone × 0.8
                HOperatorSet.ScaleImage(zoneHObj, out zoneScaled, 0.8, 0);

                // 蓝色通道 = 缩放掩膜 + 原始灰度
                HOperatorSet.AddImage(zoneScaled, (HObject)resourceImage, out blueChannel, 1, 0);

                // 合成 RGB 三通道彩色图
                HOperatorSet.Compose3((HObject)resourceImage, (HObject)resourceImage, blueChannel, out resultObj);

                return new HImage(resultObj);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"MergeImagesWithBlue 失败: {ex.Message}");
                return null;
            }
            finally
            {
                zoneHObj?.Dispose();
                zoneScaled?.Dispose();
                blueChannel?.Dispose();
            }
        }


        /// <summary>
        /// 将 Bitmap 转换为 Halcon 灰度 HObject
        /// 返回 HObject 而非 HImage，方便直接传入 HOperatorSet 算子
        /// 
        ///   Bitmap (任意格式)
        ///      │
        ///      │ 8bpp → 直接逐行拷贝
        ///      │ 24/32bpp → BGR → 灰度加权
        ///      ▼
        ///   byte[] (紧密排列的灰度像素)
        ///      │
        ///      │ GenImage1("byte", ...)
        ///      ▼
        ///   HObject (灰度图)
        /// </summary>
        private static HObject BitmapToGrayHObject(Bitmap bitmap)
        {
            if (bitmap == null) return null;

            int w = bitmap.Width;
            int h = bitmap.Height;
            byte[] grayPixels = new byte[w * h];

            int bytesPerPixel = System.Drawing.Image.GetPixelFormatSize(bitmap.PixelFormat) / 8;

            BitmapData bmpData = bitmap.LockBits(
                new Rectangle(0, 0, w, h),
                ImageLockMode.ReadOnly,
                bitmap.PixelFormat);

            try
            {
                if (bytesPerPixel == 1)
                {
                    // ─── 8bpp 灰度（二值掩膜最常见的格式） ───
                    for (int row = 0; row < h; row++)
                    {
                        Marshal.Copy(
                            IntPtr.Add(bmpData.Scan0, row * bmpData.Stride),
                            grayPixels,
                            row * w,
                            w);
                    }
                }
                else
                {
                    // ─── 24bpp / 32bpp → 灰度转换 ───
                    //  Gray = 0.299R + 0.587G + 0.114B
                    byte[] rowData = new byte[bmpData.Stride];

                    for (int row = 0; row < h; row++)
                    {
                        Marshal.Copy(
                            IntPtr.Add(bmpData.Scan0, row * bmpData.Stride),
                            rowData, 0, bmpData.Stride);

                        for (int col = 0; col < w; col++)
                        {
                            int offset = col * bytesPerPixel;
                            byte b = rowData[offset + 0];   // Bitmap 是 BGR 顺序
                            byte g = rowData[offset + 1];
                            byte r = rowData[offset + 2];

                            grayPixels[row * w + col] = (byte)(0.299 * r + 0.587 * g + 0.114 * b);
                        }
                    }
                }
            }
            finally
            {
                bitmap.UnlockBits(bmpData);
            }

            // byte[] → HObject
            GCHandle handle = GCHandle.Alloc(grayPixels, GCHandleType.Pinned);
            try
            {
                HOperatorSet.GenImage1(out HObject hImage, "byte", w, h, handle.AddrOfPinnedObject());
                return hImage;
            }
            finally
            {
                handle.Free();
            }
        }

        #endregion

        #region 图像定位方法（移动、裁剪、融合）
        /// <summary>
        /// 将 Halcon 图像平移到指定位置，放置在指定大小的黑底画布上
        /// 内部复用已有的 MoveImage(x, y, smallImg, ref bigImg) 方法
        /// </summary>
        /// <param name="himage">要移动的 Halcon 灰度图像</param>
        /// <param name="_x">X方向移动像素数，正数=向右</param>
        /// <param name="_y">Y方向移动像素数，正数=向下</param>
        /// <param name="_width">输出画布宽度</param>
        /// <param name="_height">输出画布高度</param>
        /// <returns>平移后的 Bitmap（黑底画布）</returns>
        public static Bitmap MoveImage(HImage himage, int _x, int _y, int _width, int _height)
        {
            if (himage == null) return null;

            // 无需移动 → 直接返回原图
            if (_x == 0 && _y == 0)
            {
                return FrameData.HImageToBitmap(himage);
            }

            HObject bigImg = null;

            try
            {
                // 创建黑底画布
                HOperatorSet.GenImageConst(out bigImg, "byte", _width, _height);

                //复用已有的 MoveImage 方法，把小图贴到大画布上
                MoveImage(_x, _y, himage, ref bigImg);

                //转换为 Bitmap 输出
                return FrameData.HImageToBitmap(new HImage(bigImg));
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"MoveImage 失败: {ex.Message}");
                return null;
            }
            finally
            {
                bigImg?.Dispose();
            }
        }


        /// <summary>
        /// Halcon 裁剪 ROI 区域内容图像
        /// </summary>
        /// <param name="hImage">要裁剪的大图</param>
        /// <param name="roi">绘图对象（支持：矩形、旋转矩形、圆、椭圆、轮廓）</param>
        /// <returns>裁剪出的小图。hImage 或 roi 为 null → 返回 null</returns>
        public static HImage CropImage(HImage hImage, HDrawingObject roi)
        {
            if (hImage == null || roi == null)
                return null;

            HObject region = new HObject();
            HObject reducedImage = new HObject();

            try
            {
                // ========== 1. 获取绘图对象类型 ==========
                string type = roi.GetDrawingObjectParams("type").S;

                // ========== 2. 根据类型生成对应的 Region ==========
                switch (type)
                {
                    // ---------- 矩形 (axis-aligned rectangle) ----------
                    case "rectangle1":
                        {
                            // 取参数并取整（与原 VisionPro 版 GetRegionSize_Round 保持一致）
                            int row1 = (int)Math.Round(roi.GetDrawingObjectParams("row1").D);
                            int col1 = (int)Math.Round(roi.GetDrawingObjectParams("column1").D);
                            int row2 = (int)Math.Round(roi.GetDrawingObjectParams("row2").D);
                            int col2 = (int)Math.Round(roi.GetDrawingObjectParams("column2").D);

                           
                            HOperatorSet.GenRectangle1(out region, row1, col1, row2, col2);
                            break;
                        }

                    // ---------- 旋转矩形 (oriented rectangle) ----------
                    case "rectangle2":
                        {
                            double row = roi.GetDrawingObjectParams("row").D;
                            double col = roi.GetDrawingObjectParams("column").D;
                            double phi = roi.GetDrawingObjectParams("phi").D;
                            double len1 = roi.GetDrawingObjectParams("length1").D;
                            double len2 = roi.GetDrawingObjectParams("length2").D;

                            HOperatorSet.GenRectangle2(out region, row, col, phi, len1, len2);
                            break;
                        }

                    // ---------- 圆 ----------
                    case "circle":
                        {
                            double row = roi.GetDrawingObjectParams("row").D;
                            double col = roi.GetDrawingObjectParams("column").D;
                            double radius = roi.GetDrawingObjectParams("radius").D;

                            HOperatorSet.GenCircle(out region, row, col, radius);
                            break;
                        }

                    // ---------- 椭圆 ----------
                    case "ellipse":
                        {
                            double row = roi.GetDrawingObjectParams("row").D;
                            double col = roi.GetDrawingObjectParams("column").D;
                            double phi = roi.GetDrawingObjectParams("phi").D;
                            double radius1 = roi.GetDrawingObjectParams("radius1").D;
                            double radius2 = roi.GetDrawingObjectParams("radius2").D;

                            HOperatorSet.GenEllipse(out region,row, col, phi, radius1, radius2);
                            break;
                        }

                    // ---------- 轮廓 (XLD Contour) ----------
                    case "xld_contour":
                        {
                            HTuple rows = roi.GetDrawingObjectParams("row");
                            HTuple cols = roi.GetDrawingObjectParams("column");

                            // 用轮廓点生成多边形 XLD，再转为填充区域
                            HXLDCont contour = new HXLDCont();
                            try
                            {
                                contour.GenContourPolygonXld(rows, cols);
                                // "filled" = 轮廓内部全部填充为 Region
                                region = contour.GenRegionContourXld("filled");
                            }
                            finally
                            {
                                contour.Dispose();
                            }
                            break;
                        }

                    default:
                        throw new NotSupportedException(
                            $"不支持的 ROI 类型: {type}（仅支持 rectangle1/rectangle2/circle/ellipse/xld_contour）");
                }

                // ========== 3. 限定图像域 → 裁剪 ==========
                // ReduceDomain: 把图像的有效域限制为 region
                // CropDomain:   按有效域的最小外接矩形裁剪出小图
                HOperatorSet.ReduceDomain(hImage, region, out reducedImage);
                HOperatorSet.CropDomain(reducedImage, out HObject imagePart);
                return (HImage)imagePart;
            }
            finally
            {
                // ========== 4. 释放中间资源 ==========
                reducedImage?.Dispose();
                region?.Dispose();
            }
        }

        /// <summary>
        /// HImage 把小图贴到大黑底图上
        /// </summary>
        /// <param name="grayImage">要贴进去的小图</param>
        /// <param name="x">小图贴到大图的X坐标（距左边多少像素）</param>
        /// <param name="y">小图贴到大图的Y坐标（距上边多少像素）</param>
        /// <param name="width">大图的宽度（会创建width×height的黑底画布）</param>
        /// <param name="height">大图的高度</param>
        /// <returns>大图（HImage）：黑底+小图在(_x,_y)位置</returns>
        public HObject ImgFusion(HImage grayImage, int x, int y, int width, int height)
        {
            HTuple imageWidth = new HTuple(), imageHeight = new HTuple();
            HOperatorSet.GetImageSize(grayImage, out imageWidth, out imageHeight);
            if (x > imageWidth || y > imageHeight)
            {
                return grayImage;
            }

            // 创建目标大小的黑底图（全部是0=黑色）
            Image<Gray, byte> bigImg = new Image<Gray, byte>(width, height);

            // 原图转EmguCV格式
            Image<Gray, byte> smallImg = FrameData.HImageToEmguGray(grayImage);

            //把小图贴到大图的(_x, _y)位置（用ROI方式）
            MergeImages(x, y, smallImg, ref bigImg);

            // 转回 Himage 格式返回
            return FrameData.EmguGrayToHImage(bigImg);
        }

        /// <summary>
        /// Open CV 把小图贴到大黑底图上
        /// </summary>
        /// <param name="smallImg">要贴的小图（OpenCV格式）</param>
        /// <param name="_x">贴到大图的X位置</param>
        /// <param name="_y">贴到大图的Y位置</param>
        /// <param name="width">大图宽度</param>
        /// <param name="height">大图高度</param>
        /// <returns>黑底大图+小图在指定位置</returns>
        public Image<Gray, byte> ImgFusion(Image<Gray, byte> smallImg, int _x, int _y, int width, int height)
        {
            if (_x > smallImg.Width || _y > smallImg.Height)
            {
                return smallImg;
            }
            // 创建黑底大图
            Image<Gray, byte> bigImg = new Image<Gray, byte>(width, height);

            // 把小图贴到大图
            MergeImages(_x, _y, smallImg, ref bigImg);

            return bigImg;
        }
        #endregion

        #region 组合业务
        /// <summary>
        /// 把白色变成浅灰色
        /// </summary>
        /// <param name="binaryImage">二值图。白色(255)的像素会被改成浅灰(50)，黑色(0)不变</param>
        /// <returns>修改后的图</returns>
        public Image<Gray, byte> ConvertToMiddle(Image<Gray, byte> binaryImage)
        {
            // 获取图像的宽度和高度
            int imageWidth = binaryImage.Width;
            int imageHeight = binaryImage.Height;
            // 定义并行化的块大小
            int blockSize = 1000; // 可根据图像大小和计算资源进行调整

            // Parallel.For：多线程并行处理
            // 把图像分成多个1000行的块，每个块由不同CPU核心处理
            Parallel.For(0, imageHeight / blockSize, i =>
            {
                // 计算当前块的起始行
                int startY = i * blockSize;

                // 遍历当前块的每一行
                for (int y = startY; y < startY + blockSize && y < imageHeight; y++)
                {
                    // 遍历每一列
                    for (int x = 0; x < imageWidth; x++)
                    {
                        // 如果像素是白色(255)，改成浅灰(50)
                        if (binaryImage.Data[y, x, 0] == 255)
                        {
                            binaryImage.Data[y, x, 0] = 50;
                        }
                        // 黑色(0)保持不变
                    }
                }
            });

            // 处理余下的行（不足1000行的尾巴）
            // 例如：图像高2500，前面处理了0-999和1000-1999，这里处理2000-2499
            for (int y = (imageHeight / blockSize) * blockSize; y < imageHeight; y++)
            {
                for (int x = 0; x < imageWidth; x++)
                {
                    if (binaryImage.Data[y, x, 0] == 255)
                    {
                        binaryImage.Data[y, x, 0] = 50;
                    }
                }
            }
            return binaryImage;
        }


        /// <summary>
        /// Open CV 格式画图
        /// 把所有ZoneMap区域画成二值图
        /// </summary>
        /// <param name="_width"> 要创建的画布宽度（通常=Golden图的宽度）</param>
        /// <param name="_height">要创建的画布高度（通常=Golden图的高度）</param>
        /// <param name="_zoneMapList">区域列表：每个ZoneMap包含一个RegionFOV（形状对象），定义了一个检测区域的位置和大小</param>
        /// <returns>二值掩膜图：黑底画布上，所有ZoneMap定义的区域被填充为白色</returns>
        public static Image<Gray, byte> UpdateImg(int _width, int _height, ObservableCollection<ZoneMap> _zoneMapList)
        {
            Image<Gray, byte> emguImage = null;
            if (_width <= 0 || _height <= 0) return emguImage;

            if (_zoneMapList != null)
            {
                try
                {
                    // 创建黑底灰度图（像素0）
                    emguImage = new Image<Gray, byte>(_width, _height);
                    foreach (var item in _zoneMapList)
                    {
                        // 关键：把ZoneMap里的RegionFOV（实际是各种CogXXX形状）转成统一的CogPolygon
                        var shape = ConvertToPolygon(item.RegionFOV);
                        if (null != shape)
                        {
                            // 关键：把统一的CogPolygon画到Open CV二值图上（填充白色）
                            ConvertBinaryImgFromPolygon(shape, ref emguImage);
                            continue;
                        }
                    }
                }
                catch (Exception e)
                {
                    System.Diagnostics.Debug.WriteLine(e.Message);
                }
            }
            return emguImage;
        }


        /// <summary>
        ///  Halcon 格式 画图
        ///  把所有ZoneMap区域画成二值图
        /// </summary>
        /// <param name="grayImage">参考图像（只用它的宽高来创建画布，不用它的像素内容）</param>
        /// <param name="zoneMapList">区域列表：每个ZoneMap包含一个RegionFOV（形状对象），定义了一个检测区域的位置和大小</param>
        /// <returns>二值掩膜图：黑底画布上，所有ZoneMap定义的区域被填充为白色</returns>
        public static HImage UpdateImg(HImage grayImage, ObservableCollection<ZoneMap> zoneMapList)
        {
            HImage hImg = new HImage();
            HTuple imgWidth = new HTuple(), imgHeight = new HTuple();
            if (grayImage == null)
            {
                return hImg;
            }


            if (zoneMapList  != null)
            {
                try
                {
                    HOperatorSet.GetImageSize(grayImage, out imgWidth, out imgHeight);
                    // 使用Open CV创建黑底灰度图（像素0）
                    Image<Gray, byte> emguImage = new Image<Gray, byte>(imgWidth, imgHeight);

                    // 遍历所有ZoneMap，画白色区域
                    foreach (var item in zoneMapList)
                    {
                        var shape = ConvertToPolygon(item.RegionFOV);
                        if (null != shape)
                        {
                            ConvertBinaryImgFromPolygon(shape, ref emguImage);
                            continue;
                        }
                    }

                    hImg = FrameData.EmguGrayToHImage(emguImage);

                }
                catch (Exception ex)
                {
                    LogService.Instance.Error(ex.ToString());
                }
            }

            return hImg;
        }


        /// <summary>
        /// 区域合并  把对位的所有区域都转换成 二值化区域
        /// </summary>
        /// <param name="grayImage">参考图像（只用它的宽高来创建画布，不用它的像素内容）</param>
        /// <param name="roiItems">交互图形集合：用户在界面上画的各种可拖拽形状（矩形框、圆形框等）</param>
        /// <returns>二值掩膜图：所有图形区域=白色，其余=黑色</returns>
        public static Image<Gray, byte> UpdateBinaryImg(HImage grayImage, ObservableCollection<RoiItem> roiItems)
        {
            Image<Gray, byte> emguImage = null;
            HTuple imgWidth = new HTuple(),imgHeight = new HTuple();
            if (grayImage == null)
            {
                return emguImage;
            }
            if (roiItems  != null)
            {
                try
                {
                    HOperatorSet.GetImageSize(grayImage,out imgWidth,out imgHeight);
                    // 创建黑底画布
                    emguImage = new Image<Gray, byte>(imgWidth, imgHeight);

                    // 遍历所有交互图形（矩形、圆形等）
                    foreach (var roiItem in roiItems)
                    {
                        var shape = ConvertToPolygon(roiItem);
                        if (shape != null)
                        {
                            // 画到图上
                            ConvertBinaryImgFromPolygon(shape, ref emguImage);
                            continue;
                        }
                    }
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error(ex.ToString());
                }
            }
            return emguImage;
        }
        #endregion
    }
}
