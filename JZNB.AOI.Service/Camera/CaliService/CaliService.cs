using HalconDotNet;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.RotationCenterCali;

namespace JZNB.AOI.Service.Camera.CaliService
{
    /// <summary>
    /// 标定服务实现 - 包含像素尺寸标定和旋转中心标定
    /// </summary>
    public class CaliService : ICaliService
    {
        private const string LogSource = "CaliService";

        #region 像素尺寸标定

        /// <summary>
        /// 创建形状模板 - 使用高精度设置
        /// </summary>
        public bool CreateShapeModel(HObject image, HObject region, CaliMode caliMode)
        {
            try
            {
                if (image == null || region == null || caliMode == null)
                {
                    LogService.Instance.Error("创建模板失败：输入参数无效", LogSource);
                    return false;
                }

                if (caliMode.ShapeModelID != null && caliMode.ShapeModelID.Length > 0)
                {
                    try { HOperatorSet.ClearShapeModel(caliMode.ShapeModelID); } catch { }
                }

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

                HOperatorSet.ReduceDomain(grayImage, region, out HObject imageReduced);
                HOperatorSet.AreaCenter(region, out HTuple area, out HTuple centerRow, out HTuple centerCol);
                caliMode.PatternCenterRow = centerRow.D;
                caliMode.PatternCenterCol = centerCol.D;

                HOperatorSet.CreateShapeModel(
                    imageReduced,
                    "auto",
                    -0.1,
                    0.2,
                    "auto",
                    "none",
                    "use_polarity",
                    "auto",
                    "auto",
                    out HTuple modelId);

                caliMode.ShapeModelID = modelId;
                caliMode.IsPatternTrained = true;
                caliMode.TrainImage = grayImage.Clone();
                caliMode.TrainRegion = region.Clone();
                caliMode.PatternAngle = 0;

                imageReduced.Dispose();

                LogService.Instance.Info($"形状模板创建成功，模板ID: {modelId}，中心: ({centerRow}, {centerCol})", LogSource);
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

                HOperatorSet.FindShapeModel(
                    grayImage,
                    caliMode.ShapeModelID,
                    -0.1,
                    0.2,
                    0.7,
                    1,
                    0,
                    "least_squares_high",
                    0,
                    0.9,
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

                    LogService.Instance.Debug($"模板匹配成功: Row={row:F4}, Col={col:F4}, Score={score:F4}", LogSource);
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

        /// <summary>
        /// 计算像素尺寸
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

                HTuple pixelRows = new HTuple(caliMode.PixelYList.ToArray());
                HTuple pixelCols = new HTuple(caliMode.PixelXList.ToArray());
                HTuple worldX = new HTuple(caliMode.WorldXList.ToArray());
                HTuple worldY = new HTuple(caliMode.WorldYList.ToArray());

                HOperatorSet.VectorToHomMat2d(
                    pixelCols,
                    pixelRows,
                    worldX,
                    worldY,
                    out HTuple homMat2D);

                caliMode.HomMat2D = homMat2D;

                HOperatorSet.HomMat2dInvert(homMat2D, out HTuple homMat2DInverse);
                caliMode.HomMat2DInverse = homMat2DInverse;

                double a = homMat2D[0].D;
                double b = homMat2D[1].D;
                double c = homMat2D[3].D;
                double d = homMat2D[4].D;

                result.PixelSizeX = Math.Sqrt(a * a + c * c);
                result.PixelSizeY = Math.Sqrt(b * b + d * d);
                result.RotationDeg = Math.Atan2(c, a) * 180.0 / Math.PI;

                result.HomMat2D = new double[6];
                for (int i = 0; i < 6; i++)
                {
                    result.HomMat2D[i] = homMat2D[i].D;
                }

                CalculateCalibrationErrors(caliMode, homMat2D, result);

                result.PointCount = n;
                result.Success = true;
                caliMode.IsCalibrated = true;

                LogService.Instance.Info($"像素尺寸标定完成: PixelSizeX={result.PixelSizeX:F8} mm, " +
                    $"PixelSizeY={result.PixelSizeY:F8} mm, RMS={result.RmsError:F4} pixel", LogSource);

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

        private void CalculateCalibrationErrors(CaliMode caliMode, HTuple homMat2D, PixelSizeCaliResult result)
        {
            try
            {
                double sumSquaredError = 0;
                double maxError = 0;
                int n = caliMode.PointCount;

                HOperatorSet.HomMat2dInvert(homMat2D, out HTuple invMat);

                for (int i = 0; i < n; i++)
                {
                    HOperatorSet.AffineTransPoint2d(
                        homMat2D,
                        caliMode.PixelXList[i],
                        caliMode.PixelYList[i],
                        out HTuple calcWorldX,
                        out HTuple calcWorldY);

                    double errorWorldX = calcWorldX.D - caliMode.WorldXList[i];
                    double errorWorldY = calcWorldY.D - caliMode.WorldYList[i];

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
                    pixelCol,
                    pixelRow,
                    out HTuple worldX,
                    out HTuple worldY);

                return (worldX.D, worldY.D);
            });
        }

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

        #region 旋转中心标定

        /// <summary>
        /// 创建旋转中心标定模板
        /// </summary>
        public bool CreateRotationCenterPattern(HObject image, HObject region, RotationCenterCaliMode caliMode)
        {
            try
            {
                if (image == null || region == null || caliMode == null)
                {
                    LogService.Instance.Error("创建旋转中心模板失败：输入参数无效", LogSource);
                    return false;
                }

                // 清除之前的模板
                if (caliMode.ShapeModelID != null && caliMode.ShapeModelID.Length > 0)
                {
                    try { HOperatorSet.ClearShapeModel(caliMode.ShapeModelID); } catch { }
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

                // 裁剪ROI区域
                HOperatorSet.ReduceDomain(grayImage, region, out HObject imageReduced);

                // 获取区域中心
                HOperatorSet.AreaCenter(region, out HTuple area, out HTuple centerRow, out HTuple centerCol);
                caliMode.PatternCenterRow = centerRow.D;
                caliMode.PatternCenterCol = centerCol.D;

                // 创建形状模板 - 旋转中心标定需要支持较大的角度范围
                // 因为R轴旋转后，特征点在图像中的方向可能会变化
                HOperatorSet.CreateShapeModel(
                    imageReduced,
                    "auto",           // NumLevels
                    -Math.PI,         // AngleStart - 支持-180°
                    2 * Math.PI,      // AngleExtent - 支持360°范围
                    "auto",           // AngleStep
                    "none",           // Optimization
                    "use_polarity",   // Metric
                    "auto",           // Contrast
                    "auto",           // MinContrast
                    out HTuple modelId);

                caliMode.ShapeModelID = modelId;
                caliMode.IsPatternTrained = true;
                caliMode.TrainImage = grayImage.Clone();
                caliMode.TrainRegion = region.Clone();

                imageReduced.Dispose();

                LogService.Instance.Info($"旋转中心模板创建成功，模板ID: {modelId}，中心: ({centerRow:F2}, {centerCol:F2})", LogSource);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"创建旋转中心模板失败: {ex.Message}", LogSource);
                caliMode.IsPatternTrained = false;
                return false;
            }
        }

        /// <summary>
        /// 查找旋转中心标定模板
        /// </summary>
        public bool FindRotationCenterPattern(HObject image, RotationCenterCaliMode caliMode,
            out double row, out double col, out double angle, out double score)
        {
            row = col = angle = score = 0;

            try
            {
                if (!caliMode.IsPatternTrained || caliMode.ShapeModelID == null)
                {
                    LogService.Instance.Error("旋转中心模板未训练，无法执行匹配", LogSource);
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

                // 执行形状匹配 - 支持全角度范围
                HOperatorSet.FindShapeModel(
                    grayImage,
                    caliMode.ShapeModelID,
                    -Math.PI,             // AngleStart
                    2 * Math.PI,          // AngleExtent
                    0.6,                  // MinScore - 适当降低以适应旋转后的变化
                    1,                    // NumMatches
                    0,                    // MaxOverlap
                    "least_squares_high", // SubPixel
                    0,                    // NumLevels
                    0.9,                  // Greediness
                    out HTuple rowResult,
                    out HTuple colResult,
                    out HTuple angleResult,
                    out HTuple scoreResult);

                grayImage.Dispose();

                if (rowResult.Length > 0 && scoreResult.D > 0.6)
                {
                    row = rowResult.D;
                    col = colResult.D;
                    angle = angleResult.D;
                    score = scoreResult.D;

                    LogService.Instance.Debug($"旋转中心模板匹配成功: Row={row:F4}, Col={col:F4}, Angle={angle * 180 / Math.PI:F2}°, Score={score:F4}", LogSource);
                    return true;
                }
                else
                {
                    LogService.Instance.Warn("旋转中心模板匹配失败：未找到有效匹配", LogSource);
                    return false;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"旋转中心模板匹配异常: {ex.Message}", LogSource);
                return false;
            }
        }

        /// <summary>
        /// 计算旋转中心 - 使用最小二乘圆拟合
        /// </summary>
        public RotationCenterCaliResult CalculateRotationCenter(
            RotationCenterCaliMode caliMode,
            int imageWidth, int imageHeight,
            double pixelSizeX, double pixelSizeY)
        {
            var result = new RotationCenterCaliResult();

            try
            {
                int n = caliMode.PointCount;

                // 至少需要3个点才能拟合圆
                if (n < 3)
                {
                    result.Success = false;
                    result.ErrorMessage = $"标定点数量不足，需要至少3个点，当前: {n}";
                    LogService.Instance.Error(result.ErrorMessage, LogSource);
                    return result;
                }

                // 使用Halcon进行圆拟合
                HTuple rows = new HTuple(caliMode.PixelRows.ToArray());
                HTuple cols = new HTuple(caliMode.PixelCols.ToArray());

                // 方法1: 使用 gen_contour_polygon_xld + fit_circle_contour_xld
                HOperatorSet.GenContourPolygonXld(out HObject contour, rows, cols);

                HOperatorSet.FitCircleContourXld(
                    contour,
                    "algebraic",    // Algorithm: algebraic (代数方法) 或 "geometric" (几何方法)
                    -1,             // MaxNumPoints: -1表示使用所有点
                    0,              // MaxClosureDist: 不闭合
                    0,              // ClippingEndPoints: 不裁剪端点
                    3,              // Iterations: 迭代次数
                    2,              // ClippingFactor: 裁剪因子
                    out HTuple centerRow,
                    out HTuple centerCol,
                    out HTuple radius,
                    out HTuple startPhi,
                    out HTuple endPhi,
                    out HTuple pointOrder);

                contour.Dispose();

                // 检查拟合结果
                if (centerRow.Length == 0 || radius.D <= 0)
                {
                    // 如果Halcon拟合失败，使用自定义的最小二乘法
                    LogService.Instance.Warn("Halcon圆拟合失败，尝试使用最小二乘法", LogSource);

                    var lsResult = FitCircleLeastSquares(
                        caliMode.PixelCols.ToArray(),
                        caliMode.PixelRows.ToArray());

                    if (!lsResult.success)
                    {
                        result.Success = false;
                        result.ErrorMessage = "圆拟合失败：点分布可能接近共线";
                        return result;
                    }

                    result.CenterCol = lsResult.centerX;
                    result.CenterRow = lsResult.centerY;
                    result.FitRadius = lsResult.radius;
                }
                else
                {
                    result.CenterRow = centerRow.D;
                    result.CenterCol = centerCol.D;
                    result.FitRadius = radius.D;
                }

                // 计算拟合误差
                CalculateRotationCenterErrors(caliMode, result);

                // 计算相对于图像中心的偏移 (mm)
                double imageCenterCol = imageWidth / 2.0;
                double imageCenterRow = imageHeight / 2.0;

                result.OffsetX = (result.CenterCol - imageCenterCol) * pixelSizeX;
                result.OffsetY = (result.CenterRow - imageCenterRow) * pixelSizeY;
                result.FitRadiusMm = result.FitRadius * (pixelSizeX + pixelSizeY) / 2.0;

                // 保存标定参数
                result.StartAngle = caliMode.StartAngle;
                result.EndAngle = caliMode.EndAngle;
                result.AngleStep = caliMode.AngleStep;
                result.PixelSizeX = pixelSizeX;
                result.PixelSizeY = pixelSizeY;
                result.PointCount = n;
                result.CalibrationTime = DateTime.Now;

                // 保存标定点数据
                result.PixelColList = caliMode.PixelCols.ToArray();
                result.PixelRowList = caliMode.PixelRows.ToArray();
                result.AngleList = caliMode.RotationAngles.ToArray();

                // 更新标定模式状态
                caliMode.CenterRow = result.CenterRow;
                caliMode.CenterCol = result.CenterCol;
                caliMode.FitRadius = result.FitRadius;
                caliMode.IsCalibrated = true;

                result.Success = true;

                LogService.Instance.Info($"旋转中心标定完成: " +
                    $"Center=({result.CenterCol:F2}, {result.CenterRow:F2}) pixel, " +
                    $"Offset=({result.OffsetX:F4}, {result.OffsetY:F4}) mm, " +
                    $"Radius={result.FitRadius:F2} pixel ({result.FitRadiusMm:F4} mm), " +
                    $"RMS={result.RmsError:F4} pixel, Points={n}", LogSource);

                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = $"计算旋转中心失败: {ex.Message}";
                LogService.Instance.Error(result.ErrorMessage, LogSource);
                return result;
            }
        }

        /// <summary>
        /// 最小二乘法圆拟合
        /// 原理: (x-a)² + (y-b)² = r²
        /// 展开: x² + y² = 2ax + 2by + (r² - a² - b²)
        /// 令 c = r² - a² - b²，则可用线性最小二乘法求解
        /// </summary>
        private (bool success, double centerX, double centerY, double radius) FitCircleLeastSquares(
            double[] x, double[] y)
        {
            try
            {
                int n = x.Length;
                if (n < 3) return (false, 0, 0, 0);

                // 构建矩阵 A * [a, b, c]' = B
                // 其中每行为: [2*xi, 2*yi, 1] * [a, b, c]' = xi² + yi²
                double sumX = 0, sumY = 0, sumX2 = 0, sumY2 = 0;
                double sumXY = 0, sumX3 = 0, sumY3 = 0;
                double sumX2Y = 0, sumXY2 = 0;

                for (int i = 0; i < n; i++)
                {
                    double xi = x[i], yi = y[i];
                    double xi2 = xi * xi, yi2 = yi * yi;

                    sumX += xi;
                    sumY += yi;
                    sumX2 += xi2;
                    sumY2 += yi2;
                    sumXY += xi * yi;
                    sumX3 += xi2 * xi;
                    sumY3 += yi2 * yi;
                    sumX2Y += xi2 * yi;
                    sumXY2 += xi * yi2;
                }

                // 使用正规方程求解
                // [sumX2,  sumXY,  sumX ]   [a]   [sumX3 + sumXY2]
                // [sumXY,  sumY2,  sumY ] * [b] = [sumX2Y + sumY3]
                // [sumX,   sumY,   n    ]   [c]   [sumX2 + sumY2 ]

                double[,] A = new double[3, 3]
                {
                    { sumX2, sumXY, sumX },
                    { sumXY, sumY2, sumY },
                    { sumX, sumY, n }
                };

                double[] B = new double[3]
                {
                    sumX3 + sumXY2,
                    sumX2Y + sumY3,
                    sumX2 + sumY2
                };

                // 求解线性方程组 (使用高斯消元法)
                double[] solution = SolveLinearSystem(A, B);
                if (solution == null) return (false, 0, 0, 0);

                double a = solution[0] / 2;  // 圆心X
                double b = solution[1] / 2;  // 圆心Y
                double c = solution[2];
                double r = Math.Sqrt(a * a + b * b + c);  // 半径

                if (r <= 0 || double.IsNaN(r)) return (false, 0, 0, 0);

                return (true, a, b, r);
            }
            catch
            {
                return (false, 0, 0, 0);
            }
        }

        /// <summary>
        /// 高斯消元法求解3x3线性方程组
        /// </summary>
        private double[] SolveLinearSystem(double[,] A, double[] B)
        {
            int n = 3;
            double[,] augmented = new double[n, n + 1];

            // 构建增广矩阵
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                    augmented[i, j] = A[i, j];
                augmented[i, n] = B[i];
            }

            // 高斯消元
            for (int col = 0; col < n; col++)
            {
                // 选主元
                int maxRow = col;
                for (int row = col + 1; row < n; row++)
                {
                    if (Math.Abs(augmented[row, col]) > Math.Abs(augmented[maxRow, col]))
                        maxRow = row;
                }

                // 交换行
                for (int k = col; k <= n; k++)
                {
                    double temp = augmented[col, k];
                    augmented[col, k] = augmented[maxRow, k];
                    augmented[maxRow, k] = temp;
                }

                // 检查是否奇异
                if (Math.Abs(augmented[col, col]) < 1e-10)
                    return null;

                // 消元
                for (int row = col + 1; row < n; row++)
                {
                    double factor = augmented[row, col] / augmented[col, col];
                    for (int k = col; k <= n; k++)
                        augmented[row, k] -= factor * augmented[col, k];
                }
            }

            // 回代
            double[] result = new double[n];
            for (int row = n - 1; row >= 0; row--)
            {
                result[row] = augmented[row, n];
                for (int col = row + 1; col < n; col++)
                    result[row] -= augmented[row, col] * result[col];
                result[row] /= augmented[row, row];
            }

            return result;
        }

        /// <summary>
        /// 计算旋转中心拟合误差
        /// </summary>
        private void CalculateRotationCenterErrors(RotationCenterCaliMode caliMode, RotationCenterCaliResult result)
        {
            try
            {
                int n = caliMode.PointCount;
                double sumSquaredError = 0;
                double maxError = 0;

                for (int i = 0; i < n; i++)
                {
                    double dx = caliMode.PixelCols[i] - result.CenterCol;
                    double dy = caliMode.PixelRows[i] - result.CenterRow;
                    double distance = Math.Sqrt(dx * dx + dy * dy);
                    double error = Math.Abs(distance - result.FitRadius);

                    sumSquaredError += error * error;
                    maxError = Math.Max(maxError, error);
                }

                result.RmsError = Math.Sqrt(sumSquaredError / n);
                result.MaxError = maxError;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"计算旋转中心误差时出错: {ex.Message}", LogSource);
                result.RmsError = -1;
                result.MaxError = -1;
            }
        }

        /// <summary>
        /// 验证旋转中心标定结果
        /// </summary>
        public double[] ValidateRotationCenter(RotationCenterCaliMode caliMode, RotationCenterCaliResult result)
        {
            try
            {
                int n = caliMode.PointCount;
                double[] errors = new double[n];

                for (int i = 0; i < n; i++)
                {
                    double dx = caliMode.PixelCols[i] - result.CenterCol;
                    double dy = caliMode.PixelRows[i] - result.CenterRow;
                    double distance = Math.Sqrt(dx * dx + dy * dy);
                    errors[i] = distance - result.FitRadius;  // 正值表示点在圆外，负值表示在圆内
                }

                return errors;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"验证旋转中心失败: {ex.Message}", LogSource);
                return Array.Empty<double>();
            }
        }

        /// <summary>
        /// 生成拟合圆轮廓（用于可视化显示）
        /// </summary>
        public HObject GenerateFitCircleContour(RotationCenterCaliResult result)
        {
            try
            {
                HOperatorSet.GenCircleContourXld(
                    out HObject circleContour,
                    result.CenterRow,
                    result.CenterCol,
                    result.FitRadius,
                    0,
                    2 * Math.PI,
                    "positive",
                    1);

                return circleContour;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"生成拟合圆轮廓失败: {ex.Message}", LogSource);
                HOperatorSet.GenEmptyObj(out HObject emptyObj);
                return emptyObj;
            }
        }

        /// <summary>
        /// 生成标定点轮廓（用于可视化显示）
        /// </summary>
        public HObject GenerateCalibrationPointsContour(RotationCenterCaliMode caliMode)
        {
            try
            {
                HOperatorSet.GenEmptyObj(out HObject pointsRegion);

                for (int i = 0; i < caliMode.PointCount; i++)
                {
                    // 生成十字标记
                    HOperatorSet.GenCrossContourXld(
                        out HObject cross,
                        caliMode.PixelRows[i],
                        caliMode.PixelCols[i],
                        10,  // 十字大小
                        0);  // 角度

                    HOperatorSet.ConcatObj(pointsRegion, cross, out pointsRegion);
                    cross.Dispose();
                }

                return pointsRegion;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"生成标定点轮廓失败: {ex.Message}", LogSource);
                HOperatorSet.GenEmptyObj(out HObject emptyObj);
                return emptyObj;
            }
        }

        #endregion
    }
}