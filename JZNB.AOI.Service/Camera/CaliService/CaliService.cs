using HalconDotNet;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera.NinePointCali;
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

                //统计输入图像的通道数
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

            HObject hv_Model = new HObject();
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


                    HOperatorSet.GetShapeModelContours(out hv_Model, caliMode.ShapeModelID, 1);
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

                // 检查图像是几通道的（彩色图是3通道，灰度图是1通道）
                HOperatorSet.CountChannels(image, out HTuple channels);
                HObject grayImage;
                if (channels.I > 1)
                {
                    // 如果是彩色图（通道数>1），转换为灰度图
                    // 因为形状匹配只需要灰度信息，不需要颜色
                    HOperatorSet.Rgb1ToGray(image, out grayImage);
                }
                else
                {
                    grayImage = image.Clone();
                }

                // 裁剪ROI区域
                // 只保留region区域内的图像数据，其他区域被排除
                HOperatorSet.ReduceDomain(grayImage, region, out HObject imageReduced);

                // 获取区域中心
                HOperatorSet.AreaCenter(region, out HTuple area, out HTuple centerRow, out HTuple centerCol);

                // 保存模板中心坐标到标定数据模型对象中
                caliMode.PatternCenterRow = centerRow.D;
                caliMode.PatternCenterCol = centerCol.D;

                // 创建形状模板 - 旋转中心标定需要支持较大的角度范围
                // 因为R轴旋转后，特征点在图像中的方向可能会变化
                HOperatorSet.CreateShapeModel(
                    imageReduced, // 输入图像（已裁剪到ROI区域）
                    "auto",              // NumLevels: 金字塔层数，"auto"让Halcon自动选择
                    -Math.PI,           // AngleStart: 起始角度 = -180° (支持反方向旋转)
                    2 * Math.PI,       // AngleExtent: 角度范围 = 360° (支持任意方向)
                    "auto",               // AngleStep: 角度步长，"auto"自动选择
                    "none",              // Optimization: 优化方式，"none"不优化
                    "use_polarity",   // Metric: 使用极性（区分黑白边缘方向）
                    "auto",               // Contrast: 对比度阈值，自动选择
                    "auto",                // MinContrast: 最小对比度，自动选择
                    out HTuple modelId);  // 输出：模板ID（句柄）

                // ==================== 保存模板信息 ====================
                caliMode.ShapeModelID = modelId;                // 保存模板ID
                caliMode.IsPatternTrained = true;                    // 标记模板已训练
                caliMode.TrainImage = grayImage.Clone();     // 保存训练图像（用于显示）
                caliMode.TrainRegion = region.Clone();          // 保存训练区域（用于显示）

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
            // 初始化输出参数为0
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
                    grayImage,                                                     // 待搜索的图像
                    caliMode.ShapeModelID,                              // 模板ID（之前创建的）
                    -Math.PI,                                                       // AngleStart: 搜索起始角度 = -180°
                    2 * Math.PI,                                                   // AngleExtent: 搜索角度范围 = 360°
                    0.6,                                                                // MinScore: 最低匹配分数阈值 (0.6 = 60%)
                    1,                                                                  // NumMatches: 最多返回1个匹配结果
                    0,                                                                  // MaxOverlap: 最大重叠率（0表示不允许重叠）
                    "least_squares_high",                                   // SubPixel: 亚像素精度模式（高精度）
                    0,                                                                  // NumLevels: 金字塔层数 0=使用创建时的设置
                    0.9,                                                               // Greediness: 贪婪度（0.9=较贪婪，速度快）
                    out HTuple rowResult,                   // 输出：匹配位置的行坐标
                    out HTuple colResult,                    // 输出：匹配位置的列坐标
                    out HTuple angleResult,                // 输出：匹配的旋转角度（弧度）
                    out HTuple scoreResult);                // 输出：匹配分数（0~1） 

                grayImage.Dispose();

                // ==================== 判断匹配结果 ====================
                // 检查是否找到匹配，且分数大于阈值
                if (rowResult.Length > 0 && scoreResult.D > 0.6)
                {
                    row = rowResult.D;          // 行坐标（Y）
                    col = colResult.D;            // 列坐标（X）
                    angle = angleResult.D;    // 旋转角度（弧度）
                    score = scoreResult.D;    // 匹配得分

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
        /// 计算旋转中心
        /// </summary>
        /// <param name="caliMode">旋转中心标定 模型数据</param>
        /// <param name="imageWidth">图像宽</param>
        /// <param name="imageHeight">图像高</param>
        /// <param name="pixelSizeX">像素当量X</param>
        /// <param name="pixelSizeY">像素当量Y</param>
        /// <returns></returns>
        public RotationCenterCaliResult CalculateRotationCenter(
            RotationCenterCaliMode caliMode,
            int imageWidth, int imageHeight,
            double pixelSizeX, double pixelSizeY)
        {
            var result = new RotationCenterCaliResult();

            try
            {
                // 获取采集的点数量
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
                // 将List转换为Halcon的HTuple类型
                HTuple rows = new HTuple(caliMode.PixelRows.ToArray());
                HTuple cols = new HTuple(caliMode.PixelCols.ToArray());

                // 根据点坐标生成一条XLD轮廓（连接所有点）
                HOperatorSet.GenContourPolygonXld(out HObject contour, rows, cols);

                // 对轮廓进行圆拟合
                HOperatorSet.FitCircleContourXld(
                    contour,        // 输入轮廓
                    "algebraic",    // Algorithm: algebraic (代数方法) 或 "geometric" (几何方法)
                    -1,             // MaxNumPoints: -1表示使用所有点
                    0,              // MaxClosureDist: 不闭合
                    0,              // ClippingEndPoints: 不裁剪端点
                    3,              // Iterations: 迭代次数
                    2,              // ClippingFactor: 裁剪因子
                    out HTuple centerRow,    // 输出：圆心行坐标
                    out HTuple centerCol,     // 输出：圆心列坐标
                    out HTuple radius,          // 输出：圆半径
                    out HTuple startPhi,       // 输出：起始角度（未使用）
                    out HTuple endPhi,        // 输出：结束角度（未使用）
                    out HTuple pointOrder); // 输出：点顺序（未使用）

                contour.Dispose();

                // 检查拟合结果
                if (centerRow.Length == 0 || radius.D <= 0)
                {
                    LogService.Instance.Error("旋转中心圆拟合失败：未能计算出有效的圆心和半径", LogSource);
                    return result;
                }


                // 计算拟合误差
                CalculateRotationCenterErrors(caliMode, result);

                // 图像中心坐标
                double imageCenterCol = imageWidth / 2.0;
                double imageCenterRow = imageHeight / 2.0;

                // 计算偏移量（单位：mm）
                // 正X = 旋转中心在图像中心右侧
                // 正Y = 旋转中心在图像中心下方
                result.OffsetX = (result.CenterCol - imageCenterCol) * pixelSizeX;
                result.OffsetY = (result.CenterRow - imageCenterRow) * pixelSizeY;
                result.FitRadiusMm = result.FitRadius * (pixelSizeX + pixelSizeY) / 2.0;

                // 保存标定参数
                result.StartAngle = caliMode.StartAngle;    // 起始角度
                result.EndAngle = caliMode.EndAngle;      // 结束角度
                result.AngleStep = caliMode.AngleStep;    // 角度步长
                result.PixelSizeX = pixelSizeX;                     // 像素尺寸X
                result.PixelSizeY = pixelSizeY;                     // 像素尺寸Y
                result.PointCount = n;                                // 标定点数量
                result.CalibrationTime = DateTime.Now;   // 标定时间

                // 保存标定点数据（用于后续可视化和验证）
                result.PixelColList = caliMode.PixelCols.ToArray();
                result.PixelRowList = caliMode.PixelRows.ToArray();
                result.AngleList = caliMode.RotationAngles.ToArray();

                // ==================== 更新标定模式状态 ====================
                caliMode.CenterRow = result.CenterRow;
                caliMode.CenterCol = result.CenterCol;
                caliMode.FitRadius = result.FitRadius;
                caliMode.IsCalibrated = true;   // 标记标定完成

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
        /// 计算旋转中心拟合误差
        /// </summary>
        private void CalculateRotationCenterErrors(RotationCenterCaliMode caliMode, RotationCenterCaliResult result)
        {
            try
            {
                int n = caliMode.PointCount;
                double sumSquaredError = 0;
                double maxError = 0;

                // 遍历每个标定点
                for (int i = 0; i < n; i++)
                {
                    double dx = caliMode.PixelCols[i] - result.CenterCol;
                    double dy = caliMode.PixelRows[i] - result.CenterRow;

                    // 欧几里得距离  得到标定点到拟合圆心的距离
                    double distance = Math.Sqrt(dx * dx + dy * dy);

                    // 计算到圆周的误差（标定点到拟合圆心的距离 - 圆半径）
                    double error = Math.Abs(distance - result.FitRadius);

                    // 累加误差平方
                    sumSquaredError += error * error;

                    // 更新最大误差
                    maxError = Math.Max(maxError, error);
                }
                // 计算RMS误差（均方根误差）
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
                //获取标定点的数量
                int n = caliMode.PointCount;
                //创建误差数组
                double[] errors = new double[n];

                //遍历每个标定点，计算误差
                for (int i = 0; i < n; i++)
                {
                    //计算X方向差值
                    double dx = caliMode.PixelCols[i] - result.CenterCol;

                    //计算Y方向差值
                    double dy = caliMode.PixelRows[i] - result.CenterRow;

                    //计算点到圆心的距离
                    double distance = Math.Sqrt(dx * dx + dy * dy);

                    //用得到的点到圆心的距离减去拟合半径，得到误差
                    errors[i] = distance - result.FitRadius;
                    // result.FitRadius = 拟合圆的半径
                    // 误差 = 实际距离 - 理想半径
                    //
                    // 如果 distance > FitRadius → 误差为正 → 点在圆外
                    // 如果 distance < FitRadius → 误差为负 → 点在圆内
                    // 如果 distance = FitRadius → 误差为0  → 点完美落在圆上
                }
                // 返回所有点的误差，供调用者分析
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