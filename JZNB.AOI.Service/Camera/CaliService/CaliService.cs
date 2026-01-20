using CommunityToolkit.Mvvm.Messaging;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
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
        public bool CreateShapeModel(HObject image, HObject region, NineCaliMode caliMode)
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


                HOperatorSet.ReduceDomain(image, region, out HObject imageReduced);
                HOperatorSet.AreaCenter(region, out HTuple area, out HTuple centerRow, out HTuple centerCol);

                HOperatorSet.CreateShapeModel(
                    imageReduced,
                    "auto",
                    -3.14,
                    6.28,
                    "auto",
                    "auto",
                    "use_polarity",
                    "auto",
                    "auto",
                    out HTuple modelId);

                caliMode.ShapeModelID = modelId;
                caliMode.IsPatternTrained = true;
                caliMode.TrainImage = image.Clone();
                caliMode.TrainRegion = region.Clone();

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
        public bool FindShapeModel(HObject image, NineCaliMode caliMode,
            out double row, out double col, out double angle, out double score)
        {
            row = col = angle = score = 0;
            HTuple hv_HomMat2D = new HTuple();
            HObject ho_ContoursAffineTrans = new HObject();
            HObject hv_Model = new HObject();
            HObject ho_ImageCopy = new HObject();
            try
            {
                if (!caliMode.IsPatternTrained || caliMode.ShapeModelID == null)
                {
                    LogService.Instance.Error("模板未训练，无法执行匹配", LogSource);
                    return false;
                }

                HOperatorSet.FindShapeModel(
                    image,
                    caliMode.ShapeModelID,
                    -0.2,
                    0.2,
                    0.5,
                    1,
                    0,
                    "least_squares_high",
                    0,
                    0.9,
                    out HTuple rowResult,
                    out HTuple colResult,
                    out HTuple angleResult,
                    out HTuple scoreResult);

                if (rowResult.Length > 0 && scoreResult.D > 0.7)
                {
                    row = rowResult.D;
                    col = colResult.D;
                    angle = angleResult.D;
                    score = scoreResult.D;


                    HOperatorSet.GetShapeModelContours(out hv_Model, caliMode.ShapeModelID, 1);
                    hv_HomMat2D.Dispose();
                    //计算从"原始位置"到"匹配位置"的变换矩阵
                    HOperatorSet.VectorAngleToRigid(0, 0, 0, rowResult, colResult, angleResult, out hv_HomMat2D);
                    ho_ContoursAffineTrans.Dispose();
                    //将模板轮廓按照变换矩阵进行旋转和平移
                    HOperatorSet.AffineTransContourXld(hv_Model, out ho_ContoursAffineTrans,
                        hv_HomMat2D);

                    
                    HOperatorSet.CopyImage(image, out ho_ImageCopy);

                    // 创建请求
                    var caliData = new CaliData
                    {
                        Image = ho_ImageCopy,
                        ContoursAffineTrans = ho_ContoursAffineTrans,
                        SourceId = LogSource,
                        Guid = Guid.NewGuid()
                    };

                    //// 发送消息给ImageDisplayView
                    //WeakReferenceMessenger.Default.Send(
                    //    new ShowCaliRoiMessage(caliData),  // 消息内容
                    //    Commons.TOKEN_CALI_ROI);  // 消息频道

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
            finally
            {
                image.Dispose();
                hv_HomMat2D.Dispose();
                ho_ContoursAffineTrans.Dispose();
            }
        }

        /// <summary>
        /// 计算像素尺寸
        /// </summary>
        public bool CalculatePixelSize(NineCaliMode caliMode, PixelSizeCaliResult pixelSizeCaliResult)
        {
            try
            {
                int n = caliMode.PointCount;
                if (n < 4)
                {
                    pixelSizeCaliResult.Success = false;
                    pixelSizeCaliResult.ErrorMessage = $"标定点数量不足，需要至少4个点，当前: {n}";
                    LogService.Instance.Error(pixelSizeCaliResult.ErrorMessage, LogSource);
                    return false;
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

                pixelSizeCaliResult.PixelSizeX = Math.Sqrt(a * a + c * c);
                pixelSizeCaliResult.PixelSizeY = Math.Sqrt(b * b + d * d);
                pixelSizeCaliResult.RotationDeg = Math.Atan2(c, a) * 180.0 / Math.PI;

                pixelSizeCaliResult.HomMat2D = new double[6];
                for (int i = 0; i < 6; i++)
                {
                    pixelSizeCaliResult.HomMat2D[i] = homMat2D[i].D;
                }

                //CalculateCalibrationErrors(caliMode, homMat2D, result);

                pixelSizeCaliResult.PointCount = n;
                pixelSizeCaliResult.Success = true;
                caliMode.IsCalibrated = true;

                LogService.Instance.Info($"像素尺寸标定完成: PixelSizeX={pixelSizeCaliResult.PixelSizeX:F8} mm, " +
                    $"PixelSizeY={pixelSizeCaliResult.PixelSizeY:F8} mm, RMS={pixelSizeCaliResult.RmsError:F4} pixel", LogSource);

                return true;
            }
            catch (Exception ex)
            {
                pixelSizeCaliResult.Success = false;
                pixelSizeCaliResult.ErrorMessage = $"计算像素尺寸失败: {ex.Message}";
                LogService.Instance.Error(pixelSizeCaliResult.ErrorMessage, LogSource);
                return false;
            }
        }

        private void CalculateCalibrationErrors(NineCaliMode caliMode, HTuple homMat2D, PixelSizeCaliResult result)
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
            double pixelRow, double pixelCol, NineCaliMode caliMode)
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
            double worldX, double worldY, NineCaliMode caliMode)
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
        /// 根据机械坐标使用halcon 拟圆  得出大概的机械圆心坐标
        /// </summary>
        /// <param name="rotationCenterCaliMode"></param>
        /// <returns></returns>
        public (double x, double y) QuasiCircle(RotationCenterCaliMode rotationCenterCaliMode)
        {
            (HTuple rows, HTuple cols) = rotationCenterCaliMode.GetThickHTuple();

            HObject contour = null;
            try
            {
                // 步骤1：从机械坐标点生成 XLD 轮廓
                // rows 对应 Y 坐标，cols 对应 X 坐标
                HOperatorSet.GenContourPolygonXld(out contour, rows, cols);

                // 步骤2：使用代数方法拟合圆
                // Algorithm 参数说明：
                //   "algebraic" - 代数拟合，计算速度快，适合粗定位
                //   "ahuber"    - 带 Huber 权重的代数拟合，对离群点更鲁棒
                //   "atukey"    - 带 Tukey 权重的代数拟合，对离群点最鲁棒
                //   "geometric" - 几何拟合，更精确但计算量大
                HOperatorSet.FitCircleContourXld(
                    contour,
                    "algebraic",    // Algorithm: 代数拟合算法
                    -1,             // MaxNumPoints: -1表示使用所有点
                    0,              // MaxClosureDist: 最大闭合距离，0表示不闭合
                    0,              // ClippingEndPoints: 裁剪端点数，0表示不裁剪
                    3,              // Iterations: 迭代次数
                    2,              // ClippingFactor: 裁剪因子
                    out HTuple centerRow,
                    out HTuple centerCol,
                    out HTuple radius,
                    out HTuple startPhi,
                    out HTuple endPhi,
                    out HTuple pointOrder);

                HOperatorSet.GenCircle(out HObject circle, centerRow, centerCol, radius);

                // 步骤3：验证拟合结果
                if (centerRow.Length == 0 || centerCol.Length == 0 || radius.Length == 0)
                {
                    throw new InvalidOperationException("圆拟合失败，无法获取圆心坐标");
                }

                // 将拟合半径保存到标定模式中，用于后续验证
                rotationCenterCaliMode.FitRadius = radius.D;

                // 返回圆心坐标 (X=Col, Y=Row)
                return (centerCol.D, centerRow.D);
            }
            catch (Exception hex)
            {
                throw new InvalidOperationException($"HALCON圆拟合出错: {hex.Message}", hex);
            }
            finally
            {
                contour?.Dispose();
            }
        }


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

            HObject ho_ModelContours = null;
            HObject ho_ContoursAffineTrans = new HObject();
            HTuple hv_HomMat2D = new HTuple();

            try
            {
                if (!caliMode.IsPatternTrained || caliMode.ShapeModelID == null)
                {
                    LogService.Instance.Error("旋转中心模板未训练，无法执行匹配", LogSource);
                    return false;
                }

                // 执行形状匹配 - 支持全角度范围
                HOperatorSet.FindShapeModel(
                    image,                                                     // 待搜索的图像
                    caliMode.ShapeModelID,                              // 模板ID（之前创建的）
                    -Math.PI,                                                       // AngleStart: 搜索起始角度 = -180°
                    2 * Math.PI,                                                   // AngleExtent: 搜索角度范围 = 360°
                    0.6,                                                                // MinScore: 最低匹配分数阈值 (0.6 = 60%)
                    1,                                                                  // NumMatches: 最多返回1个匹配结果
                    0.5,                                                                // MaxOverlap: 最大重叠率
                    "least_squares_high",                                   // SubPixel: 亚像素精度模式（高精度）
                    0,                                                                  // NumLevels: 金字塔层数 0=使用创建时的设置
                    0.9,                                                               // Greediness: 贪婪度（0.9=较贪婪，速度快）
                    out HTuple rowResult,                   // 输出：匹配位置的行坐标
                    out HTuple colResult,                    // 输出：匹配位置的列坐标
                    out HTuple angleResult,                // 输出：匹配的旋转角度（弧度）
                    out HTuple scoreResult);                // 输出：匹配分数（0~1） 

                // ==================== 判断匹配结果 ====================
                // 检查是否找到匹配，且分数大于阈值
                if (rowResult.Length > 0 && scoreResult.D > 0.6)
                {
                    row = rowResult.D;          // 行坐标（Y）
                    col = colResult.D;            // 列坐标（X）
                    angle = angleResult.D;    // 旋转角度（弧度）
                    score = scoreResult.D;    // 匹配得分

                    LogService.Instance.Debug($"旋转中心模板匹配成功: Row={row:F4}, Col={col:F4}, Angle={angle * 180 / Math.PI:F2}°, Score={score:F4}", LogSource);

                    HOperatorSet.GetShapeModelContours(out ho_ModelContours, caliMode.ShapeModelID, 1);


                    hv_HomMat2D.Dispose();
                    //计算从"原始位置"到"匹配位置"的变换矩阵
                    HOperatorSet.VectorAngleToRigid(0, 0, 0, rowResult, colResult, angleResult, out hv_HomMat2D);
                    ho_ContoursAffineTrans.Dispose();
                    //将模板轮廓按照变换矩阵进行旋转和平移
                    HOperatorSet.AffineTransContourXld(ho_ModelContours, out ho_ContoursAffineTrans,
                        hv_HomMat2D);

                    // 创建请求
                    var caliData = new CaliData
                    {
                        Image = image.Clone(),
                        ContoursAffineTrans = ho_ContoursAffineTrans,
                        SourceId = LogSource,
                        Guid = Guid.NewGuid()
                    };

                    //// 发送消息给ImageDisplayView
                    //WeakReferenceMessenger.Default.Send(
                    //    new ShowCaliRoiMessage(caliData),  // 消息内容
                    //    Commons.TOKEN_CALI_ROI);  // 消息频道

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
            finally
            {
                image.Dispose();
            }
        }

        /// <summary>
        /// 计算旋转中心
        /// </summary>
        /// <param name="caliMode">旋转中心标定 模型数据</param>
        /// <param name="imageWidth">图像宽</param>
        /// <param name="imageHeight">图像高</param>
        /// <param name="pixelSizeCaliResult">像素尺寸标定结果（包含仿射变换矩阵）</param>
        /// <returns></returns>
        public RotationCenterCaliResult CalculateRotationCenter(
            RotationCenterCaliMode caliMode,
            int imageWidth, int imageHeight, PixelSizeCaliResult pixelSizeCaliResult)
        {
            var result = new RotationCenterCaliResult();

            try
            {
                // 获取精标定采集的点数量（像素坐标点）
                int n = caliMode.FineCaliPosCount;

                // 至少需要3个点才能拟合圆
                if (n < 3)
                {
                    result.Success = false;
                    result.ErrorMessage = $"标定点数量不足，需要至少3个点，当前: {n}";
                    LogService.Instance.Error(result.ErrorMessage, LogSource);
                    return result;
                }

                // 检查像素尺寸标定结果是否有效
                if (pixelSizeCaliResult == null || !pixelSizeCaliResult.Success || pixelSizeCaliResult.HomMat2D == null)
                {
                    result.Success = false;
                    result.ErrorMessage = "像素尺寸标定结果无效，无法进行坐标转换";
                    LogService.Instance.Error(result.ErrorMessage, LogSource);
                    return result;
                }

                // 图像中心坐标
                double imageCenterCol = imageWidth / 2.0;
                double imageCenterRow = imageHeight / 2.0;

                if (pixelSizeCaliResult.Mat2D == null)
                {
                    pixelSizeCaliResult.DoublesToMat2D();
                }

                // 确保仿射变换矩阵已初始化
                HTuple mat2D = pixelSizeCaliResult.Mat2D;

                // 存储转换后的机械坐标
                List<double> realPlcXList = new List<double>();
                List<double> realPlcYList = new List<double>();

                // 遍历每个像素坐标点，转换为机械坐标
                foreach (var point in caliMode.FineCaliPos)
                {
                    // point.X = Col (像素列坐标)
                    // point.Y = Row (像素行坐标)
                    double pixelCol = point.X;
                    double pixelRow = point.Y;

                    // 计算实际机械坐标：标定位置 - 偏移量
                    double realPlcX;
                    double realPlcY;

                    (realPlcX, realPlcY) = pixelSizeCaliResult.PixelPosToMachinePos(
                        pixelRow,
                        pixelCol,
                        imageCenterRow,
                        imageCenterCol,
                        caliMode.CaliXYPos.X,
                        caliMode.CaliXYPos.Y);

                    realPlcXList.Add(realPlcX);
                    realPlcYList.Add(realPlcY);

                    LogService.Instance.Debug($"像素({pixelCol:F2}, {pixelRow:F2}) -> 机械({realPlcX:F4}, {realPlcY:F4})", LogSource);
                }

                // 将机械坐标转换为 HTuple 用于圆拟合
                // 注意：在 Halcon 中，Row 对应 Y，Col 对应 X
                HTuple rows = new HTuple(realPlcYList.ToArray());  // Y 坐标作为 Row
                HTuple cols = new HTuple(realPlcXList.ToArray());  // X 坐标作为 Col

                // 根据机械坐标点生成 XLD 轮廓
                HOperatorSet.GenContourPolygonXld(out HObject contour, rows, cols);

                // 对轮廓进行圆拟合
                HOperatorSet.FitCircleContourXld(
                    contour,        // 输入轮廓
                    "algebraic",    // Algorithm: 代数拟合算法
                    -1,             // MaxNumPoints: -1表示使用所有点
                    0,              // MaxClosureDist: 不闭合
                    0,              // ClippingEndPoints: 不裁剪端点
                    3,              // Iterations: 迭代次数
                    2,              // ClippingFactor: 裁剪因子
                    out HTuple centerRow,    // 输出：圆心 Y 坐标（机械坐标）
                    out HTuple centerCol,    // 输出：圆心 X 坐标（机械坐标）
                    out HTuple radius,       // 输出：圆半径（mm）
                    out HTuple startPhi,     // 输出：起始角度（未使用）
                    out HTuple endPhi,       // 输出：结束角度（未使用）
                    out HTuple pointOrder);  // 输出：点顺序（未使用）

                contour.Dispose();

                // 检查拟合结果
                if (centerRow.Length == 0 || radius.D <= 0)
                {
                    result.Success = false;
                    result.ErrorMessage = "旋转中心圆拟合失败：未能计算出有效的圆心和半径";
                    LogService.Instance.Error(result.ErrorMessage, LogSource);
                    return result;
                }

                // ==================== 保存结果（机械坐标） ====================
                // 注意：centerRow 对应 Y，centerCol 对应 X
                result.CenterX = centerCol;           // 旋转中心 X 机械坐标
                result.CenterY = centerRow;           // 旋转中心 Y 机械坐标
                result.FitRadiusMm = radius;          // 拟合圆半径（mm）
                result.FitRadius = radius;

                // 计算拟合误差（基于机械坐标）
                //CalculateRotationCenterErrorsMachine(realPlcXList, realPlcYList, result);

                // 保存标定参数
                result.StartAngle = caliMode.StartAngle;
                result.EndAngle = caliMode.EndAngle;
                result.AngleStep = caliMode.AngleStep;
                result.PointCount = n;
                result.CalibrationTime = DateTime.Now;

                // ==================== 更新标定模式状态 ====================
                caliMode.CenterRow = result.CenterY;
                caliMode.CenterCol = result.CenterX;
                caliMode.FitRadius = result.FitRadiusMm;
                caliMode.IsCalibrated = true;

                result.Success = true;

                LogService.Instance.Info($"旋转中心标定完成: " +
                    $"Center=({result.CenterX:F4}, {result.CenterY:F4}) mm, " +
                    $"Radius={result.FitRadiusMm:F4} mm, " +
                    $"RMS={result.RmsError:F4} mm, Points={n}", LogSource);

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
        /// 计算旋转中心拟合误差（基于机械坐标）
        /// </summary>
        private void CalculateRotationCenterErrorsMachine(
            List<double> realPlcXList, 
            List<double> realPlcYList, 
            RotationCenterCaliResult result)
        {
            try
            {
                int n = realPlcXList.Count;
                double sumSquaredError = 0;
                double maxError = 0;
        
                // 遍历每个标定点
                for (int i = 0; i < n; i++)
                {
                    double dx = realPlcXList[i] - result.CenterX;
                    double dy = realPlcYList[i] - result.CenterY;

                    // 欧几里得距离：标定点到拟合圆心的距离
                    double distance = Math.Sqrt(dx * dx + dy * dy);

                    // 计算到圆周的误差（距离 - 半径）
                    double error = Math.Abs(distance - result.FitRadiusMm);

                    // 累加误差平方
                    sumSquaredError += error * error;

                    // 更新最大误差
                    maxError = Math.Max(maxError, error);
                }

                // 计算RMS误差（均方根误差，单位：mm）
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
                int n = caliMode.ThickPointCount;
                //创建误差数组
                double[] errors = new double[n];

                (List<double> cols, List<double> rows) = caliMode.GetThickLists();

                //遍历每个标定点，计算误差
                for (int i = 0; i < n; i++)
                {
                    //计算X方向差值
                    double dx = cols[i] - result.CenterX;

                    //计算Y方向差值
                    double dy = rows[i] - result.CenterY;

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

        #endregion
    }
}