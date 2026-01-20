using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HalconDotNet;
using HandyControl.Controls;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera.ROI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Controls.ViewModels.Camera
{
    public partial class EraserToolWindowViewModel : DialogViewModelBase
    {
        /// <summary>
        /// Halcon 窗口句柄
        /// </summary>
        private HWindow hWindow;
        public HWindow HWindow
        {
            get => hWindow;
            set
            {
                hWindow = value;
                OnPropertyChanged();
                OnHWindowReady();
            }
        }

        public EraserToolInfo EraserToolInfo { get; set; }

        private HObject reducedImage = new HObject();

        [ObservableProperty]
        private int defminThreshold = 0;

        [ObservableProperty]
        private int defmaxThreshold = 255;

        private RoiItem currenRoiItem;
        public RoiItem CurrenRoiItem
        {
            get { return currenRoiItem; }
            set { currenRoiItem = value; OnPropertyChanged(); }
        }

        private EraserToolType erasertoolType = EraserToolType.None;
        public EraserToolType ErasertoolType
        {
            get { return erasertoolType; }
            set { erasertoolType = value; OnPropertyChanged(); }
        }

        private double minThreshold = 0;
        public double MinThreshold
        {
            get => minThreshold;
            set
            {
                double newValue = Math.Min(value, maxThreshold);
                if (SetProperty(ref minThreshold, newValue)) { }
            }
        }

        private double maxThreshold = 255;
        public double MaxThreshold
        {
            get => maxThreshold;
            set
            {
                double newValue = Math.Max(value, minThreshold);
                if (SetProperty(ref maxThreshold, newValue)) { }
            }
        }

        [ObservableProperty]
        private double brushSize = 20;

        // ========== 新增属性 ==========

        /// <summary>
        /// 是否正在绘制
        /// </summary>
        private bool isDrawing = false;
        public bool IsDrawing
        {
            get => isDrawing;
            set => SetProperty(ref isDrawing, value);
        }

        private bool canMoveImage = true;
        /// <summary>
        /// 是否允许移动图像
        /// </summary>
        public bool CanMoveImage
        {
            get => canMoveImage;
            set => SetProperty(ref canMoveImage, value);
        }

        /// <summary>
        /// 是否处于画笔模式（擦除或添加）
        /// </summary>
        private bool isBrushMode = false;
        public bool IsBrushMode
        {
            get => isBrushMode;
            set => SetProperty(ref isBrushMode, value);
        }

        /// <summary>
        /// 当前编辑的区域（用于画笔操作）
        /// </summary>
        private HObject editingRegion;
        public HObject EditingRegion
        {
            get => editingRegion;
            set
            {
                editingRegion?.Dispose();
                editingRegion = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 刷新显示的Action，由View注入
        /// </summary>
        public Action RefreshDisplayAction { get; set; }

        /// <summary>
        /// 更新画笔预览的Action，由View注入
        /// </summary>
        public Action<double, double, bool> UpdateBrushPreviewAction { get; set; }

        public EraserToolWindowViewModel()
        {
        }

        // ========== 命令实现 ==========

        /// <summary>
        /// 开始擦除模式
        /// </summary>
        [RelayCommand]
        private void StartErase()
        {
            EnterBrushMode(EraserToolType.Subtract);
        }

        /// <summary>
        /// 开始添加模式
        /// </summary>
        [RelayCommand]
        private void StartAdd()
        {
            EnterBrushMode(EraserToolType.Union);
        }

        [RelayCommand]
        private void Confirm()
        {
            EraserToolInfo.Roiitem = CurrenRoiItem;
            HOperatorSet.CopyObj(CurrenRoiItem.Region, out EraserToolInfo.Roiitem.Region, 1, -1);
            CloseDialog(ButtonResult.Cancel, EraserToolInfo);
        }

        /// <summary>
        /// 进入画笔模式
        /// </summary>
        private void EnterBrushMode(EraserToolType mode)
        {
            // 如果点击同一个按钮，则退出模式
            if (IsBrushMode && ErasertoolType == mode)
            {
                ExitBrushMode();
                return;
            }

            ErasertoolType = mode;
            IsBrushMode = true;

            // 分离 DrawingObject，避免干扰画笔操作
            if (CurrenRoiItem?.DrawingObject != null)
            {
                DetachROI(CurrenRoiItem);
            }

            // 初始化编辑区域（复制当前阈值区域或ROI区域）
            InitializeEditingRegion();

            // 刷新显示
            RefreshBrushDisplay();

            LogService.Instance.Info($"进入{(mode == EraserToolType.Subtract ? "擦除" : "添加")}模式");
        }

        /// <summary>
        /// 退出画笔模式
        /// </summary>
        public void ExitBrushMode()
        {
            IsBrushMode = false;
            IsDrawing = false;
            ErasertoolType = EraserToolType.None;

            if (CurrenRoiItem?.DrawingObject != null)
            {
                AttachROI(CurrenRoiItem);
            }

            // 隐藏预览
            UpdateBrushPreviewAction?.Invoke(0, 0, false);

            LogService.Instance.Info("退出画笔模式");
        }

        /// <summary>
        /// 初始化编辑区域
        /// </summary>
        private void InitializeEditingRegion()
        {
            // 如果有阈值分割的结果，使用它；否则使用ROI区域
            if (reducedImage != null && reducedImage.IsInitialized())
            {
                HOperatorSet.CopyObj(reducedImage, out HObject copyRegion, 1, -1);
                EditingRegion = copyRegion;
            }
            else if (CurrenRoiItem?.Region != null && CurrenRoiItem.Region.IsInitialized())
            {
                HOperatorSet.CopyObj(CurrenRoiItem.Region, out HObject copyRegion, 1, -1);
                EditingRegion = copyRegion;
            }
        }

        // ========== 鼠标事件处理 ==========

        /// <summary>
        /// 鼠标按下
        /// </summary>
        public void OnMouseDown(double row, double col, int button)
        {
            // 只处理左键
            if (button != 1) return;

            if (!IsBrushMode) return;

            CanMoveImage = false;
            IsDrawing = true;
            ApplyBrush(row, col);
        }

        /// <summary>
        /// 鼠标移动
        /// </summary>
        public void OnMouseMove(double row, double col)
        {
            // 更新预览圆位置
            if (IsBrushMode)
            {
                UpdateBrushPreviewAction?.Invoke(row, col, true);
            }

            // 如果正在绘制，应用画笔
            if (IsDrawing && IsBrushMode)
            {
                ApplyBrush(row, col);
            }
        }

        /// <summary>
        /// 鼠标释放
        /// </summary>
        public void OnMouseUp(int button)
        {
            CanMoveImage = true;
            IsDrawing = false;
        }

        /// <summary>
        /// 鼠标离开窗口
        /// </summary>
        public void OnMouseLeave()
        {
            IsDrawing = false;
            if (IsBrushMode)
            {
                UpdateBrushPreviewAction?.Invoke(0, 0, false);
            }
        }

        /// <summary>
        /// 鼠标进入窗口
        /// </summary>
        public void OnMouseEnter()
        {
            if (IsBrushMode)
            {
                UpdateBrushPreviewAction?.Invoke(0, 0, true);
            }
        }

        // ========== 画笔核心逻辑 ==========

        /// <summary>
        /// 应用画笔效果
        /// </summary>
        private void ApplyBrush(double row, double col)
        {
            if (EditingRegion == null || !EditingRegion.IsInitialized())
            {
                InitializeEditingRegion();
                if (EditingRegion == null) return;
            }

            try
            {
                // 创建画笔圆形区域（半径为 BrushSize 的一半）
                double radius = BrushSize / 2.0;
                if (radius < 1) radius = 1;

                HOperatorSet.GenCircle(out HObject brushCircle, row, col, radius);

                HObject newRegion;

                if (ErasertoolType == EraserToolType.Subtract)
                {
                    // 差集 - 擦除：从当前区域中减去画笔区域
                    HOperatorSet.Difference(EditingRegion, brushCircle, out newRegion);
                }
                else // Union
                {
                    // 并集 - 添加：将画笔区域添加到当前区域
                    HOperatorSet.Union2(EditingRegion, brushCircle, out newRegion);
                }

                // 更新编辑区域
                EditingRegion?.Dispose();
                EditingRegion = newRegion;

                // 同步更新到 reducedImage（阈值区域）
                reducedImage?.Dispose();
                HOperatorSet.CopyObj(EditingRegion, out reducedImage, 1, -1);

                brushCircle.Dispose();

                // 刷新显示
                RefreshBrushDisplay();
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"ApplyBrush Error: {ex.Message}");
            }
        }

        /// <summary>
        /// 刷新画笔模式下的显示
        /// </summary>
        private void RefreshBrushDisplay()
        {
            if (hWindow == null) return;

            try
            {
                // 显示原始图像
                DisplayImage();

                // 显示ROI边框
                if (CurrenRoiItem?.Region != null && CurrenRoiItem.Region.IsInitialized())
                {
                    HOperatorSet.SetColor(hWindow, CurrenRoiItem.DrawColor ?? "blue");
                    HOperatorSet.SetDraw(hWindow, "margin");
                    HOperatorSet.SetLineWidth(hWindow, 1);
                    HOperatorSet.DispObj(CurrenRoiItem.Region, hWindow);
                }

                // 显示编辑中的区域
                if (EditingRegion != null && EditingRegion.IsInitialized())
                {
                    // 设置半透明填充显示
                    HOperatorSet.SetColor(hWindow, "green");

                    HOperatorSet.DispObj(EditingRegion, hWindow);
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"RefreshBrushDisplay Error: {ex.Message}");
            }
        }

        // ========== 原有方法（保持不变或微调） ==========

        private void OnHWindowReady()
        {
            if (hWindow == null) return;

            HOperatorSet.GetImageSize(EraserToolInfo.Image, out HTuple width, out HTuple height);
            HOperatorSet.SetPart(hWindow, 0, 0, height - 1, width - 1);

            DisplayImage();
            if (CurrenRoiItem == null) return;
            if (CurrenRoiItem.DrawingObject == null || !CurrenRoiItem.DrawingObject.IsInitialized())
            {
                CurrenRoiItem.CreateDrawingObject();
            }
            CurrenRoiItem.DrawingObject?.OnDrag(OnROIDragCallback);
            CurrenRoiItem.DrawingObject?.OnResize(OnROIDragCallback);
            CurrenRoiItem.DrawingObject?.OnSelect(OnROIDragCallback);
            GenerateParameter();
            CurrenRoiItem.DrawingObject?.SetDrawingObjectParams("color", CurrenRoiItem.DrawColor);
            AttachROI(CurrenRoiItem);
        }

        public void DisplayImage()
        {
            if (hWindow == null || EraserToolInfo?.Image == null) return;

            try
            {
                HOperatorSet.ClearWindow(hWindow);
                HOperatorSet.DispObj(EraserToolInfo.Image, hWindow);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"DisplayImage Error: {ex.Message}");
            }
        }

        [RelayCommand]
        public async Task ThresholdChanged()
        {
            // 如果在画笔模式，退出
            if (IsBrushMode)
            {
                ExitBrushMode();
            }
            await RefreshThresholdAsync();
        }

        private async Task RefreshThresholdAsync()
        {
            if (EraserToolInfo == null || EraserToolInfo.Image == null || CurrenRoiItem?.Region == null || hWindow == null)
                return;

            HObject newReducedImage = null;
            HObject thresholdRegion = null;
            try
            {
                await Task.Run(() =>
                {
                    try
                    {
                        HOperatorSet.ReduceDomain(EraserToolInfo.Image, CurrenRoiItem.Region, out newReducedImage);
                        HOperatorSet.Threshold(newReducedImage, out thresholdRegion, MinThreshold, MaxThreshold);
                    }
                    catch (HOperatorException ex)
                    {
                        Debug.WriteLine($"Halcon 错误: {ex.Message}");
                    }
                });

                if (thresholdRegion != null && thresholdRegion.IsInitialized())
                {
                    reducedImage?.Dispose();
                    reducedImage = thresholdRegion;

                    DisplayImage();

                    HOperatorSet.SetColor(hWindow, "green");
                    HOperatorSet.SetDraw(hWindow, "margin");
                    HOperatorSet.DispObj(reducedImage, hWindow);
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"RefreshThreshold Error: {ex.Message}");
            }
            finally
            {
                newReducedImage?.Dispose();
            }
        }

        private void GenerateParameter()
        {
            switch (CurrenRoiItem.RoiType)
            {
                case RoiType.Rectangle:
                    int Row1 = CurrenRoiItem.DrawingObject.GetDrawingObjectParams("row1");
                    int Col1 = CurrenRoiItem.DrawingObject.GetDrawingObjectParams("column1");
                    int Row2 = CurrenRoiItem.DrawingObject.GetDrawingObjectParams("row2");
                    int Col2 = CurrenRoiItem.DrawingObject.GetDrawingObjectParams("column2");
                    CurrenRoiItem.X = Col1;
                    CurrenRoiItem.Y = Row1;
                    CurrenRoiItem.Width = Col2 - Col1;
                    CurrenRoiItem.Height = Row2 - Row1;
                    HOperatorSet.GenRectangle1(out CurrenRoiItem.Region, Row1, Col1, Row2, Col2);
                    break;
                case RoiType.RotatedRectangle:
                    CurrenRoiItem.Row = CurrenRoiItem.DrawingObject.GetDrawingObjectParams("row");
                    CurrenRoiItem.Col = CurrenRoiItem.DrawingObject.GetDrawingObjectParams("column");
                    CurrenRoiItem.Phi = CurrenRoiItem.DrawingObject.GetDrawingObjectParams("phi");
                    CurrenRoiItem.Length1 = CurrenRoiItem.DrawingObject.GetDrawingObjectParams("length1");
                    CurrenRoiItem.Length2 = CurrenRoiItem.DrawingObject.GetDrawingObjectParams("length2");
                    HOperatorSet.GenRectangle2(out CurrenRoiItem.Region, CurrenRoiItem.Row, CurrenRoiItem.Col, CurrenRoiItem.Phi, CurrenRoiItem.Length1, CurrenRoiItem.Length2);
                    break;
                case RoiType.Circle:
                    CurrenRoiItem.Row = CurrenRoiItem.DrawingObject.GetDrawingObjectParams("row");
                    CurrenRoiItem.Col = CurrenRoiItem.DrawingObject.GetDrawingObjectParams("column");
                    CurrenRoiItem.Radius = CurrenRoiItem.DrawingObject.GetDrawingObjectParams("radius");
                    HOperatorSet.GenCircle(out CurrenRoiItem.Region, CurrenRoiItem.Row, CurrenRoiItem.Col, CurrenRoiItem.Radius);
                    break;
                case RoiType.Ellipse:
                    CurrenRoiItem.Row = CurrenRoiItem.DrawingObject.GetDrawingObjectParams("row");
                    CurrenRoiItem.Col = CurrenRoiItem.DrawingObject.GetDrawingObjectParams("column");
                    CurrenRoiItem.Phi = CurrenRoiItem.DrawingObject.GetDrawingObjectParams("phi");
                    CurrenRoiItem.Radius1 = CurrenRoiItem.DrawingObject.GetDrawingObjectParams("radius1");
                    CurrenRoiItem.Radius2 = CurrenRoiItem.DrawingObject.GetDrawingObjectParams("radius2");
                    HOperatorSet.GenEllipse(out CurrenRoiItem.Region, CurrenRoiItem.Row, CurrenRoiItem.Col, CurrenRoiItem.Phi, CurrenRoiItem.Radius1, CurrenRoiItem.Radius2);
                    break;
                default:
                    return;
            }
        }

        public void AttachROI(RoiItem roi)
        {
            if (HWindow == null || roi?.DrawingObject == null) return;
            try
            {
                HWindow.AttachDrawingObjectToWindow(roi.DrawingObject);
            }
            catch { }
        }

        public void OnROIDragCallback(HDrawingObject dobj, HWindow window, string type)
        {
            GenerateParameter();
        }

        public void DetachROI(RoiItem roi)
        {
            if (HWindow == null || roi?.DrawingObject == null) return;
            try
            {
                HWindow.DetachDrawingObjectFromWindow(roi.DrawingObject);
            }
            catch { }
        }

        public override void OnDialogOpened(object parameter)
        {
            if (parameter == null) return;
            if (parameter is EraserToolInfo eraserToolInfo)
            {
                EraserToolInfo = eraserToolInfo;

                CurrenRoiItem = new RoiItem()
                {
                    RoiName = EraserToolInfo.Roiitem.RoiName,
                    RoiType = EraserToolInfo.Roiitem.RoiType,
                    DrawColor = EraserToolInfo.Roiitem.DrawColor,
                    IsVisible = EraserToolInfo.Roiitem.IsVisible,
                    LineWidth = EraserToolInfo.Roiitem.LineWidth,
                    Description = EraserToolInfo.Roiitem.Description,
                    X = EraserToolInfo.Roiitem.X,
                    Y = EraserToolInfo.Roiitem.Y,
                    Width = EraserToolInfo.Roiitem.Width,
                    Height = EraserToolInfo.Roiitem.Height,
                    Row = EraserToolInfo.Roiitem.Row,
                    Col = EraserToolInfo.Roiitem.Col,
                    Phi = EraserToolInfo.Roiitem.Phi,
                    Length1 = EraserToolInfo.Roiitem.Length1,
                    Length2 = EraserToolInfo.Roiitem.Length2,
                    Radius = EraserToolInfo.Roiitem.Radius,
                    Radius1 = EraserToolInfo.Roiitem.Radius1,
                    Radius2 = EraserToolInfo.Roiitem.Radius2,
                };
            }
        }

        /// <summary>
        /// 获取最终编辑结果
        /// </summary>
        public HObject GetResultRegion()
        {
            if (EditingRegion != null && EditingRegion.IsInitialized())
            {
                HOperatorSet.CopyObj(EditingRegion, out HObject result, 1, -1);
                return result;
            }
            return reducedImage;
        }

        /// <summary>
        /// 清理资源
        /// </summary>
        public void Cleanup()
        {
            ExitBrushMode();
            EditingRegion?.Dispose();
            reducedImage?.Dispose();
        }
    }
}