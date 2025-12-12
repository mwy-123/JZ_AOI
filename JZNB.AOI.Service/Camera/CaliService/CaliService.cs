using HalconDotNet;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Camera.CaliService
{
    /// <summary>
    /// 像素尺寸标定服务实现
    /// </summary>
    public class CaliService : ICaliService
    {
        private const string LogSource = "PixelSizeCalibration";

        #region 模板创建与匹配

        /// <summary>
        /// 创建形状模板 - 使用高精度设置
        /// </summary>
        public bool CreateShapeModel(HObject image, HObject region, CaliMode caliMode)
        {
            try
            {
                // 验证输入
                if (image == null || region == null || caliMode == null)
                {
                    LogService.Instance.Error("创建模板失败：输入参数无效", LogSource);
                    return false;
                }

                // 如果之前有模板，先清除
                if (caliMode.ShapeModelID != null && caliMode.ShapeModelID.Length > 0)
                {
                    try
                    {
                        HOperatorSet.ClearShapeModel(caliMode.ShapeModelID);
                    }
                    catch { }
                }

                // 转换为灰度图（如果是彩色图）
                HOperatorSet.CountChannels(image, out HTuple channels);
                HObject grayImage;
                if (channels.I > 1)
                {
                    HOperatorSet.Rgb1ToGray(image, out grayImage);
                }
                else
                {
                    grayImage = image.Clone();
                }

                // 裁剪ROI区域
                HOperatorSet.ReduceDomain(grayImage, region, out HObject imageReduced);

                // 获取区域中心作为模板原点
                HOperatorSet.AreaCenter(region, out HTuple area, out HTuple centerRow, out HTuple centerCol);
                caliMode.PatternCenterRow = centerRow.D;
                caliMode.PatternCenterCol = centerCol.D;

                // 创建形状模板 - 使用高精度参数
                // NumLevels: 金字塔层数，"auto"自动选择
                // AngleStart/AngleExtent: 角度范围，这里限制小范围以提高精度
                // AngleStep: 角度步长，"auto"自动选择
                // Optimization: "none"不优化以保持精度
                // Metric: "use_polarity"使用极性，提高精度
                // Contrast: 对比度阈值
                // MinContrast: 最小对比度
                HOperatorSet.CreateShapeModel(
                    imageReduced,
                    "auto",           // NumLevels - 自动金字塔层数
                    -0.1,             // AngleStart - 起始角度(rad) ≈ -5.7°
                    0.2,              // AngleExtent - 角度范围(rad) ≈ 11.4°
                    "auto",           // AngleStep - 角度步长
                    "none",           // Optimization - 不优化，保持精度
                    "use_polarity",   // Metric - 使用极性
                    "auto",           // Contrast - 自动对比度
                    "auto",           // MinContrast - 自动最小对比度
                    out HTuple modelId);

                caliMode.ShapeModelID = modelId;
                caliMode.IsPatternTrained = true;
                caliMode.TrainImage = grayImage.Clone();
                caliMode.TrainRegion = region.Clone();
                caliMode.PatternAngle = 0;

                // 清除临时对象
                imageReduced.Dispose();

                LogService.Instance.Info($"形状模板创建成功，模板ID: {modelId.I}，中心: ({centerRow.D:F2}, {centerCol.D:F2})", LogSource);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"创建形状模板失败: {ex.Message}", LogSource);
                caliMode.IsPatternTrained = false;
                return false;
            }
        }

        /// <summary>
        /// 执行模板匹配 - 亚像素精度
        /// </summary>
        public bool FindShapeModel(HObject image, CaliMode caliMode,
            out double row, out double col, out double angle, out double score)
        {
            row = col = angle = score = 0;

            try
            {
                if (!caliMode.IsPatternTrained || caliMode.ShapeModelID == null)
                {
                    LogService.Instance.Error("模板未训练，无法执行匹配", LogSource);
                    return false;
                }

                // 转换为灰度图
                HOperatorSet.CountChannels(image, out HTuple channels);
                HObject grayImage;
                if (channels.I > 1)
                {
                    HOperatorSet.Rgb1ToGray(image, out grayImage);
                }
                else
                {
                    grayImage = image.Clone();
                }

                // 执行形状匹配 - 使用亚像素精度
                // MinScore: 最小匹配分数，设置较高以确保精度
                // NumMatches: 最多找1个匹配
                // MaxOverlap: 最大重叠，0表示不允许重叠
                // SubPixel: "least_squares_high" 使用最高精度的最小二乘亚像素定位
                // NumLevels: 0表示使用创建时的层数
                // Greediness: 贪婪度，0.9表示较高贪婪度加速搜索
                HOperatorSet.FindShapeModel(
                    grayImage,
                    caliMode.ShapeModelID,
                    -0.1,                    // AngleStart
                    0.2,                     // AngleExtent  
                    0.7,                     // MinScore - 最小匹配分数
                    1,                       // NumMatches - 最多1个匹配
                    0,                       // MaxOverlap
                    "least_squares_high",   // SubPixel - 最高精度亚像素
                    0,                       // NumLevels - 使用所有层
                    0.9,                     // Greediness
                    out HTuple rowResult,
                    out HTuple colResult,
                    out HTuple angleResult,
                    out HTuple scoreResult);

                grayImage.Dispose();

                if (rowResult.Length > 0 && scoreResult.D > 0.7)
                {
                    row = rowResult.D;
                    col = colResult.D;
                    angle = angleResult.D;
                    score = scoreResult.D;

                    LogService.Instance.Debug($"模板匹配成功: Row={row:F4}, Col={col:F4}, Angle={angle:F6}, Score={score:F4}", LogSource);
                    return true;
                }
                else
                {
                    LogService.Instance.Warn("模板匹配失败：未找到有效匹配", LogSource);
                    return false;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"模板匹配异常: {ex.Message}", LogSource);
                return false;
            }
        }

        #endregion

        #region 像素尺寸计算

        /// <summary>
        /// 计算像素尺寸 - 使用仿射变换 + 误差分析
        /// </summary>
        public PixelSizeCaliResult CalculatePixelSize(CaliMode caliMode)
        {
            var result = new PixelSizeCaliResult();

            try
            {
                int n = caliMode.PointCount;
                if (n < 4)
                {
                    result.Success = false;
                    result.ErrorMessage = $"标定点数量不足，需要至少4个点，当前: {n}";
                    LogService.Instance.Error(result.ErrorMessage, LogSource);
                    return result;
                }

                // 转换为HTuple
                HTuple pixelRows = new HTuple(caliMode.PixelYList.ToArray());  // Row = Y
                HTuple pixelCols = new HTuple(caliMode.PixelXList.ToArray());  // Col = X
                HTuple worldX = new HTuple(caliMode.WorldXList.ToArray());
                HTuple worldY = new HTuple(caliMode.WorldYList.ToArray());

                // 计算仿射变换矩阵：像素坐标 -> 世界坐标
                // 使用 vector_to_hom_mat2d 计算最佳拟合的仿射变换
                HOperatorSet.VectorToHomMat2d(
                    pixelCols,      // 像素X (Col)
                    pixelRows,      // 像素Y (Row)
                    worldX,         // 世界X
                    worldY,         // 世界Y
                    out HTuple homMat2D);

                caliMode.HomMat2D = homMat2D;

                // 计算逆变换矩阵：世界坐标 -> 像素坐标
                HOperatorSet.HomMat2dInvert(homMat2D, out HTuple homMat2DInverse);
                caliMode.HomMat2DInverse = homMat2DInverse;

                // 提取变换参数
                // 仿射变换矩阵格式: [a, b, tx, c, d, ty]
                // | a  b  tx |   | ScaleX*cos  -ScaleY*sin  tx |
                // | c  d  ty | = | ScaleX*sin   ScaleY*cos  ty |
                // | 0  0  1  |   | 0            0           1  |
                double a = homMat2D[0].D;  // ScaleX * cos(θ)
                double b = homMat2D[1].D;  // -ScaleY * sin(θ)
                double c = homMat2D[3].D;  // ScaleX * sin(θ)
                double d = homMat2D[4].D;  // ScaleY * cos(θ)

                // 计算像素尺寸（缩放因子）
                // ScaleX = sqrt(a² + c²)
                // ScaleY = sqrt(b² + d²)
                result.PixelSizeX = Math.Sqrt(a * a + c * c);
                result.PixelSizeY = Math.Sqrt(b * b + d * d);

                // 计算旋转角度
                // θ = atan2(c, a) 或 atan2(-b, d)
                result.RotationDeg = Math.Atan2(c, a) * 180.0 / Math.PI;

                // 保存变换矩阵
                result.HomMat2D = new double[6];
                for (int i = 0; i < 6; i++)
                {
                    result.HomMat2D[i] = homMat2D[i].D;
                }

                // 计算误差统计
                CalculateCalibrationErrors(caliMode, homMat2D, result);

                result.PointCount = n;
                result.Success = true;
                caliMode.IsCalibrated = true;

                LogService.Instance.Info($"像素尺寸标定完成: PixelSizeX={result.PixelSizeX:F8} mm, " +
                    $"PixelSizeY={result.PixelSizeY:F8} mm, Rotation={result.RotationDeg:F4}°, " +
                    $"RMS={result.RmsError:F4} pixel, 点数={n}", LogSource);

                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = $"计算像素尺寸失败: {ex.Message}";
                LogService.Instance.Error(result.ErrorMessage, LogSource);
                return result;
            }
        }

        /// <summary>
        /// 计算标定误差
        /// </summary>
        private void CalculateCalibrationErrors(CaliMode caliMode, HTuple homMat2D,
            PixelSizeCaliResult result)
        {
            try
            {
                double sumSquaredError = 0;
                double maxError = 0;
                int n = caliMode.PointCount;

                // 计算逆变换矩阵
                HOperatorSet.HomMat2dInvert(homMat2D, out HTuple invMat);

                for (int i = 0; i < n; i++)
                {
                    // 使用变换矩阵将像素坐标转换为世界坐标
                    HOperatorSet.AffineTransPoint2d(
                        homMat2D,
                        caliMode.PixelXList[i],  // Col
                        caliMode.PixelYList[i],  // Row
                        out HTuple calcWorldX,
                        out HTuple calcWorldY);

                    // 计算世界坐标误差
                    double errorWorldX = calcWorldX.D - caliMode.WorldXList[i];
                    double errorWorldY = calcWorldY.D - caliMode.WorldYList[i];

                    // 将世界坐标误差转换回像素误差
                    // 使用逆变换计算像素空间中的误差
                    double errorPixel = Math.Sqrt(
                        Math.Pow(errorWorldX / result.PixelSizeX, 2) +
                        Math.Pow(errorWorldY / result.PixelSizeY, 2));

                    sumSquaredError += errorPixel * errorPixel;
                    maxError = Math.Max(maxError, errorPixel);
                }

                result.RmsError = Math.Sqrt(sumSquaredError / n);
                result.MaxError = maxError;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"计算标定误差时出错: {ex.Message}", LogSource);
                result.RmsError = -1;
                result.MaxError = -1;
            }
        }

        #endregion

        #region 坐标转换

        /// <summary>
        /// 像素坐标转世界坐标
        /// </summary>
        public Task<(double worldX, double worldY)> PixelToWorld(
            double pixelRow, double pixelCol, CaliMode caliMode)
        {
            return Task.Run(() =>
            {
                if (!caliMode.IsCalibrated || caliMode.HomMat2D == null)
                {
                    throw new InvalidOperationException("标定未完成");
                }

                HOperatorSet.AffineTransPoint2d(
                    caliMode.HomMat2D,
                    pixelCol,  // X = Col
                    pixelRow,  // Y = Row
                    out HTuple worldX,
                    out HTuple worldY);

                return (worldX.D, worldY.D);
            });
        }

        /// <summary>
        /// 世界坐标转像素坐标
        /// </summary>
        public Task<(double pixelRow, double pixelCol)> WorldToPixel(
            double worldX, double worldY, CaliMode caliMode)
        {
            return Task.Run(() =>
            {
                if (!caliMode.IsCalibrated || caliMode.HomMat2DInverse == null)
                {
                    throw new InvalidOperationException("标定未完成");
                }

                HOperatorSet.AffineTransPoint2d(
                    caliMode.HomMat2DInverse,
                    worldX,
                    worldY,
                    out HTuple pixelCol,
                    out HTuple pixelRow);

                return (pixelRow.D, pixelCol.D);
            });
        }

        #endregion
    }
}
