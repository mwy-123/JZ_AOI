using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using HalconDotNet;
using HandyControl.Controls;
using HandyControl.Tools.Extension;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Camera;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Globals.Camera.Bopixels;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.CaliBoard;
using JZNB.AOI.Model.Camera.RotationCenterCali;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.CaliperService;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Camera.CaliService;
using JZNB.AOI.Service.Motion;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using MessageBox = HandyControl.Controls.MessageBox;

namespace JZNB.AOI.Controls.ViewModels.CameraDebugCali
{
    /// <summary>
    /// 标定板 角度调整 ViewModel
    /// </summary>
    public partial class CaliBoardRotAngleViewModel : CameraViewModelBase
    {
        #region 字段

        public override string LogSource => "PixelSizeCaliViewModel";

        /// <summary>
        /// 模板创建的句柄
        /// </summary>
        private HTuple modelHandle = new HTuple();

        /// <summary>
        /// 模板创建的ROI
        /// </summary>
        private RoiItem CreateModelRoi { get; set; }

        /// <summary>
        /// 卡尺服务
        /// </summary>
        private ICaliperService CaliperService;
        #endregion

        #region 属性
        /// <summary>
        /// 是否正在标定
        /// </summary>
        [ObservableProperty]
        private bool isCalibrating;

        /// <summary>
        /// 显示的点位集合
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<CaliBoardAnglePos> caliBoardAnglePos = new();

        /// <summary>
        /// 当前显示点位
        /// </summary>
        [ObservableProperty]
        private CaliBoardAnglePos selectedCaliBoardAnglePos;


        private RowColumn crossCenterData = new RowColumn();

        /// <summary>
        /// 十字中心点位数据
        /// </summary>
        public RowColumn CrossCenterData
        {
            get { return crossCenterData; }
            set { crossCenterData = value; OnPropertyChanged(); }
        }
        #endregion


        #region 构造函数
        /// <summary>
        /// 构造函数
        /// </summary>
        public CaliBoardRotAngleViewModel()
        {
            CaliperService = NavService.Services?.GetService<ICaliperService>();
        }
        #endregion

        #region 普通方法
        /// <summary>
        /// 获取十字中心
        /// </summary>
        /// <returns></returns>
        [RelayCommand]
        private async Task GetCrossCenter()
        {
            await Task.Run(() =>
            {
                HTuple matchRow = new HTuple(), matchCol = new HTuple(), matchAngle = new HTuple(), matchScore = new HTuple();
                HObject ImageReduc = null;
                HObject ho_Edges = null;
                HObject ho_ContoursSplit = null;
                HObject ho_SelectedContours = null;
                HObject ho_Cross = null, ho_Cross1 = null;
                HObject Image = new HObject();
                HObject EmphaImage = new HObject();
                HTuple hv_HomMat2D = new HTuple();
                HObject hv_transRectangle2l = new HObject();
                HObject ho_RegionContour = new HObject();
                HObject ho_ContoursAffineTrans = new HObject();

                //1、匹配模板  仿射变化 得到变化后的十字中心位置 
                try
                {
                    if (CurrentFrameData == null)
                    {
                        LogService.Instance.Error("当前无图片，无法执行匹配", LogSource);
                        return;
                    }
                    if (modelHandle == null)
                    {
                        LogService.Instance.Error("未创建模板，无法执行匹配", LogSource);
                        return;
                    }
                    if (CreateModelRoi == null)
                    {
                        LogService.Instance.Error("没有ROI数据，无法执行匹配", LogSource);
                        return;
                    }

                    double refRow = CreateModelRoi.CenterRow;
                    double refCol = CreateModelRoi.CenterCol;
                    double reflength1 = CreateModelRoi.GetLength1();
                    double reflength2 = CreateModelRoi.GetLength2();

                    double refPhi = CreateModelRoi.GetPhi();
                    if (double.IsNaN(refPhi) || reflength1 == 0 || reflength2 == 0)
                    {
                        LogService.Instance.Error("没有ROI 数据，无法执行匹配", LogSource);
                        return;
                    }

                    // 形状模板匹配
                    HOperatorSet.FindShapeModel(
                               CurrentFrameData.ToHObject(),                          // 输入图像
                               modelHandle,                // 模板句柄
                               new HTuple(-Math.PI),           // 起始角度
                               new HTuple(2 * Math.PI),        // 角度范围
                               new HTuple(0.5),                // 最小匹配分数
                               new HTuple(1),                  // 最大匹配数量
                               new HTuple(0.5),                // 最大重叠
                               "least_squares",                // 子像素精度
                               new HTuple(0),                  // 金字塔层级
                               new HTuple(0.9),                // 贪婪度
                               out matchRow,
                               out matchCol,
                               out matchAngle,
                               out matchScore);

                    // 验证匹配结果
                    if (matchScore.Length == 0 || matchScore.D < 0.5)
                    {
                        LogService.Instance.Error($"模板匹配失败，分数: {(matchScore.Length > 0 ? matchScore.D.ToString("F3") : "无")}");
                        matchRow.Dispose();
                        matchCol.Dispose();
                        ImageReduc?.Dispose();
                        Image.Dispose();
                        ho_Edges?.Dispose();
                        ho_ContoursSplit?.Dispose();
                        ho_SelectedContours?.Dispose();
                        ho_Cross?.Dispose();
                        EmphaImage.Dispose();
                        matchAngle.Dispose();
                        hv_transRectangle2l.Dispose();
                        ho_ContoursAffineTrans.Dispose();
                        hv_HomMat2D.Dispose();
                        matchScore.Dispose();
                        return;
                    }

                    hv_HomMat2D.Dispose();
                    //计算从"原始位置"到"匹配位置"的变换矩阵
                    HOperatorSet.VectorAngleToRigid(refRow, refCol, 0, matchRow, matchCol, matchAngle, out hv_HomMat2D);

                    // 对 ROI 进行仿射变换
                    double row, col, phi, length1, length2;
                    CaliperService.TransformRectangle2(hv_HomMat2D, refRow, refCol, refPhi, reflength1, reflength2, out row, out col, out phi, out length1, out length2);

                    //找到变换后的ROI位置
                    HOperatorSet.GenRectangle2(out hv_transRectangle2l, row, col, phi, length1, length2);
                    Image = CurrentFrameData.ToHObject();
                    HOperatorSet.Emphasize(Image, out EmphaImage, 7, 7, 1.2);
                    HOperatorSet.ReduceDomain(EmphaImage, hv_transRectangle2l, out ImageReduc);
                    // 亚像素边缘检测
                    HOperatorSet.EdgesSubPix(ImageReduc, out ho_Edges, "canny", 1, 20, 40);

                    // 分割轮廓为直线段
                    HOperatorSet.SegmentContoursXld(ho_Edges, out ho_ContoursSplit, "lines", 5, 4, 2);

                    // 选择长度在30-2000之间的轮廓
                    HOperatorSet.SelectContoursXld(ho_ContoursSplit, out ho_SelectedContours,
                        "contour_length", 30, 2000, -0.5, 0.5);

                    // 拟合直线
                    HTuple hv_RowBegin, hv_ColBegin, hv_RowEnd, hv_ColEnd;
                    HTuple hv_Nr, hv_Nc, hv_Dist;
                    HOperatorSet.FitLineContourXld(ho_SelectedContours, "tukey", -1, 0, 5, 2,
                        out hv_RowBegin, out hv_ColBegin, out hv_RowEnd, out hv_ColEnd,
                        out hv_Nr, out hv_Nc, out hv_Dist);

                    // 获取直线数量
                    int numLines = hv_Nr.TupleLength();

                    if (numLines < 4)
                    {
                        Console.WriteLine("检测到的直线数量不足!");
                        return;
                    }

                    double minLineLength = 40;

                    // 初始化水平和垂直直线数组
                    HTuple hv_HorizRowBegin = new HTuple();
                    HTuple hv_HorizColBegin = new HTuple();
                    HTuple hv_HorizRowEnd = new HTuple();
                    HTuple hv_HorizColEnd = new HTuple();
                    HTuple hv_HorizNr = new HTuple();
                    HTuple hv_HorizNc = new HTuple();
                    HTuple hv_HorizDist = new HTuple();

                    HTuple hv_VertRowBegin = new HTuple();
                    HTuple hv_VertColBegin = new HTuple();
                    HTuple hv_VertRowEnd = new HTuple();
                    HTuple hv_VertColEnd = new HTuple();
                    HTuple hv_VertNr = new HTuple();
                    HTuple hv_VertNc = new HTuple();
                    HTuple hv_VertDist = new HTuple();

                    // 遍历所有直线，分类为水平线和垂直线
                    for (int i = 0; i < numLines; i++)
                    {
                        // 计算直线长度
                        HTuple hv_LineLength;
                        HOperatorSet.DistancePp(
                            hv_RowBegin.TupleSelect(i),
                            hv_ColBegin.TupleSelect(i),
                            hv_RowEnd.TupleSelect(i),
                            hv_ColEnd.TupleSelect(i),
                            out hv_LineLength);

                        if (hv_LineLength.D > minLineLength)
                        {
                            // 计算直线角度（与水平方向的夹角）
                            HTuple hv_PhiAngle = (hv_RowEnd.TupleSelect(i) - hv_RowBegin.TupleSelect(i))
                                .TupleAtan2(hv_ColEnd.TupleSelect(i) - hv_ColBegin.TupleSelect(i));
                            HTuple hv_Angle = hv_PhiAngle.TupleDeg();

                            double absAngle = Math.Abs(hv_Angle.D);

                            // 判断是水平线还是垂直线
                            // 水平线: 角度接近 0° 或 180°
                            // 垂直线: 角度接近 90° 或 -90°
                            if (absAngle < 30 || absAngle > 150)
                            {
                                // 水平方向直线
                                hv_HorizRowBegin = hv_HorizRowBegin.TupleConcat(hv_RowBegin.TupleSelect(i));
                                hv_HorizColBegin = hv_HorizColBegin.TupleConcat(hv_ColBegin.TupleSelect(i));
                                hv_HorizRowEnd = hv_HorizRowEnd.TupleConcat(hv_RowEnd.TupleSelect(i));
                                hv_HorizColEnd = hv_HorizColEnd.TupleConcat(hv_ColEnd.TupleSelect(i));
                                hv_HorizNr = hv_HorizNr.TupleConcat(hv_Nr.TupleSelect(i));
                                hv_HorizNc = hv_HorizNc.TupleConcat(hv_Nc.TupleSelect(i));
                                hv_HorizDist = hv_HorizDist.TupleConcat(hv_Dist.TupleSelect(i));
                            }
                            else
                            {
                                // 垂直方向直线
                                hv_VertRowBegin = hv_VertRowBegin.TupleConcat(hv_RowBegin.TupleSelect(i));
                                hv_VertColBegin = hv_VertColBegin.TupleConcat(hv_ColBegin.TupleSelect(i));
                                hv_VertRowEnd = hv_VertRowEnd.TupleConcat(hv_RowEnd.TupleSelect(i));
                                hv_VertColEnd = hv_VertColEnd.TupleConcat(hv_ColEnd.TupleSelect(i));
                                hv_VertNr = hv_VertNr.TupleConcat(hv_Nr.TupleSelect(i));
                                hv_VertNc = hv_VertNc.TupleConcat(hv_Nc.TupleSelect(i));
                                hv_VertDist = hv_VertDist.TupleConcat(hv_Dist.TupleSelect(i));
                            }
                        }
                    }

                    // 检查是否有足够的直线
                    int numHoriz = hv_HorizNr.TupleLength();
                    int numVert = hv_VertNr.TupleLength();

                    if (numHoriz < 2 || numVert < 2)
                    {
                        Console.WriteLine("水平或垂直直线数量不足!");
                        return;
                    }

                    // ****************** 计算水平矩形的中心线 **********************
                    // 对水平线按Dist排序
                    HTuple hv_SortedIndicesH;
                    HOperatorSet.TupleSortIndex(hv_HorizDist, out hv_SortedIndicesH);


                    HTuple hv_HorizLine1_Nr = hv_HorizNr.TupleSelect(hv_SortedIndicesH.TupleSelect(0));
                    HTuple hv_HorizLine1_Nc = hv_HorizNc.TupleSelect(hv_SortedIndicesH.TupleSelect(0));
                    HTuple hv_HorizLine1_Dist = hv_HorizDist.TupleSelect(hv_SortedIndicesH.TupleSelect(0));


                    HTuple hv_HorizLine2_Nr = hv_HorizNr.TupleSelect(hv_SortedIndicesH.TupleSelect(numHoriz - 1));
                    HTuple hv_HorizLine2_Nc = hv_HorizNc.TupleSelect(hv_SortedIndicesH.TupleSelect(numHoriz - 1));
                    HTuple hv_HorizLine2_Dist = hv_HorizDist.TupleSelect(hv_SortedIndicesH.TupleSelect(numHoriz - 1));

                    // 计算水平矩形中心线（Hesse范式平均）
                    HTuple hv_HorizCenter_Nr = (hv_HorizLine1_Nr + hv_HorizLine2_Nr) / 2.0;
                    HTuple hv_HorizCenter_Nc = (hv_HorizLine1_Nc + hv_HorizLine2_Nc) / 2.0;
                    HTuple hv_HorizCenter_Dist = (hv_HorizLine1_Dist + hv_HorizLine2_Dist) / 2.0;

                    // ****************** 计算垂直矩形的中心线 **********************
                    // 对垂直线按Dist排序
                    HTuple hv_SortedIndicesV;
                    HOperatorSet.TupleSortIndex(hv_VertDist, out hv_SortedIndicesV);

                    // 取最小和最大Dist的两条线（左边和右边）
                    HTuple hv_VertLine1_Nr = hv_VertNr.TupleSelect(hv_SortedIndicesV.TupleSelect(0));
                    HTuple hv_VertLine1_Nc = hv_VertNc.TupleSelect(hv_SortedIndicesV.TupleSelect(0));
                    HTuple hv_VertLine1_Dist = hv_VertDist.TupleSelect(hv_SortedIndicesV.TupleSelect(0));

                    HTuple hv_VertLine2_Nr = hv_VertNr.TupleSelect(hv_SortedIndicesV.TupleSelect(numVert - 1));
                    HTuple hv_VertLine2_Nc = hv_VertNc.TupleSelect(hv_SortedIndicesV.TupleSelect(numVert - 1));
                    HTuple hv_VertLine2_Dist = hv_VertDist.TupleSelect(hv_SortedIndicesV.TupleSelect(numVert - 1));

                    // 计算垂直矩形中心线（Hesse范式平均）
                    HTuple hv_VertCenter_Nr = (hv_VertLine1_Nr + hv_VertLine2_Nr) / 2.0;
                    HTuple hv_VertCenter_Nc = (hv_VertLine1_Nc + hv_VertLine2_Nc) / 2.0;
                    HTuple hv_VertCenter_Dist = (hv_VertLine1_Dist + hv_VertLine2_Dist) / 2.0;

                    // ****************** 求两条中心线的交点（十字中心）**********************
                    // 使用Hesse范式求交点
                    // Nr * Row + Nc * Col = Dist
                    // 构建线性方程组并求解

                    // 计算行列式
                    HTuple hv_Det = (hv_HorizCenter_Nr * hv_VertCenter_Nc) -
                                   (hv_HorizCenter_Nc * hv_VertCenter_Nr);

                    if (Math.Abs(hv_Det.D) < 1e-10)
                    {
                        Console.WriteLine("两条中心线平行，无法求交点!");
                        return;
                    }

                    // 克莱姆法则求解
                    HTuple hv_CenterRow = ((hv_HorizCenter_Dist * hv_VertCenter_Nc) -
                                          (hv_VertCenter_Dist * hv_HorizCenter_Nc)) / hv_Det;
                    HTuple hv_CenterCol = ((hv_HorizCenter_Nr * hv_VertCenter_Dist) -
                                          (hv_VertCenter_Nr * hv_HorizCenter_Dist)) / hv_Det;

                    RowColumn pos = new RowColumn()
                    {
                        Row = hv_CenterRow.D,
                        Column = hv_CenterCol.D
                    };

                    CrossCenterData = pos;

                    // 生成中心点的十字标记
                    ho_Cross?.Dispose();
                    HOperatorSet.GenCrossContourXld(out ho_Cross, hv_CenterRow, hv_CenterCol, 6, 0.785398);


                    hv_HorizRowBegin?.Dispose();
                    hv_HorizColBegin?.Dispose();
                    hv_HorizRowEnd?.Dispose();
                    hv_HorizColEnd?.Dispose();
                    hv_HorizNr?.Dispose();
                    hv_HorizNc?.Dispose();
                    hv_HorizDist?.Dispose();

                    hv_VertRowBegin?.Dispose();
                    hv_VertColBegin?.Dispose();
                    hv_VertRowEnd?.Dispose();
                    hv_VertColEnd?.Dispose();
                    hv_VertNr?.Dispose();
                    hv_VertNc?.Dispose();
                    hv_VertDist?.Dispose();
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"模板匹配异常: {ex.Message}", LogSource);
                    return;
                }
                finally
                {
                    Image.Dispose();
                    EmphaImage.Dispose();
                    matchRow.Dispose();
                    ImageReduc?.Dispose();
                    ho_Edges?.Dispose();
                    ho_ContoursSplit?.Dispose();
                    ho_SelectedContours?.Dispose();
                    ho_Cross?.Dispose();
                    matchCol.Dispose();
                    matchAngle.Dispose();
                    hv_transRectangle2l.Dispose();
                    ho_ContoursAffineTrans.Dispose();
                    hv_HomMat2D.Dispose();
                    matchScore.Dispose();
                }
            });
        }


        /// <summary>
        /// 创建模板
        /// </summary>
        [RelayCommand]
        private async Task CreatePattern()
        {
            await Task.Run(() =>
            {
                HObject ho_Image, ho_ROI_0, ho_ImageReduced;
                HObject EmphaImage = new HObject();

                // Local control variables 

                HTuple hv_WindowHandle = new HTuple(), hv_Row1 = new HTuple();
                HTuple hv_Column1 = new HTuple(), hv_Row2 = new HTuple();
                HTuple hv_Column2 = new HTuple(), hv_ModelID = new HTuple();
                // Initialize local and output iconic variables 
                HOperatorSet.GenEmptyObj(out ho_Image);
                HOperatorSet.GenEmptyObj(out ho_ROI_0);
                HOperatorSet.GenEmptyObj(out ho_ImageReduced);

                try
                {
                    if (CurrentFrameData == null)
                    {
                        MessageBox.Show("请先获取图像", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    if (SelectedRoi == null || SelectedRoi.Region == null)
                    {
                        MessageBox.Show("请先绘制ROI区域作为模板区域", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    if (CaliService == null)
                    {
                        MessageBox.Show("标定服务未初始化", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    IsBusy = true;

                    // 获取当前图像
                    using HObject image = CurrentFrameData.ToHObject();

                    // 使用选中的ROI作为模板区域
                    CreateModelRoi = SelectedRoi.DeepCopy();

                    ho_ImageReduced.Dispose();
                    HOperatorSet.Emphasize(image, out EmphaImage, 7, 7, 1.2);
                    HOperatorSet.ReduceDomain(EmphaImage, CreateModelRoi.Region, out ho_ImageReduced);

                    // 创建形状模板
                    HOperatorSet.CreateShapeModel(
                        ho_ImageReduced,
                        "auto",
                        -0.1,
                        0.2,
                        "auto",
                        "none",
                        "use_polarity",
                        "auto",
                        "auto",
                        out modelHandle);

                    LogService.Instance.Info("模板创建成功！");
                }
                catch (Exception ex)
                {

                    LogService.Instance.Error($"创建模板失败: {ex.Message}", LogSource);
                    MessageBox.Show($"创建模板失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    IsBusy = false;
                    ho_ROI_0.Dispose();
                    ho_ImageReduced.Dispose();

                    hv_WindowHandle.Dispose();
                    hv_Row1.Dispose();
                    hv_Column1.Dispose();
                    hv_Row2.Dispose();
                    hv_Column2.Dispose();
                    hv_ModelID.Dispose();
                }
            });
        }

        /// <summary>
        /// 添加点位
        /// </summary>
        /// <returns></returns>
        [RelayCommand]
        public void AddCurrentPos()
        {
            CaliBoardAnglePos caliBoardAnglePos = new CaliBoardAnglePos()
            {
                X = MotionService!.AxisX!.GetPosition(),
                Y = MotionService!.AxisY!.GetPosition(),
                Z = MotionService!.AxisZ!.GetPosition(),
                Index = CaliBoardAnglePos.Count + 1
            };

            CaliBoardAnglePos.Add(caliBoardAnglePos);
        }

        [RelayCommand]
        public void UpdateSelectedPos(CaliBoardAnglePos? position)
        {
            if (position == null) return;

            position.X = MotionService!.AxisX!.GetPosition();  // 获取当前X轴位置
            position.Y = MotionService!.AxisY!.GetPosition(); ;  // 获取当前Y轴位置
            position.Z = MotionService!.AxisZ!.GetPosition(); ;  // 获取当前Z轴位置
        }

        [RelayCommand]
        public void DelSelectedPos(CaliBoardAnglePos? position)
        {
            if (position == null) return;
            var selpos = CaliBoardAnglePos.Where(s => s.Index == position!.Index).First();
            if (selpos != null)
            {
                CaliBoardAnglePos.Remove(selpos);
            }
        }

        [RelayCommand]
        public void DelAllPos(CaliBoardAnglePos? position)
        {
            CaliBoardAnglePos.Clear();
        }


        /// <summary>
        /// 移动到该点位
        /// </summary>
        /// <param name="position"></param>
        /// <returns></returns>
        [RelayCommand]
        public async Task MoveToSelectedPos(CaliBoardAnglePos? position)
        {
            // 优先使用传入的参数，否则使用选中项
            var targetPos = position ?? SelectedCaliBoardAnglePos;

            if (targetPos == null)
            {
                LogService.Instance.Error("未选择需要运动的点位", LogSource);
                MessageBox.Show("请选择要移动的点位", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                IsBusy = true;
                LogService.Instance.Info($"正在移动到点位 {targetPos.Index}...", LogSource);

                // 将同步的运动操作放到后台线程执行，不阻塞UI
                bool res = await Task.Run(() => MotionService!.AxesAbsMove3D(targetPos));

                if (res)
                {
                    LogService.Instance.Info($"成功移动到点位 {targetPos.Index}: X={targetPos.X:F3}, Y={targetPos.Y:F3}", LogSource);
                }
                else
                {
                    MessageBox.Show($"运动到点位 {targetPos.Index} 失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    LogService.Instance.Error($"运动到点位 {targetPos.Index} 失败", LogSource);
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"移动到点位异常: {ex.Message}", LogSource);
                MessageBox.Show($"移动失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }
        #endregion
    }
}
