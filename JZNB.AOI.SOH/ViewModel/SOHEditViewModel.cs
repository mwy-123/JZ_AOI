using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dm.util;
using HalconDotNet;
using HandyControl.Controls;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Camera;
using JZNB.AOI.Controls.ViewModels.CameraDebugCali;
using JZNB.AOI.Controls.Views.Camera;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.ROI;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.Model.UIInteraction;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Recipe;
using JZNB.AOI.Service.Recipe.Soh;
using JZNB.AOI.Service.Sensor;
using JZNB.AOI.Service.VisionService;
using JZNB.AOI.ViewTool.RecipeTool;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using ScottPlot;
using System;
using System.Collections.ObjectModel;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Path = System.IO.Path;


namespace JZNB.AOI.Recipe.SOH.ViewModel
{
    enum SOHMeasurePointType
    {
        //蓝色
        DieHeightPoint,
        //红色
        BoardHeightPoint,

        ThicknessPoint
    }
    public partial class SOHEditViewModel : RecipeEditViewModelBase, IRecipeEditViewModel
    {
        #region 私有字段

        private SOHModel _sohModel;
        private SOHMeasurePointType _DrawKind = SOHMeasurePointType.DieHeightPoint;
        private double _currentHeightReading = 0;
        private double _currentThicknessReading = 0;
        private int _crrentDieNum = -1;
        private string _currentSOHStatus = "未测量";
        private Brush _currentSOHStatusBrush = Brushes.Gray;
        private object? _currentFrameData;
        private MeasureRecipe? _currentRecipe;

        // 添加用于控制定时刷新的字段
        private CancellationTokenSource? _measureCancellationTokenSource;
        private DispatcherTimer? _refreshTimer;

        [ObservableProperty]
        private DrawWaferMapInfo _drawWaferMapInfo = new DrawWaferMapInfo();

        #endregion

        [ObservableProperty] private FrameData? unitMapImageSource;
        [ObservableProperty]
        private IImageDisplayInterface? unitMapDisplayService;
        #region 服务
        private readonly IMotionService _motionService;
        private readonly IHeightMeasureSensorService? _heightMeasureSensorService;
        private readonly IRecipeService _sohrunservice;
        #endregion

        #region SOH测量结果集合

        /// <summary>
        /// SOH测量结果集合，用于DataGrid绑定
        /// </summary>
        public ObservableCollection<SOHSingleMeasureResult> SOHResults { get; private set; } = new();

        #endregion

        #region IRecipeEditViewModel 实现

        public event Action<MeasureRecipe>? SaveRecipeDataEvent;

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            _currentRecipe = recipe;
            _sohModel = recipeModule as SOHModel ?? new SOHModel();
            if (!InitUI())
            {
                return;
            }
            LoadUnitMapFromWaferInfo();
        }
        public bool InitUI()
        {
            var unitRW = _currentRecipe.WaferUnitInfo.TemplateUnitRowColumn;
            var unit = _currentRecipe.WaferMapInfo.GetUnitByRowCol(unitRW);
            var waferUnitInfo = _currentRecipe.WaferUnitInfo;
            var waferInfo = _currentRecipe.WaferInfo;
            DrawWaferMapInfo = _currentRecipe.WaferMapInfo.GetDrawWaferInfo();
            _crrentDieNum = waferInfo.DieCount;
            DieIndexList.Clear();
            for (int i = 0; i < _crrentDieNum; i++)
            {
                DieIndexList.Add(i);
            }
            if (_crrentDieNum <= 0)
            {
                return false;
            }
            //Die个数与设定的Die个数不一致时，重置Die列表
            if (_crrentDieNum != _sohModel.DieList.Count)
            {
                _sohModel.DieList.Clear();
                for (int i = 0; i < _crrentDieNum; i++)
                {
                    _sohModel.DieList.Add(new SingleDieInfo());
                }
            }
            SelectedDieIndex = 0; // 默认选择第一个Die
            InitRoiItem();
            RefreshSOHResults();
            return true;
        }

        /// <summary>
        /// 刷新SOH测量结果集合
        /// </summary>
        private void RefreshSOHResults()
        {
            SOHResults.Clear();
            if (GlobalData.SOHMeasureResult?.SOHAllResult != null)
            {
                foreach (var result in GlobalData.SOHMeasureResult.SOHAllResult)
                {
                    SOHResults.Add(result);
                }
            }
        }

        public bool SaveRecipeData()
        {
            if (_currentRecipe == null) return false;

            try
            {
                // 触发保存事件，让上层处理Recipe保存逻辑
                SaveRecipeDataEvent?.Invoke(_currentRecipe);
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"保存Recipe数据失败: {ex.Message}");
                return false;
            }
        }

        public bool RunTeach()
        {
            try
            {
                if (_currentRecipe == null)
                {
                    System.Diagnostics.Debug.WriteLine("当前Recipe为空，无法执行SOH教学");
                    return false;
                }

                // 创建新的CancellationTokenSource
                _measureCancellationTokenSource = new CancellationTokenSource();

                // 启动定时器，每50毫秒刷新一次结果
                _refreshTimer = new DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(50)
                };
                _refreshTimer.Tick += (s, e) =>
                {
                    RefreshSOHResults();
                };
                _refreshTimer.Start();

                Task.Run(() =>
                {
                    try
                    {
                        _sohrunservice.Run(_currentRecipe, _measureCancellationTokenSource);
                        System.Diagnostics.Debug.WriteLine("SOH测量服务运行完成");
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"SOH测量服务运行异常: {ex.Message}");
                    }
                    finally
                    {
                        // 测量完成后停止定时器 - 修正这里
                        System.Windows.Application.Current.Dispatcher.BeginInvoke(() =>
                        {
                            RefreshSOHResults();
                            _refreshTimer?.Stop();
                            _refreshTimer = null;
                        });
                    }
                }, _measureCancellationTokenSource.Token);

                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public bool CancelTeach()
        {
            try
            {
                // 取消测量任务
                _measureCancellationTokenSource?.Cancel();

                // 停止定时器
                _refreshTimer?.Stop();
                _refreshTimer = null;

                System.Diagnostics.Debug.WriteLine("取消SOH教学模式");
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"取消SOH教学失败: {ex.Message}");
                return false;
            }
        }

        public void UnLoadedView(object sender, System.Windows.RoutedEventArgs e)
        {
            // 视图卸载时自动保存并清理资源
            SaveRecipeData();

            // 清理资源
            _measureCancellationTokenSource?.Cancel();
            _measureCancellationTokenSource?.Dispose();
            _refreshTimer?.Stop();
            _refreshTimer = null;
        }

        #endregion

        #region 构造函数

        public SOHEditViewModel()
        {
            _sohModel = new SOHModel();
            _motionService = NavContainer.NavService.Services?.GetRequiredService<IMotionService>();
            _heightMeasureSensorService = NavContainer.NavService.Services?.GetService<IHeightMeasureSensorService>();
            _sohrunservice = NavService.Services.GetRequiredKeyedService<IRecipeService>("SOH");
            Initialize();
        }

        public SOHEditViewModel(SOHModel sohModel)
        {
            _sohModel = sohModel ?? new SOHModel();
            _motionService = NavContainer.NavService.Services?.GetRequiredService<IMotionService>();
            _heightMeasureSensorService = NavContainer.NavService.Services?.GetService<IHeightMeasureSensorService>();
            Initialize();
        }

        #endregion

        #region SOH模型属性 - 直接暴露SOH模型的属性

        /// <summary>
        /// Die个数list，用于UI显示和选择
        /// </summary>
        public ObservableCollection<int> DieIndexList { get; } = new();

        /// <summary>
        /// 是否启用SOH测量功能
        /// </summary>
        public bool IsEnable
        {
            get => _sohModel.IsEnable;
            set
            {
                if (_sohModel.IsEnable != value)
                {
                    _sohModel.IsEnable = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// 是否自定义芯片厚度
        /// </summary>
        public bool IsCustomChipThickness
        {
            get => _sohModel.IsCustomChipThickness;
            set
            {
                if (_sohModel.IsCustomChipThickness != value)
                {
                    _sohModel.IsCustomChipThickness = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// 是否启用飞拍测量
        /// </summary>
        public bool IsFlyMeasureEnabled
        {
            get => _sohModel.IsFlyMeasureEnabled;
            set
            {
                if (_sohModel.IsFlyMeasureEnabled != value)
                {
                    _sohModel.IsFlyMeasureEnabled = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// 测高Z轴高度数值
        /// </summary>
        public double MeasureHeightZValue
        {
            get => _sohModel.MeasureHeightZNum;
            set
            {
                if (_sohModel.MeasureHeightZNum != value)
                {
                    _sohModel.MeasureHeightZNum = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// 测厚Z轴高度数值
        /// </summary>
        public double MeasureThickZValue
        {
            get => _sohModel.MeasureThickZNum;
            set
            {
                if (_sohModel.MeasureThickZNum != value)
                {
                    _sohModel.MeasureThickZNum = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// 当前选择的Die索引
        /// </summary>
        public int SelectedDieIndex
        {
            get => _sohModel.SelectedDieIndex;
            set
            {
                if (_sohModel.SelectedDieIndex != value)
                {
                    _sohModel.SelectedDieIndex = value;
                    OnPropertyChanged();
                    OnDieIndexChanged();
                }
            }
        }

        /// <summary>
        /// Die索引改变时的处理逻辑
        /// </summary>
        private void OnDieIndexChanged()
        {
            // 根据选择的Die索引更新相关数据
            OnPropertyChanged(nameof(CurrentThicknessValue));
            OnPropertyChanged(nameof(CurrentMaxSOHValue));
            OnPropertyChanged(nameof(CurrentMinSOHValue));
            InitRoiItem();
        }

        /// <summary>
        /// 当前Die厚度设定值
        /// </summary>
        public double CurrentThicknessValue
        {
            get => _sohModel.CurrentThicknessValue;
            set
            {
                if (_sohModel.CurrentThicknessValue != value)
                {
                    _sohModel.CurrentThicknessValue = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// 最大SOH值
        /// </summary>
        public double CurrentMaxSOHValue
        {
            get => _sohModel.CurrentMaxSOHValue;
            set
            {
                if (_sohModel.CurrentMaxSOHValue != value)
                {
                    _sohModel.CurrentMaxSOHValue = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// 最小SOH值
        /// </summary>
        public double CurrentMinSOHValue
        {
            get => _sohModel.CurrentMinSOHValue;
            set
            {
                if (_sohModel.CurrentMinSOHValue != value)
                {
                    _sohModel.CurrentMinSOHValue = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// 是否已加载UnitMap
        /// </summary>
        public bool IsUnitMapLoaded
        {
            get => _sohModel.IsUnitMapLoaded;
            set
            {
                if (_sohModel.IsUnitMapLoaded != value)
                {
                    _sohModel.IsUnitMapLoaded = value;
                    OnPropertyChanged();
                }
            }
        }

        #endregion

        #region 实时测量数据属性

        /// <summary>
        /// 当前点位测高读数(μm)
        /// </summary>
        public double CurrentHeightReading
        {
            get => _currentHeightReading;
            set
            {
                if (SetProperty(ref _currentHeightReading, value))
                {
                    CalculateSOHValue();
                }
            }
        }

        /// <summary>
        /// 当前点位测厚读数(μm)
        /// </summary>
        public double CurrentThicknessReading
        {
            get => _currentThicknessReading;
            set
            {
                if (SetProperty(ref _currentThicknessReading, value))
                {
                    CalculateSOHValue();
                }
            }
        }
        #endregion

        #region 命令

        public ICommand LoadUnitMapCommand { get; private set; } = null!;
        public ICommand SetDieHeightPointsCommand { get; private set; } = null!;
        public ICommand SetBoardHeightPointsCommand { get; private set; } = null!;
        public ICommand StartHeightMeasureCommand { get; private set; } = null!;
        public ICommand StartThicknessMeasureCommand { get; private set; } = null!;
        public ICommand ClearResultsCommand { get; private set; } = null!;
        public ICommand ExportResultsCommand { get; private set; } = null!;

        #endregion

        #region 私有方法

        private void Initialize()
        {
            LoadUnitMapCommand = new RelayCommand(LoadUnitMapFromWaferInfo);
            SetDieHeightPointsCommand = new RelayCommand(SetDieHeightPoints, () => IsUnitMapLoaded);
            SetBoardHeightPointsCommand = new RelayCommand(SetBoardHeightPoints, () => IsUnitMapLoaded);
            StartHeightMeasureCommand = new RelayCommand(async () => await StartHeightMeasureAsync());
            StartThicknessMeasureCommand = new RelayCommand(async () => await StartThicknessMeasureAsync());
            ClearResultsCommand = new RelayCommand(ClearResults);
            ExportResultsCommand = new RelayCommand(ExportResults);

        }

        /// <summary>
        /// 计算SOH值
        /// </summary>
        private void CalculateSOHValue()
        {

        }

        #endregion

        #region 命令实现

        private void LoadUnitMapFromWaferInfo()
        {
            if (_currentRecipe?.WaferMapInfo == null)
            {
                StatusText = "加载UnitMap失败";
                return;
            }
            var unitRW = _currentRecipe.WaferUnitInfo.TemplateUnitRowColumn;
            var unit = _currentRecipe.WaferMapInfo.GetUnitByRowCol(unitRW);
            var waferUnitInfo = _currentRecipe.WaferUnitInfo;
            string dir = Path.Combine(_currentRecipe.RecipeAttachmentPath, waferUnitInfo.Name);
            Directory.CreateDirectory(dir);

            string imagePath = Path.Combine(dir, waferUnitInfo.UnitImageSaveName);
            if (!File.Exists(imagePath))
            {
                StatusText = $"加载UnitMap失败：{imagePath}";
                return;
            }

            using (var bmp = new Bitmap(imagePath))
            {
                UnitMapImageSource = FrameData.FromBitmap((Bitmap)bmp.Clone());
            }

            waferUnitInfo.UnitImageFullPath = imagePath;
            IsUnitMapLoaded = true;
            StatusText = "UnitMap加载成功（请选点/添加点位）";
            InitRoiItem();
            //注册绘制事件
            SubscribeImageDisplayEvents();
        }

        private void SetDieHeightPoints()
        {
            try
            {
                if (UnitMapDisplayService != null)
                {
                    if (UnitMapDisplayService is ImageDisplayView imageDisplayView)
                    {
                        _DrawKind = SOHMeasurePointType.DieHeightPoint;
                        imageDisplayView.IsRoiDarwing = true;
                        imageDisplayView.color = "blue";
                    }
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"设置芯片测高点失败: {ex.Message}");
            }
        }

        private void SetBoardHeightPoints()
        {
            try
            {
                if (UnitMapDisplayService != null)
                {
                    if (UnitMapDisplayService is ImageDisplayView imageDisplayView)
                    {
                        _DrawKind = SOHMeasurePointType.BoardHeightPoint;
                        imageDisplayView.IsRoiDarwing = true;
                        imageDisplayView.color = "red";
                    }
                }
            }
            catch (Exception ex)
            {
            }
        }

        private async Task StartHeightMeasureAsync()
        {
            try
            {
                // TODO: 实现测高逻辑
                // 这里应该调用硬件测量服务

                // 模拟测量过程
                await Task.Delay(1000);
                double num = -1;
                SOHService sohServiceInstance = _sohrunservice as SOHService;
                if (sohServiceInstance != null)
                {
                    sohServiceInstance.TryMeasureHeightZ(out num);
                }
                CurrentHeightReading = num;
                System.Diagnostics.Debug.WriteLine($"测高完成: {CurrentHeightReading:F3} μm");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"测高失败: {ex.Message}");
            }
        }

        private async Task StartThicknessMeasureAsync()
        {
            try
            {
                // TODO: 实现测厚逻辑
                await Task.Delay(1000);

                Random random = new Random();
                CurrentThicknessReading = 10.0 + random.NextDouble() * 10.0;

                System.Diagnostics.Debug.WriteLine($"测厚完成: {CurrentThicknessReading:F3} μm");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"测厚失败: {ex.Message}");
            }
        }

        private void ClearResults()
        {
            try
            {
                // 清空全局数据
                GlobalData.SOHMeasureResult.ClearResult();
                // 刷新本地集合
                RefreshSOHResults();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"清空结果失败: {ex.Message}");
            }
        }

        private void ExportResults()
        {
            try
            {
                // TODO: 实现导出结果的逻辑
                System.Diagnostics.Debug.WriteLine("导出测量结果");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"导出结果失败: {ex.Message}");
            }
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 获取SOH模型实例
        /// </summary>
        /// <returns></returns>
        public SOHModel GetSOHModel() => _sohModel;

        /// <summary>
        /// 设置SOH模型实例
        /// </summary>
        /// <param name="sohModel"></param>
        public void SetSOHModel(SOHModel sohModel)
        {
            _sohModel = sohModel ?? throw new ArgumentNullException(nameof(sohModel));
        }

        #endregion


        #region 事件处理

        /// <summary>
        /// 复显保存的ROI
        /// </summary>
        private void InitRoiItem()
        {
            if (UnitMapDisplayService != null && _sohModel.SelectedDie != null)
            {
                // 转换为具体的ImageDisplayView类型以访问事件
                if (UnitMapDisplayService is ImageDisplayView imageDisplayView)
                {
                    List<RoiItem> InitRois = new List<RoiItem>();
                    InitRois.AddRange(_sohModel.SelectedDie.DieheightMeasurePoints);
                    InitRois.AddRange(_sohModel.SelectedDie.BoardHeightMeasurePoints);
                    imageDisplayView.InitDrawRoi(InitRois);
                }
            }
        }
        /// <summary>
        /// 订阅图像显示控件的事件
        /// </summary>
        private void SubscribeImageDisplayEvents()
        {
            if (UnitMapDisplayService != null)
            {
                // 转换为具体的ImageDisplayView类型以访问事件
                if (UnitMapDisplayService is ImageDisplayView imageDisplayView)
                {
                    imageDisplayView.RoiCreated += OnRoiCreated;
                }
            }
        }

        /// <summary>
        /// 取消订阅图像显示控件的事件
        /// </summary>
        private void UnsubscribeImageDisplayEvents()
        {
            if (UnitMapDisplayService is ImageDisplayView imageDisplayView)
            {
                imageDisplayView.RoiCreated -= OnRoiCreated;
            }
        }

        /// <summary>
        /// 处理通用ROI创建事件
        /// </summary>
        private void OnRoiCreated(object? sender, ImageDisplayView.RoiCreatedEventArgs e)
        {
            try
            {
                Position3D OffestHeightPt = SynthesisService.GetOffsetHeighMeasure(_currentRecipe.WaferUnitInfo.UnitImageCameraKey, _currentRecipe.WaferUnitInfo.UnitImageLensKey);
                HTuple mat = new HTuple();
                //获取对应的机械坐标
                string matPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _currentRecipe.WaferUnitInfo.RecipeMoudelDirectory, _currentRecipe.WaferUnitInfo.UnitMatSaveName);
                if (!File.Exists(matPath))
                {
                    LogService.Error($"文件不存在: {matPath}", "SOHEdit");
                }
                bool res = HalconService.ReadTupele(matPath, out mat);
                if (!res)
                {
                    LogService.Error($"Mat读取失败: {matPath}", "SOHEdit");
                }
                if (!HalconService.TileImgTrans(mat, e.CreatedRoi.CenterRow, e.CreatedRoi.CenterCol, out double y, out double x))
                {
                    LogService.Error($"获取机械坐标失败: {matPath}", "SOHEdit");
                }
                SerializablePoint3D CamPt = new SerializablePoint3D();
                CamPt.X = x - OffestHeightPt.X;
                CamPt.Y = y - OffestHeightPt.Y;
                CamPt.Z = MeasureHeightZValue;
                switch (_DrawKind)
                {
                    //测高添加完同时添加测厚点位，测厚点位与测高点位重合
                    case SOHMeasurePointType.DieHeightPoint:
                        //UI上添加测高点位
                        _sohModel.SelectedDie.DieheightMeasurePoints.Add(e.CreatedRoi);
                        //Die测高获取
                        _sohModel.SelectedDie.PhyDieHeightMeasurePoint.Add(CamPt);
                        //暂无测厚仪offest获取，先将测厚点位与测高点位重合，后续添加测厚仪时再进行调整
                        _sohModel.SelectedDie.PhyThickMeasurePoint.Add(CamPt);
                        break;
                    case SOHMeasurePointType.BoardHeightPoint:
                        _sohModel.SelectedDie.BoardHeightMeasurePoints.Add(e.CreatedRoi);
                        //Board测高获取
                        _sohModel.SelectedDie.PhyBoardHeightMeasurePoint.Add(CamPt);
                        break;
                    default:
                        break;
                }
                LogService.Instance.Info($"ROI创建: {e.CreatedRoi.RoiName}, 位置: ({e.ClickRow:F1}, {e.ClickColumn:F1})", "SOHEditViewModel");
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"处理ROI创建事件失败: {ex.Message}", "SOHEditViewModel");
            }
        }

        #endregion
        public void LoadedView(object sender, RoutedEventArgs e)
        {

        }
    }
}