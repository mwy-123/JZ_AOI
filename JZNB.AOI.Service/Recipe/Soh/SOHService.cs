using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using JZNB.AOI.Service.VisionService;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;

namespace JZNB.AOI.Service.Recipe.Soh
{
    public class SOHService : IRecipeService
    {
        private SOHModel _sohModelParam;
        private bool IsTaskFinish = true; 
        public string ModuleName { get; set; } = "SOHService";

        private readonly IHeightMeasureSensorService? _heightMeasureSensorService;
        private readonly IMotionService? _motionService;
        private readonly IThicknessMeasureSensorService? _thicknessMeasureSensorService;
        public SOHService()
        {
            _heightMeasureSensorService = NavService.Services?.GetService<IHeightMeasureSensorService>();
            _motionService = NavService.Services?.GetService<IMotionService>();
            _thicknessMeasureSensorService = NavService.Services?.GetService<IThicknessMeasureSensorService>();
        }

        #region run相关方法
        //测高方法
        private bool TryMeasureHeightZ(out double z)
        {
            z = Double.MinValue;
            if (_heightMeasureSensorService == null)
            {
                LogService.Instance.Error($"heightMeasure:errer IHeightMeasureSensorService", "SOH");
                return false;
            }

            if (!_heightMeasureSensorService.IsConnected)
            {
                LogService.Instance.Error($"heightMeasure:errer disconnected", "SOH");
                return false;
            }

            try
            {
                var data = _heightMeasureSensorService.StartOneAcquisition();
                if (data == null)
                {
                    LogService.Instance.Error($"heightMeasure:errer no data", "SOH");
                    return false;
                }
                z = data.measureValue;
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        //测高方法
        private bool TryMeasureThinkness(out double z)
        {
            z = Double.MinValue;
            if (_thicknessMeasureSensorService == null)
            {
                LogService.Instance.Error($"ThicknessMeasure:errer IThicknessMeasureSensorService", "SOH");
                return false;
            }

            if (!_thicknessMeasureSensorService.IsConnected)
            {
                LogService.Instance.Error($"ThicknessMeasure:errer disconnected", "SOH");
                return false;
            }

            try
            {
                var data = _thicknessMeasureSensorService.StartOneAcquisition();
                if (data == null)
                {
                    LogService.Instance.Error($"ThicknessMeasure:errer no data", "SOH");
                    return false;
                }
                z = data.measureValue;
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        //run流程
        public bool RunSoh(MeasureRecipe recipe, CancellationTokenSource cts)
        {
            _sohModelParam = recipe.SOH;
            IsTaskFinish = true;
            if (recipe == null || _sohModelParam == null)
            {
                IsTaskFinish = false;
                LogService.Instance.Error("RunSoh: recipe or SOHModel is null", "SOH");
                return false;
            }

            try
            {
                DateTime runTime = DateTime.Now;
                string timeStr = runTime.ToString("yy_MM_dd_HH_mm_ss");
                LogService.Instance.Info("开始SOH测量流程", "SOH");
                //清除之前的测量结果
                GlobalData.SOHMeasureResult.ClearResult();

                // 1. 获取偏移量和模板单位信息
                List<UnitInfo> units = recipe.WaferMapInfo.GetActiveUnits();
                UnitInfo templateUnit = recipe.WaferUnitInfo.TemplateUnitRowColumn != null ?
                    recipe.WaferMapInfo.GetUnitByRowCol(recipe.WaferUnitInfo.TemplateUnitRowColumn) : null;

                if (templateUnit == null)
                {
                    IsTaskFinish = false;
                    LogService.Instance.Error("TemplateUnit is null", "SOH");
                    return false;
                }

                // 获取晶圆偏移量
                Position2D waferOffset = recipe.WaferOffsetAlignmentByMark.NowWaferOffset;

                // 2. 遍历所有激活的单位进行测量
                foreach (var unit in units)
                {
                    if (cts.IsCancellationRequested)
                    {
                        LogService.Instance.Info($"外部请求终止当前任务！", "SOH");
                        IsTaskFinish = false;
                        return false;
                    }
                    if (!MeasureUnit(unit, templateUnit, waferOffset, recipe, cts))
                    {
                        LogService.Instance.Error($"测量Unit失败: Row={unit.Row}, Col={unit.Column}", "SOH");
                        // 继续测量其他Unit，不直接返回false
                        continue;
                    }
                }
                //报表导出，暂时写死路径，等后续完善路径配置和文件命名规则
                ExportSOHResultToCsv(GlobalData.SOHMeasureResult, "D:\\SOHTest.csv");
                LogService.Instance.Info("SOH测量流程完成", "SOH");
                return true;
            }
            catch (Exception ex)
            {
                IsTaskFinish = false;
                LogService.Instance.Error($"SOH测量异常: {ex.Message}", "SOH");
                return false;
            }
        }

        /// <summary>
        /// 测量单个Unit的所有Die
        /// </summary>
        private bool MeasureUnit(UnitInfo unit, UnitInfo templateUnit, Position2D waferOffset, MeasureRecipe recipe, CancellationTokenSource cts)
        {
            try
            {
                // 计算Unit相对于模板的偏移
                double unitOffsetX = unit.StagePosition.X - templateUnit.StagePosition.X;
                double unitOffsetY = unit.StagePosition.Y - templateUnit.StagePosition.Y;

                // 遍历所有Die进行测量
                for (int dieIndex = 0; dieIndex < _sohModelParam.DieList.Count; dieIndex++)
                {
                    if (cts.IsCancellationRequested)
                    {
                        LogService.Instance.Info($"外部请求终止当前任务！", "SOH");
                        IsTaskFinish = false;
                        return false;
                    }
                    var die = _sohModelParam.DieList[dieIndex];
                    if (die == null)
                    {
                        continue;
                    }

                    if (!MeasureDie(unit, die, dieIndex, unitOffsetX, unitOffsetY, waferOffset, cts))
                    {
                        LogService.Instance.Error($"测量Die失败: Unit[{unit.Row},{unit.Column}] Die[{dieIndex}]", "SOH");
                        continue;
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"测量Unit异常: {ex.Message}", "SOH");
                return false;
            }
        }

        /// <summary>
        /// 测量单个Die的所有测量点
        /// </summary>
        private bool MeasureDie(UnitInfo unit, SingleDieInfo die, int dieIndex, double unitOffsetX, double unitOffsetY, Position2D waferOffset, CancellationTokenSource cts)
        {
            try
            {
                LogService.Instance.Info($"开始测量Die: Unit[{unit.Row},{unit.Column}] Die[{dieIndex}]", "SOH");

                var dieHeightValues = new List<Point3D>();
                var boardHeightValues = new List<Point3D>();
                var thicknessValues = new List<Point3D>();

                // 1. 测量Die高度点位
                foreach (var point in die.PhyDieHeightMeasurePoint)
                {
                    if (cts.IsCancellationRequested)
                    {
                        LogService.Instance.Info($"外部请求终止当前任务！", "SOH");
                        IsTaskFinish = false;
                        return false;
                    }
                    var actualPoint = ApplyOffsets(point, unitOffsetX, unitOffsetY, waferOffset);
                    if (MoveToPointAndMeasure(actualPoint, out double heightValue))
                    {
                        Point3D HeightPt = new Point3D();
                        HeightPt.X = actualPoint.X;
                        HeightPt.Y = actualPoint.Y;
                        HeightPt.Z = heightValue;
                        dieHeightValues.Add(HeightPt);
                        LogService.Instance.Info($"Die高度测量成功: Point({actualPoint.X:F4},{actualPoint.Y:F4},{actualPoint.Z:F4}) = {heightValue:F3}μm", "SOH");
                    }
                    else
                    {
                        Point3D HeightPt = new Point3D();
                        HeightPt.X = actualPoint.X;
                        HeightPt.Y = actualPoint.Y;
                        HeightPt.Z = double.NaN;
                        LogService.Instance.Error($"Die高度测量失败: Point({actualPoint.X:F4},{actualPoint.Y:F4},{actualPoint.Z:F4})", "SOH");
                        dieHeightValues.Add(HeightPt);
                    }
                }

                // 2. 测量板子高度点位
                foreach (var point in die.PhyBoardHeightMeasurePoint)
                {
                    if (cts.IsCancellationRequested)
                    {
                        LogService.Instance.Info($"外部请求终止当前任务！", "SOH");
                        IsTaskFinish = false;
                        return false;
                    }
                    var actualPoint = ApplyOffsets(point, unitOffsetX, unitOffsetY, waferOffset);
                    if (MoveToPointAndMeasure(actualPoint, out double heightValue))
                    {
                        Point3D HeightPt = new Point3D();
                        HeightPt.X = actualPoint.X;
                        HeightPt.Y = actualPoint.Y;
                        HeightPt.Z = heightValue;
                        boardHeightValues.Add(HeightPt);
                        LogService.Instance.Info($"Board高度测量成功: Point({actualPoint.X:F4},{actualPoint.Y:F4},{actualPoint.Z:F4}) = {heightValue:F3}μm", "SOH");
                    }
                    else
                    {
                        Point3D HeightPt = new Point3D();
                        HeightPt.X = actualPoint.X;
                        HeightPt.Y = actualPoint.Y;
                        HeightPt.Z = double.NaN;
                        LogService.Instance.Error($"Board高度测量失败: Point({actualPoint.X:F4},{actualPoint.Y:F4},{actualPoint.Z:F4})", "SOH");
                        boardHeightValues.Add(HeightPt);
                    }
                }

                // 3. 根据IsCustomChipThickness决定是否测量厚度点位
                if (!_sohModelParam.IsCustomChipThickness)
                {
                    foreach (var point in die.PhyThickMeasurePoint)
                    {
                        if (cts.IsCancellationRequested)
                        {
                            LogService.Instance.Info($"外部请求终止当前任务！", "SOH");
                            IsTaskFinish = false;
                            return false;
                        }
                        //需要将测厚坐标系转为测高坐标系
                        double offestx = 0;
                        double offesty = 0;
                        // 厚度测量使用不同的Z轴高度
                        var thicknessPoint = new SerializablePoint3D
                        {
                            X = point.X,
                            Y = point.Y,
                            Z = _sohModelParam.MeasureThickZNum
                        };

                        var actualPoint = ApplyOffsets(thicknessPoint, unitOffsetX, unitOffsetY, waferOffset);

                        if (MoveToPointAndMeasure(actualPoint, out double thicknessValue))
                        {
                            Point3D ThickPt = new Point3D();
                            ThickPt.X = actualPoint.X + offestx;
                            ThickPt.Y = actualPoint.Y + offesty;
                            ThickPt.Z = thicknessValue;
                            thicknessValues.Add(ThickPt);
                            LogService.Instance.Info($"厚度测量成功: Point({actualPoint.X:F4},{actualPoint.Y:F4},{actualPoint.Z:F4}) = {thicknessValue:F3}μm", "SOH");
                        }
                        else
                        {
                            Point3D ThickPt = new Point3D();
                            ThickPt.X = actualPoint.X + offestx;
                            ThickPt.Y = actualPoint.Y + offesty;
                            ThickPt.Z = double.NaN;
                            LogService.Instance.Error($"厚度测量失败: Point({actualPoint.X:F4},{actualPoint.Y:F4},{actualPoint.Z:F4})", "SOH");
                            thicknessValues.Add(ThickPt);
                        }
                    }
                }
                else
                {
                    //自定义厚度情况下直接使用芯片测高点做XY
                    foreach (var point in die.PhyDieHeightMeasurePoint)
                    {
                        var actualPoint = ApplyOffsets(point, unitOffsetX, unitOffsetY, waferOffset);
                        Point3D ThickPt = new Point3D();
                        ThickPt.X = actualPoint.X;
                        ThickPt.Y = actualPoint.Y;
                        ThickPt.Z = die.CustomThickness;
                        thicknessValues.Add(ThickPt);
                    }
                }

                //计算SOH值
                CalculateAndAddResults(unit, dieIndex, dieHeightValues, boardHeightValues, thicknessValues, die);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"测量Die异常: {ex.Message}", "SOH");
                return false;
            }
        }

        /// <summary>
        /// 应用所有偏移量到测量点位
        /// </summary>
        private SerializablePoint3D ApplyOffsets(SerializablePoint3D originalPoint, double unitOffsetX, double unitOffsetY, Position2D waferOffset)
        {
            return new SerializablePoint3D
            {
                X = originalPoint.X + unitOffsetX + waferOffset.X,
                Y = originalPoint.Y + unitOffsetY + waferOffset.Y,
                Z = originalPoint.Z
            };
        }

        /// <summary>
        /// 移动到指定点位并进行测高
        /// </summary>
        private bool MoveToPointAndMeasure(SerializablePoint3D point, out double heightValue)
        {
            heightValue = double.NaN;

            try
            {
                // 移动到测量点位
                var position3D = new Position3D(point.X, point.Y, point.Z);
                if (!_motionService.AxesAbsMove3D(position3D))
                {
                    LogService.Instance.Error($"移动到点位失败: ({point.X:F4},{point.Y:F4},{point.Z:F4})", "SOH");
                    return false;
                }


                // 调用测高
                if (TryMeasureHeightZ(out heightValue))
                {
                    return true;
                }
                else
                {
                    LogService.Instance.Error($"测高失败: ({point.X:F4},{point.Y:F4},{point.Z:F4})", "SOH");
                    return false;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"移动测高异常: {ex.Message}", "SOH");
                return false;
            }
        }


        /// <summary>
        /// 计算并保存SOH测量结果
        /// </summary>
        private bool CalculateAndAddResults(UnitInfo unit, int dieIndex, List<Point3D> dieHeightValues,
            List<Point3D> boardHeightValues, List<Point3D> thicknessValues, SingleDieInfo die)
        {
            try
            {
                // 遍历所有Die高度点，计算每个点的SOH值
                foreach (var dieHeightPoint in dieHeightValues)
                {
                    // 跳过无效的测量点
                    if (double.IsNaN(dieHeightPoint.Z))
                    {
                        var sohResult1 = new SOHSingleMeasureResult
                        {
                            UnitRow = -1,
                            UnitCol = -1,
                            DieID = -1,
                            DieMeasurePointX = -1,
                            DieMeasurePointY = -1,
                            DieMeasurePointZ = -1,
                            BoardMeasurePointX = -1,
                            BoardMeasurePointY = -1,
                            BoardMeasurePointZ = -1,
                            ThicknessMeasurePointX = -1,
                            ThicknessMeasurePointY = -1,
                            ThicknessMeasurePointZ = -1,
                            SOHMeasureValue = -1,
                            IsOK = false,
                        };
                        GlobalData.SOHMeasureResult.SOHAllResult.Add(sohResult1);
                        GlobalData.SOHMeasureResult.IsOK = false;
                        LogService.Instance.Error($"Die高度点无效，跳过计算: ({dieHeightPoint.X:F4},{dieHeightPoint.Y:F4})", "SOH");
                        continue;
                    }

                    // 查找最近的Board高度点
                    var nearestBoardPoint = FindNearestPoint(dieHeightPoint, boardHeightValues);
                    if (nearestBoardPoint == null)
                    {
                        var sohResult1 = new SOHSingleMeasureResult
                        {
                            UnitRow = -1,
                            UnitCol = -1,
                            DieID = -1,
                            DieMeasurePointX = -1,
                            DieMeasurePointY = -1,
                            DieMeasurePointZ = -1,
                            BoardMeasurePointX = -1,
                            BoardMeasurePointY = -1,
                            BoardMeasurePointZ = -1,
                            ThicknessMeasurePointX = -1,
                            ThicknessMeasurePointY = -1,
                            ThicknessMeasurePointZ = -1,
                            SOHMeasureValue = -1,
                            IsOK = false,
                        };
                        GlobalData.SOHMeasureResult.SOHAllResult.Add(sohResult1);
                        GlobalData.SOHMeasureResult.IsOK = false;
                        LogService.Instance.Error($"未找到有效的Board高度点: Die点({dieHeightPoint.X:F4},{dieHeightPoint.Y:F4})", "SOH");
                        continue;
                    }

                    // 查找最近的厚度点
                    var nearestThicknessPoint = FindNearestPoint(dieHeightPoint, thicknessValues);
                    if (nearestThicknessPoint == null)
                    {
                        var sohResult1 = new SOHSingleMeasureResult
                        {
                            UnitRow = -1,
                            UnitCol = -1,
                            DieID = -1,
                            DieMeasurePointX = -1,
                            DieMeasurePointY = -1,
                            DieMeasurePointZ = -1,
                            BoardMeasurePointX = -1,
                            BoardMeasurePointY = -1,
                            BoardMeasurePointZ = -1,
                            ThicknessMeasurePointX = -1,
                            ThicknessMeasurePointY = -1,
                            ThicknessMeasurePointZ = -1,
                            SOHMeasureValue = -1,
                            IsOK = false,
                        };
                        GlobalData.SOHMeasureResult.SOHAllResult.Add(sohResult1);
                        GlobalData.SOHMeasureResult.IsOK = false;
                        LogService.Instance.Error($"未找到有效的厚度点: Die点({dieHeightPoint.X:F4},{dieHeightPoint.Y:F4})", "SOH");
                        continue;
                    }
                    
                    // 计算SOH值: SOH = Die高度 - 厚度 - Board高度
                    double sohValue = dieHeightPoint.Z - nearestThicknessPoint.Value.Z - nearestBoardPoint.Value.Z;
                    bool IsSohOK = sohValue >= die.SOHThresholdMin && sohValue <= die.SOHThresholdMax;
                    if (!IsSohOK)
                    {
                        GlobalData.SOHMeasureResult.IsOK = false;
                    }
                    var sohResult = new SOHSingleMeasureResult
                    {
                        UnitRow = unit.Row,
                        UnitCol = unit.Column,
                        DieID = dieIndex,
                        DieMeasurePointX = dieHeightPoint.X,
                        DieMeasurePointY = dieHeightPoint.Y,
                        DieMeasurePointZ = dieHeightPoint.Z,
                        BoardMeasurePointX = nearestBoardPoint.Value.X,
                        BoardMeasurePointY = nearestBoardPoint.Value.Y,
                        BoardMeasurePointZ = nearestBoardPoint.Value.Z,
                        ThicknessMeasurePointX = nearestThicknessPoint.Value.X,
                        ThicknessMeasurePointY = nearestThicknessPoint.Value.Y,
                        ThicknessMeasurePointZ = nearestThicknessPoint.Value.Z,
                        SOHMeasureValue = sohValue,
                        IsOK = IsSohOK,
                    };
                    GlobalData.SOHMeasureResult.SOHAllResult.Add(sohResult);
                }
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"计算SOH值异常: {ex.Message}", "SOH");
                return false;
            }
        }

        /// <summary>
        /// 查找离目标点XY坐标最近的点
        /// </summary>
        private Point3D? FindNearestPoint(Point3D targetPoint, List<Point3D> candidatePoints)
        {
            if (candidatePoints == null || candidatePoints.Count == 0)
                return null;

            Point3D? nearestPoint = null;
            double minDistance = double.MaxValue;

            foreach (var candidate in candidatePoints)
            {
                if (double.IsNaN(candidate.Z))
                    return null;

                // 计算XY平面距离
                double distance = Math.Sqrt(Math.Pow(candidate.X - targetPoint.X, 2) +
                                          Math.Pow(candidate.Y - targetPoint.Y, 2));

                if (distance < minDistance)
                {
                    minDistance = distance;
                    nearestPoint = candidate;
                }
            }

            return nearestPoint;
        }
        #endregion

        #region 报表导出功能
        /// <summary>
        /// 将SOH测量结果导出为CSV报表
        /// </summary>
        /// <param name="sohResult">SOH测量结果</param>
        /// <param name="filePath">CSV文件保存路径</param>
        /// <returns>是否导出成功</returns>
        public static bool ExportSOHResultToCsv(SOHMeasureResult sohResult, string filePath)
        {
            if (sohResult == null || sohResult.SOHAllResult == null)
            {
                LogService.Instance.Error("SOH测量结果为空，无法导出", "SOH");
                return false;
            }

            if (string.IsNullOrEmpty(filePath))
            {
                LogService.Instance.Error("文件路径为空，无法导出", "SOH");
                return false;
            }

            try
            {
                using (var writer = new StreamWriter(filePath, false, System.Text.Encoding.UTF8))
                {
                    // 写入CSV标题行
                    var headers = new[]
                    {
                        "Unit行",
                        "Unit列",
                        "Die ID",
                        "芯片测高点X",
                        "芯片测高点Y",
                        "芯片测高点Z",
                        "基板测高点X",
                        "基板测高点Y",
                        "基板测高点Z",
                        "测厚点X",
                        "测厚点Y",
                        "测厚点Z",
                        "SOH测量值",
                        "测量结果",
                        "导出时间"
                    };
                    writer.WriteLine(string.Join(",", headers));

                    // 获取当前时间用于记录
                    string exportTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

                    // 将ConcurrentBag转换为List并排序，确保输出顺序一致
                    var sortedResults = sohResult.SOHAllResult
                        .OrderBy(r => r.UnitRow)
                        .ThenBy(r => r.UnitCol)
                        .ThenBy(r => r.DieID)
                        .ToList();

                    // 写入数据行
                    foreach (var result in sortedResults)
                    {
                        var values = new[]
                        {
                            result.UnitRow.ToString(),
                            result.UnitCol.ToString(),
                            result.DieID.ToString(),
                            result.DieMeasurePointX.ToString("F5"),
                            result.DieMeasurePointY.ToString("F5"),
                            result.DieMeasurePointZ.ToString("F5"),
                            result.BoardMeasurePointX.ToString("F5"),
                            result.BoardMeasurePointY.ToString("F5"),
                            result.BoardMeasurePointZ.ToString("F5"),
                            result.ThicknessMeasurePointX.ToString("F5"),
                            result.ThicknessMeasurePointY.ToString("F5"),
                            result.ThicknessMeasurePointZ.ToString("F5"),
                            result.SOHMeasureValue.ToString("F5"),
                            result.IsOK ? "PASS" : "FAIL",
                            exportTime
                        };

                        // 处理可能包含逗号的字段，用引号包围
                        var escapedValues = values.Select(v =>
                            v.Contains(",") || v.Contains("\"") || v.Contains("\n")
                                ? $"\"{v.Replace("\"", "\"\"")}\""
                                : v);

                        writer.WriteLine(string.Join(",", escapedValues));
                    }
                }

                LogService.Instance.Info($"SOH测量结果已成功导出到: {filePath}，共{sohResult.SOHAllResult.Count}条记录", "SOH");
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                LogService.Instance.Error($"无权限访问文件: {filePath}", "SOH");
                return false;
            }
            catch (DirectoryNotFoundException)
            {
                LogService.Instance.Error($"目录不存在: {Path.GetDirectoryName(filePath)}", "SOH");
                return false;
            }
            catch (IOException ex)
            {
                LogService.Instance.Error($"文件IO异常: {ex.Message}", "SOH");
                return false;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"导出CSV异常: {ex.Message}", "SOH");
                return false;
            }
        }

        #endregion


        public bool Run(MeasureRecipe recipe, CancellationTokenSource cts)
        {
            RunSoh(recipe, cts);
            return IsTaskFinish;
        }
    }
}
