using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HalconDotNet;
using JZNB.AOI.Algo.Model;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.Map;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Map;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.VisionService;
using JZNB.AOI.ViewTool.RecipeTool;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Windows;
using MessageBox = System.Windows.MessageBox;
using Path = System.IO.Path;
using Rect = System.Windows.Rect;


namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class WaferMapInfoEditViewModel : RecipeEditViewModelBase , IRecipeEditViewModel
    {
        private WaferMapInfo _waferMapInfo;
        public event Action<MeasureRecipe> SaveRecipeDataEvent;
        
        #region wafer
        [ObservableProperty]
        private int _mapRow;
        [ObservableProperty]
        private int _mapColumn;

        [ObservableProperty]
        private Position2D _unitSize;

        [ObservableProperty]
        private int _waferJumpDistance = 0;

        [ObservableProperty]
        private int _waferOverlap = 0;



        [ObservableProperty]
        private double _findUnitMinSorce = 0.3;
        [ObservableProperty]
        private int _findUnitCount;

        [ObservableProperty]
        private List<List<UnitInfo>> _unitInfos = new List<List<UnitInfo>>();

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(UnitListVisibility))] 
        private bool _isShowUnitList = false;

        [ObservableProperty]
        private int _dieNumber = 1;
        public Visibility UnitListVisibility 
        {
            get => IsShowUnitList ? Visibility.Visible: Visibility.Hidden;
            set
            {
               
            }
        }


        [ObservableProperty]
        private DrawWaferMapInfo _drawWaferMapInfo = new DrawWaferMapInfo();
        private UnitInfo _selectedUnit;
        public UnitInfo SelectedUnit
        {
            get => _selectedUnit;
            set
            {
                if (value == _selectedUnit)
                    return;
                _selectedUnit = value;
                OnPropertyChanged();

            }
        }

        #endregion

        #region waferMap
        //拼wafer图的缩放倍数
        [ObservableProperty]
        private double tilWaferImageScale = 0.03;

        [ObservableProperty]
        private int _unitOverlap = 0;

        [ObservableProperty]
        private int _unitJumpDistance = 0;

        [ObservableProperty]
        private bool _isFlyGrabUnit = false;
        [ObservableProperty]
        private bool _isFlyGrabWafer = false;

        private bool isShowModelFindArg = false;
        public bool IsShowModelFindArg
        {
            get => isShowModelFindArg;
            set
            {
                SetProperty(ref isShowModelFindArg, value);
                ModelFindArgVisibility = value ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private Visibility modelFindArgVisibility = Visibility.Collapsed;
        public Visibility ModelFindArgVisibility
        {
            get => modelFindArgVisibility;
            set
            {
                SetProperty(ref modelFindArgVisibility, value);
            }
        }

        private object _modelFindArg;
        public object ModelFindArg
        {
            get => _modelFindArg;
            set
            {
                SetProperty(ref _modelFindArg, value);
            }
        }


        private bool _isUseShapeModel = true;
        public bool IsUseShapeModel
        {
            get => _isUseShapeModel;
            set
            {
                SetProperty(ref _isUseShapeModel, value);
                if(_isUseShapeModel)
                {
                    ModelFindArg = _waferMapInfo.ShapeModelFindArg;
                }
                else
                {
                    ModelFindArg = _waferMapInfo.NccModelFindArg;
                }
            }
        }
        [ObservableProperty]
        private string setUnitSizeTips ;
        [ObservableProperty]
        private bool setUnitLeftTopEnable = true;
        [ObservableProperty]
        private bool setUnitRightBottomEnable;

        [ObservableProperty]
        private double tilUnitImageScale;


        [ObservableProperty]
        private string setUnitStepTips;
        [ObservableProperty]
        private bool setUnitStepFirstEnable = true;
        [ObservableProperty]
        private bool setUnitStepNextEnable;

        private ICameraService _cameraService;
        private IMotionService _motionService;

        private MarkPosition _template;

        private MotionAxis _axisX;
        private MotionAxis _axisY;
        private MotionAxis _axisZ;
        private MotionAxis _axisR;

        public WaferMapInfoEditViewModel()
        {
            Title = "Wafer Map Info Edit";
            Init();
        }

        [RelayCommand]
        private void LoadWaferMapImage()
        {
            string iamgePath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.Name, _waferMapInfo.WaferImageSaveName);
            string dir = System.IO.Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.Name);
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            if (File.Exists(iamgePath))
            {
                Bitmap image = new Bitmap(iamgePath);
                _cameraService.StopGrabbingAll();
                CurrentFrameData = FrameData.FromBitmap(image);
            }
        }
        [RelayCommand]
        private void GetWaferMap()
        {
            //调用拍wafer的方法
            if (MessageBox.Show("是否以当前相机镜头光源配置拍wafer全图？", "Tips:", MessageBoxButton.OKCancel) == MessageBoxResult.Cancel)
            {
                return;
            }

            _waferMapInfo.WaferMapCameraKey = SelectedCamera.GetKey();
            _waferMapInfo.WaferMapLensKey = SelectLens.Name;
            _isCancel = false;
            _canMove = false;

            string dirPath = _currentRecipe.RecipeRunningDirPath;
            if (!System.IO.Directory.Exists(dirPath))
            {
                System.IO.Directory.CreateDirectory(dirPath);
            }
            string newDirPath = Path.Combine(dirPath, _waferMapInfo.Name, "WaferMapSites_" + DateTime.Now.ToString("yyyyMMddHHmmss"));
            _lastDirPath = newDirPath;
            if (!System.IO.Directory.Exists(newDirPath))
            {
                System.IO.Directory.CreateDirectory(newDirPath);
            }

            List<List<Position3D>> waferMapGrabPos = null;
            try
            {
                var scale = _cameraService.GetPixelEquivalentByCameraAndLens(SelectedCamera.GetKey(), SelectLens.Name);

                var cameraScale = new Position2D(scale.Y, scale.X);
                var cameraSize = new Position2D(SelectedCamera.Config.Width, SelectedCamera.Config.Height);

                double waferR = _currentRecipe.WaferInfo.WaferRadius;
                //WaferCenter = new Position2D(187.5106,254.2474);
                var waferCenter = new Position2D(GlobalData.RotationCenterCaliResult.CenterX, GlobalData.RotationCenterCaliResult.CenterY);
                waferCenter.X = 187.5106;
                waferCenter.Y = 254.2474;
                if (waferCenter == null)
                {
                    return;
                }
                string whiteCamera = _cameraService.GetAllCameras().Where(x => x.Config.CameraType == CameraType.WhiteLightCamera).FirstOrDefault().Config.Name;
                string lensKey = _cameraService.GetCamera(whiteCamera).MFTurret.TurretConfig.LensList.Where(x => x.Magnification == Magnification.Lens_2X).FirstOrDefault().Name;
                //获取当前相机镜头与标定中心镜头偏移量
                var waferCenterOffset = SynthesisService.GetOffsetByKey(SelectedCamera.GetKey(), SelectLens.Name, whiteCamera, lensKey);
                var newWaferCenter = new Position2D();
                newWaferCenter.X = waferCenter.X - waferCenterOffset.X;
                newWaferCenter.Y = waferCenter.Y - waferCenterOffset.Y;
                waferMapGrabPos = GetWaferMapPos(waferR, cameraScale, cameraSize, newWaferCenter);
            }
            catch
            {
                LogService.Error("获取拼图参数和点位异常","RecipeModule");
                return;
            }
            if (waferMapGrabPos == null)
            {
                LogService.Error("");
                return;
            }
            if(IsFlyGrabWafer)
            {
                Task.Run(() => 
                {
                    if(GetMapImageFlyMotion(waferMapGrabPos, _waferMapInfo.WaferMapCameraKey, newDirPath))
                    {
                        TilIamge();
                    }
                    else
                    {
                        LogService.Error("拍大图采集失败!","RecipeModule");
                        return;
                    }
                }, _grabImagsCTS.Token);
            }
            else
            {
                Task task = Task.Run(() =>
                {
                    if (GetMapImageMotion(waferMapGrabPos, _waferMapInfo.WaferMapCameraKey, newDirPath))
                    {
                        TilIamge();
                    }
                    else
                    {
                        LogService.Error("拍大图采图失败!","RecipeModule");
                    }
                }, _grabImagsCTS.Token);
            }


        }
        CancellationTokenSource _grabImagsCTS = new CancellationTokenSource();
        //线程安全队列存储采集的图片
        BlockingCollection<MarkImageInfo> _dieMarkImages = new BlockingCollection<MarkImageInfo>();
        //走点位拍图同步
        private bool GetMapImageMotion(List<List<Position3D>> grabPos,string cameraKey ,string savePath)
        {
            string dataFileName = "PuzzlePoints.txt";
            int count = 0;
            foreach (var rowPos in grabPos)
            {
                foreach (var position in rowPos)
                {
                    if (!_motionService.AxesAbsMove3D(position))
                    {
                        return false;
                    }
                    var img = _cameraService.GetImageByCameraKey(cameraKey);

                    string imgName = count.ToString() + ".jpg";
                    var bmp = img.ToBitmap();
                    bmp.Save(Path.Combine(savePath, imgName), ImageFormat.Jpeg);
                    string text = count.ToString() + "," + position.X + "," + position.Y;

                    // 追加单行文本
                    string filePath = Path.Combine(savePath, dataFileName);

                    // 使用追加模式写入文件
                    using (StreamWriter writer = new StreamWriter(filePath, true, Encoding.UTF8))
                    {
                        writer.WriteLine(text);
                    }
                    count++;
                }
            }
            return true; 
        }

        //飞拍采图
        private bool GetMapImageFlyMotion(List<List<Position3D>> grabPos, string cameraKey, string savePath,int timeout = 1800000)
        {
            bool res = true;
            string dataFileName = "PuzzlePoints.txt";
            int imageCount = grabPos.Count;
            int count = 0;
            Dictionary<int, Position3D> positions = new Dictionary<int, Position3D>();
            foreach (var rowPos in grabPos)
            {
                foreach (var position2D in rowPos)
                {
                    positions.Add(count, new Position3D(position2D.X, position2D.Y, 0));
                    count++;
                }
            }
            count = 0;
            //相机设置飞拍
            StartIOGrab(cameraKey);
            Task readImageTask = Task.Run(() => 
            { 
                while (!_grabImagsCTS.IsCancellationRequested && count<imageCount)
                {
                    MarkImageInfo imgInfo;
                    try
                    {
                        if (_dieMarkImages.TryTake(out imgInfo, -1, _grabImagsCTS.Token))
                        {
                            if (imgInfo != null)
                            {
                                try
                                {
                                    var position = positions[count];
                                    string imgName = count.ToString() + ".jpg";
                                    var bmp = imgInfo.Image.ToBitmap();
                                    bmp.Save(Path.Combine(savePath, imgName), ImageFormat.Jpeg);
                                    string text = count.ToString() + "," + position.X + "," + position.Y;
                                    // 追加单行文本
                                    string filePath = Path.Combine(savePath, dataFileName);
                                    // 使用追加模式写入文件
                                    using (StreamWriter writer = new StreamWriter(filePath, true, Encoding.UTF8))
                                    {
                                        writer.WriteLine(text);
                                    }
                                }
                                catch (Exception ex)
                                {
                                    LogService.Error("飞拍获取标记点信息异常:" + ex.Message, "RecipeModule");
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        LogService.Error("飞拍获取图片异常:" + ex.Message, "RecipeModule");
                    }
    
                    count++;
                }
            },_grabImagsCTS.Token);
            Task grabTask = Task.Run(() =>
            {
                if(! MotionService.InterpolationMoveDirX(grabPos))
                {
                    res = false;
                    _grabImagsCTS.Cancel();
                }

            }, _grabImagsCTS.Token);

            if (!Task.WaitAll(new Task[] { readImageTask, grabTask }, timeout, _grabImagsCTS.Token))
            {
                res = false;
                _grabImagsCTS.Cancel();
            }
            ;
            //执行飞拍路径
            return res;
            ;
        }

        private void StartIOGrab(string cameraKey)
        {
            var camera = _cameraService.GetCamera(cameraKey);
            if (camera == null)
            {
                return;
            }
            camera.StartIOGrab();
            camera.IndexedFrameArrived -= Camera_IndexedFrameArrived;
            camera.IndexedFrameArrived += Camera_IndexedFrameArrived; ;
        }

        private void Camera_IndexedFrameArrived(object? sender, KeyValuePair<ulong, FrameData> e)
        {
            if (e.Key == null || e.Value == null)
            {
                LogService.Error($"Camera_IndexedFrameArrived:{e.Key},{e.Value} is NULL!", "DieShiftService");
                _grabImagsCTS.Cancel();
                _dieMarkImages.Dispose();
                return;
            }
            var key = e.Key;
            var image = e.Value;
            var markImageInfo = new MarkImageInfo((int)key, image);

            _dieMarkImages.TryAdd(markImageInfo);
        }

        private List<List<Position3D>> GetWaferMapPos(double waferR,Position2D cameraScale,Position2D cameraSize, Position2D waferCenter)
        {
            double overlap = WaferOverlap / 100.0;
            double centerX = waferCenter.X;
            double centerY = waferCenter.Y;

            //计算跃程mm
            double jumpXMM = WaferJumpDistance * cameraScale.X ;
            double jumpYMM = WaferJumpDistance * cameraScale.Y;

            double endX = centerX + waferR + jumpXMM;
            double endY = centerY + waferR + jumpYMM;

            double startX = centerX - waferR - jumpXMM;
            double startY = centerY - waferR - jumpYMM;

            double widthMM = endX - startX;
            double heightMM = endY - startY;

            double cameraWidthMM = cameraSize.X * cameraScale.X  * (1 - overlap);
            double cameraHeightMM = cameraSize.Y * cameraScale.Y  * (1 - overlap);

            int columns = (int)Math.Ceiling((double)widthMM / cameraWidthMM);
            int rows = (int)Math.Ceiling((double)heightMM / cameraHeightMM);

            double[] posX;
            if (columns % 2 == 0)
            {
                posX = new double[columns];
                for (int i = 0; i < columns; i++)
                {
                    posX[i] = startX + i * cameraWidthMM;
                }
            }
            else
            {
                posX = new double[columns + 1];
                for (int i = 0; i < columns; i++)
                {
                    posX[i] = startX + i * cameraWidthMM;
                }
                posX[columns] = endX;
            }
            ;
            double[] posY;
            if (rows % 2 == 0)
            {
                posY = new double[rows];
                for (int i = 0; i < rows; i++)
                {
                    posY[i] = startY + i * cameraHeightMM;
                }
            }
            else
            {
                posY = new double[rows + 1];

                for (int i = 0; i < rows; i++)
                {
                    posY[i] = startY + i * cameraHeightMM;
                }
                posY[rows] = endY;
            }
            ;
            double posZ = MotionService.AxisZ.GetPosition();
            List<List<Position3D>> waferMapPos = new List<List<Position3D>>();
            for (int i = 0; i < posY.Length; i++)
            {
                List<Position3D> rowPos = new List<Position3D>();
                if(i % 2 != 0)
                {
                    for (int j = posX.Length - 1; j >= 0; j--)
                    {
                        rowPos.Add(new Position3D() { X = posX[j], Y = posY[i], Z = posZ });
                    }
                }
                else
                {
                    for (int j = 0; j < posX.Length; j++)
                    {
                        rowPos.Add(new Position3D() { X = posX[j], Y = posY[i], Z = posZ });
                    }
                }
                waferMapPos.Add(rowPos);
                    
            }
            return waferMapPos;
        }

        private string _lastDirPath;
       
        [RelayCommand]
        private void TilIamge()
        {
            string dirPath = _currentRecipe.RecipeRunningDirPath;
            if (!System.IO.Directory.Exists(dirPath))
            {
                System.IO.Directory.CreateDirectory(dirPath);
            }

            if (!System.IO.Directory.Exists(_lastDirPath))
            {
                return;
            }
            string dataFileName = "PuzzlePoints.txt";
            HTuple affineMat = new HTuple();
            HObject tileImg = new HObject();
            affineMat.Dispose();
            tileImg.Dispose();
      
            double scaleX = _cameraService.GetPixelEquivalentByCameraAndLens(SelectedCamera.GetKey(),SelectLens.Name).X;
            //scaleX = 0.00069;
            var res = TileImg.AB1TileImgs(Path.Combine(_lastDirPath, dataFileName), TilWaferImageScale, scaleX*1000, out tileImg, out affineMat);
            if(!res)
            {
                LogService.Error("拼图发生异常，拼图失败！", "RecipeModule");
                return;
            }
            string tileImgPath = Path.Combine(_lastDirPath, "TileImg.bmp");
            string matPath = Path.Combine(_lastDirPath, "TileMat.tup");

            string attendDirPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.Name);

            // 确保目标文件夹存在
            Directory.CreateDirectory(attendDirPath);

            FileInfo fileInfo = new FileInfo(tileImgPath);
            string targetFilePath = Path.Combine(attendDirPath, _waferMapInfo.WaferImageSaveName);
            fileInfo.CopyTo(targetFilePath, true);
            _waferMapInfo.WaferImageFullPath = targetFilePath;

            string targetFilePath1 = Path.Combine(attendDirPath, _waferMapInfo.WaferMatSaveName);
            FileInfo fileInfo1 = new FileInfo(matPath);
            fileInfo1.CopyTo(targetFilePath1, true);
            _waferMapInfo.WaferMatFullPath = targetFilePath1;
        }

        private void TilIamgeAndMoveFile(string sitesSavePath,string targetImageSavePath, string targetMatSavePath)    
        {
            string dirPath = _currentRecipe.RecipeRunningDirPath;
            if (!System.IO.Directory.Exists(dirPath))
            {
                System.IO.Directory.CreateDirectory(dirPath);
            }

            if (!System.IO.Directory.Exists(sitesSavePath))
            {
                return;
            }
            string dataFileName = "PuzzlePoints.txt";
            HTuple affineMat = new HTuple();
            HObject tileImg = new HObject();
            affineMat.Dispose();
            tileImg.Dispose();

            double scaleX = _cameraService.GetPixelEquivalentByCameraAndLens(SelectedCamera.GetKey(), SelectLens.Name).X;
            //scaleX = 0.00069;
            var res = TileImg.AB1TileImgs(Path.Combine(sitesSavePath, dataFileName), 0.05, scaleX * 1000, out tileImg, out affineMat);
            if (!res)
            {
                LogService.Error("拼图发生异常，拼图失败！", "RecipeModule");
                return;
            }
            string tileImgPath = Path.Combine(sitesSavePath, "TileImg.bmp");
            string matPath = Path.Combine(sitesSavePath, "TileMat.tup");

            //复制大图和mat矩阵文件
            FileInfo fileInfo = new FileInfo(tileImgPath);
            fileInfo.CopyTo(targetImageSavePath, true);

            FileInfo fileInfo1 = new FileInfo(matPath);
            fileInfo1.CopyTo(targetMatSavePath, true);
        }

        [RelayCommand]
        private void CancelGetWaferMap()
        {
            //取消拍wafer的线程和流程
            _grabImagsCTS.Cancel();
            _isCancel = true;
        }

        [RelayCommand]
        private void ImportWaferMap()
        {
            OpenFileDialog fileDialog = new OpenFileDialog();
            fileDialog.Filter = "wafermap|*.sinf;*.txt|All files|*.*";
            MapEntity mapEntity = null;

            if (fileDialog.ShowDialog() == true)
            {
                try
                {

                    FileInfo fileInfo = new FileInfo(fileDialog.FileName);
                    if(fileInfo.Extension == ".sinf")
                    {
                        SINFMapFileHelper helper = new SINFMapFileHelper();
                        var res = helper.LoadMapFromFile(fileDialog.FileName,out mapEntity);
                    }
                    else if(fileInfo.Extension == ".txt")
                    {
                        MTHMapFileHelper helper = new MTHMapFileHelper();
                        var res = helper.LoadMapFromFile(fileDialog.FileName, out mapEntity);
                    }
                    else
                    {
                        LogService.Error("WaferMap不支持的文件格式！", "RecipeModule");
                    }
                }
                catch (Exception ex)
                {
                    LogService.Error("WaferMap加载失败！", "RecipeModule");
                }
            }
            if(mapEntity != null)
            {
                double scale = 1;
                //解析画晶圆图
                if (mapEntity.DUTMS == "mm" || mapEntity.DUTMS == "MM")
                {
                    scale = 1;
                }
                else if(mapEntity.DUTMS == "um" || mapEntity.DUTMS == "UM")
                {
                    scale = 0.001;
                }
                _refpX = mapEntity.REFPX;
                _refpY = mapEntity.REFPY;
                DrawWaferMapInfo drawWaferMapInfo = new DrawWaferMapInfo();
                drawWaferMapInfo.RowCount = mapEntity.RowCount;
                drawWaferMapInfo.ColumnCount = mapEntity.ColCount;
                drawWaferMapInfo.DrawNotchInfo.NotchAngle = (double)mapEntity.Notch;
                drawWaferMapInfo.UnitStep.X = mapEntity.DieWidth * scale; 
                drawWaferMapInfo.UnitStep.Y = mapEntity.DieHeight * scale;
                drawWaferMapInfo.WaferRadius = _currentRecipe.WaferInfo.WaferRadius;
                drawWaferMapInfo.AllUnits = GetUnitInfosFromMapEntity(mapEntity);

                DrawWaferMapInfo waferMapInfo = drawWaferMapInfo;
            }
        }

        //最中间的Die为0，0; 参考die X Y
        private int _refpX = 0;
        private int _refpY = 0;
        private List<List<UnitInfo>> GetUnitInfosFromMapEntity(MapEntity mapEntity)
        {
            List<List<UnitInfo>> unitInfos = new List<List<UnitInfo>>();
            for (int i = 0; i < mapEntity.DieMaps.Count; i++)
            {
                List<UnitInfo> unitInfo = new List<UnitInfo>();
                for (int j = 0; j < mapEntity.DieMaps[i].Count; j++)
                {
                    UnitInfo unit = new UnitInfo();
                    unit.Id = mapEntity.DieMaps[i][j].Index;
                    unit.Column = mapEntity.DieMaps[i][j].Column;
                    unit.Row = mapEntity.DieMaps[i][j].Row;
                    unit.IsActive = !mapEntity.DieMaps[i][j].IsDisabledDie;
                    unitInfo.Add(unit);
                }
                unitInfos.Add(unitInfo);
            }
            return unitInfos;
        }
        [RelayCommand]
        private void ExportWaferMap()
        {

        }

        [RelayCommand]
        private void SetUnitRoi()
        {

        }

        public Position2D UnitStep { get; set; } = new Position2D();
        Position2D _unitleftTop = new Position2D();
        Position2D _unitRightBottom = new Position2D();

        [ObservableProperty]
        private bool _isShapeModel = true;

        [RelayCommand]
        private void TeachCancel()
        {

        }

        private void Init()
        {

        }

        private const string CreateUnitROIMessage = "CreateUnitROI";
        private Guid UnitROIID = Guid.Empty;

        [RelayCommand]
        private void MoveToSeletedUnit()
        {
            if(SelectedUnit != null)
            {
                double x = SelectedUnit.StagePosition.X;
                double y = SelectedUnit.StagePosition.Y;
                var pos = new Position();
                pos.X = x;
                pos.Y = y;

                _motionService.AxesAbsMove2D(pos);
            }
        }

        [RelayCommand]
        private void SaveUnitImage()
        {

        }

        [RelayCommand]
        private void LoadUnitImage()
        { 
            //var img = new Bitmap(_waferMapInfo.UnitImagePath);
            //var frameData =  FrameData.FromBitmap(img);
        }

        Position2D _startPos = new Position2D();

        [RelayCommand]
        private void MoveToStartPos()
        {
            var startPos = GetUnitMapStartPos();
            var pos = new Position();
            pos.X = startPos.X;
            pos.Y = startPos.Y;
            _motionService.GoToPosition(pos);
        }

        private Position2D _unitSizeLeftTop = new Position2D();

        [RelayCommand]
        private void SetUnitSizeLeftTop()
        {
            _unitSizeLeftTop.X = _motionService.AxisX.GetPosition();
            _unitSizeLeftTop.Y = _motionService.AxisY.GetPosition();
            SetUnitRightBottomEnable = true;
            SetUnitLeftTopEnable = false;
        }
        [RelayCommand]
        private void SetUnitSizeRightBottom()
        {
            var rightBottomPos = new Position2D();
            rightBottomPos.X = _motionService.AxisX.GetPosition();
            rightBottomPos.Y = _motionService.AxisY.GetPosition();

            UnitSize.X = rightBottomPos.X - _unitSizeLeftTop.X;
            UnitSize.Y = rightBottomPos.Y - _unitSizeLeftTop.Y;
            _waferMapInfo.UnitSize = UnitSize;
            SetUnitLeftTopEnable = true;
            SetUnitRightBottomEnable = false;
        }
        private void SetUnitTip()
        {
            SetUnitSizeTips = "1.请先将相机十字中心移动到一个Unit的左上角然后点击下方设置左上角按钮；2.将相机十字中心移动到同一个Unit的右下角然后点击下方设置右下角按钮；";
        }

        private void SetUnitStepTip()
        {
            SetUnitStepTips = "1.请先将相机十字中心移动到一个Unit的左上角然后点击下方设置第一个Unit按钮；2.将相机十字中心移动到左下方第一个Unit的左上角然后点击下方设置下一个Unit按钮；";
        }

        private Position2D _unitStepFirst = new Position2D();

        [RelayCommand]
        private void SetStepUnitFirst()
        {
            _unitStepFirst.X = _motionService.AxisX.GetPosition();
            _unitStepFirst.Y = _motionService.AxisY.GetPosition();
            SetUnitStepFirstEnable = false;
            SetUnitStepNextEnable = true;
        }

        [RelayCommand]
        private void SetStepUnitNext()
        {
            var nextPos = new Position2D();
            nextPos.X = _motionService.AxisX.GetPosition();
            nextPos.Y = _motionService.AxisY.GetPosition();
            UnitStep.X = nextPos.X - _unitStepFirst.X;
            UnitStep.Y = nextPos.Y - _unitStepFirst.Y;
            _waferMapInfo.UnitStep = UnitStep;
            SetUnitStepFirstEnable = true;
            SetUnitStepNextEnable = false;
        }

        private Position2D GetUnitMapStartPos()
        {
            Position2D startPos = new Position2D();
            //获取像素当量 um
            var sacle = _cameraService.GetPixelEquivalentByCameraAndLens(SelectedCamera.GetKey(), "");
            
            double jump = UnitJumpDistance * sacle.X /1000;
            //获取选择Unit的坐标
            var stagePos = SelectedUnit.StagePosition;

            startPos.X = stagePos.X - jump;
            startPos.Y = stagePos.Y - jump;
            return startPos;
        }

        Bitmap _unitImage;

        private bool _isCancel = false;
        private bool _canMove = true;
        [RelayCommand]
        private void GetUnitMap()
        {
            if (SelectedUnit == null)
            {
                MessageBox.Show("请先在晶粒分布图选择一个Unit！");
                return;
            }
            if (MessageBox.Show("确定以当前相机镜头拍Unit图？并且已经聚焦清晰？", "Tips:", MessageBoxButton.OKCancel) == MessageBoxResult.Cancel)
            {
                return;
            }
            Task.Run((Action)(() =>
            {
                string cameraKey = SelectedCamera.GetKey();
                string lensKey = SelectLens.Name;
                _waferMapInfo.PositionZ = AxisZ.GetPosition();
                //获取像素当量 mm
                var scalec = CameraService.GetPixelEquivalentByCameraAndLens(cameraKey, lensKey);
                if (scalec.X == 0 || scalec.Y == 0)
                {
                    return;
                }
                Position2D scale = new Position2D(scalec.X, scalec.Y);

                //获取相机视野大小 mm
                var cameraSize = new Position2D(SelectedCamera.Config.Width, SelectedCamera.Config.Height);
                double cameraWidth = cameraSize.X * scale.X;
                double cameraHeight = cameraSize.Y * scale.Y;

                var camerStageSize = new Position2D(cameraWidth, cameraHeight);
               // Position2D cameraSize = new Position2D(cameraWidth, cameraHeight);
                var pos2D = GetUnitPos2D(scale, camerStageSize);

                //拍照
                string dirPath = _currentRecipe.RecipeRunningDirPath;

                string newDirPath = Path.Combine(dirPath, _waferMapInfo.Name, "UnitMapSites_" + DateTime.Now.ToString("yyyyMMddHHmmss"));
                string dataFileName = "PuzzlePoints.txt";
                int count = 0;
              
                foreach(var rowPos in pos2D)
                {
                    foreach(var colPos in rowPos)
                    {
                        try
                        {
                            Position3D pos3d = new Position3D();
                            pos3d.X = colPos.X;
                            pos3d.Y = colPos.Y;
                            pos3d.Z = AxisZ.GetPosition();
                            _motionService.AxesAbsMove3D(pos3d);

                            var image = SelectedCamera.GrabOne(1000);
                            if (image == null)
                            {
                                _canMove = true;
                                return;
                            }
                            string imgName = count.ToString() + ".jpg";
                            var bmp = image.ToBitmap();
                            bmp.Save(Path.Combine(newDirPath, imgName), ImageFormat.Jpeg);
                            string text = count.ToString() + "," + pos3d.X + "," + pos3d.Y;

                            string filePath = Path.Combine(newDirPath, dataFileName);
                            // 使用追加模式写入文件
                            using (StreamWriter writer = new StreamWriter(filePath, true, Encoding.UTF8))
                            {
                                writer.WriteLine(text);
                            }
                        }
                        catch(Exception e)
                        {
                            LogService.Error(e.Message, "RecipeModule");
                            _canMove = true;
                            return;
                        }
                    }
                }
                _canMove = true;

                HObject unitImg = new HObject();
                HTuple unitMat = new HTuple();
                TileImg.AB1TileImgs(Path.Combine(newDirPath, dataFileName), TilUnitImageScale, scale.X,out unitImg,out unitMat);
                //保存两个文件地址
                string tileImgPath = Path.Combine(newDirPath, "TileImg.bmp");
                string matPath = Path.Combine(newDirPath, "TileMat.tup");

                string attendDirPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.Name);

                // 确保目标文件夹存在
                Directory.CreateDirectory(attendDirPath);

                FileInfo fileInfo = new FileInfo(tileImgPath);
               /* string targetFilePath = Path.Combine(attendDirPath, _waferMapInfo.UnitMapSaveName);
                fileInfo.CopyTo(targetFilePath, true);

                string targetFilePath1 = Path.Combine(attendDirPath, _waferMapInfo.UnitMatSaveName);
                FileInfo fileInfo1 = new FileInfo(matPath);
                fileInfo1.CopyTo(targetFilePath1, true);
                _waferMapInfo.UnitImagePath = targetFilePath;*/
            }));
           
        }
   
        private List<List<Position2D>> GetUnitPos2D(Position2D sacle,Position2D cameraSize)
        {
            List<List<Position2D>> positions = new List<List<Position2D>>();
            double overlap = UnitOverlap / 100;

            double centerX = SelectedUnit.StagePosition.X;
            double centerY = SelectedUnit.StagePosition.Y;

            //计算跃程mm
            double jumpMM = UnitJumpDistance * sacle.X ;

            double endX = centerX + _selectedUnit.Width/2 + jumpMM;
            double endY = centerY + _selectedUnit.Height / 2 + jumpMM;

            double startX = centerX - _selectedUnit.Width / 2 - jumpMM;
            double startY = centerY - _selectedUnit.Height / 2 - jumpMM;

            double widthMM = endX - startX;
            double heightMM = endY - startY;

            double cameraWidthMM = cameraSize.X * sacle .X / 1000 * (1 - overlap);
            double cameraHeightMM = cameraSize.Y * sacle.Y / 1000 * (1 - overlap);

            int columns = (int)Math.Ceiling((double)widthMM / cameraWidthMM);
            int rows = (int)Math.Ceiling((double)heightMM / cameraHeightMM);

            double[] posX;
            if (columns % 2 == 0)
            {
                posX = new double[columns];
                for (int i = 0; i < columns; i++)
                {
                    posX[i] = startX + i * cameraWidthMM;
                }
            }
            else
            {
                posX = new double[columns + 1];
                for (int i = 0; i < columns; i++)
                {
                    posX[i] = startX + i * cameraWidthMM;
                }
                posX[columns] = endX;
            }
            ;
            double[] posY;
            if (rows % 2 == 0)
            {
                posY = new double[rows];
                for (int i = 0; i < rows; i++)
                {
                    posY[i] = startY + i * cameraHeightMM;
                }
            }
            else
            {
                posY = new double[rows + 1];

                for (int i = 0; i < rows; i++)
                {
                    posY[i] = startY + i * cameraHeightMM;
                }
                posY[rows] = endY;
            }
            ;
            //方向标记
            bool isPositive = true;
            for (int i = 0; i < posY.Length; i++)
            {
                List<Position2D> rowPositions = new List<Position2D>();
                if(isPositive)
                {
                    for (int j = 0; j < posX.Length; j++)
                    {
                        rowPositions.Add(new Position2D() { X = posX[j], Y = posY[i] });
                    }
                }
                else
                {
                    for (int j = posX.Length - 1; j >= 0; j--)
                    {
                        rowPositions.Add(new Position2D() { X = posX[j], Y = posY[i] });
                    }
                }
                isPositive = !isPositive;
                positions.Add(rowPositions);
            }

            return positions;
        }

        private int _crossSize = 5;
        [RelayCommand]
        private void CreatUnitRoi()
        {
            if (CurrentFrameData == null)
            {
                MessageBox.Show("请先采集一张图片", "Tips:");
            }
            string roiName = $"WaferUnitModel_ROI";
          
            var roi = CreateRectangleROI(roiName);
        }

        [RelayCommand]
        private void SetUnitModel()
        {
            string modelExt = ".shm";
            if (IsUseShapeModel)
            {
                modelExt = ".shm";
            }
            else
            {
                modelExt = ".ncm";
            }

            string roiName = $"WaferUnitModel_ROI";
            var roi = ROILayers.GetROIByName(roiName);
            if (roi == null)
            {
                MessageBox.Show("请先创建ROI", "Tips:");
                return;
            }
            
            var rect = roi.GetRectROI().ToRect();
            string imgPath = Path.Combine(_currentRecipe.RecipeAttachmentPath,_waferMapInfo.Name, _waferMapInfo.WaferImageSaveName);
            if(!File.Exists(imgPath))
            {
                return;
            }
            var minLine = Math.Min(rect.Width, rect.Height);
            _crossSize = (int)(minLine/2);

            string tempelateSavePath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.Name, _waferMapInfo.UnitTemplateSaveName+ modelExt);
            if (!Directory.Exists(Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.Name)))
            {
                Directory.CreateDirectory(Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.Name));
            }
            if (IsUseShapeModel)
            {
                HalconService.CreateShapeModel(imgPath, tempelateSavePath, rect);
                _waferMapInfo.ShapeModelFindArg.ModelPath = tempelateSavePath;
            }
            else
            {
                HalconService.CreateNccModel(imgPath, tempelateSavePath, rect);
                _waferMapInfo.NccModelFindArg.ModelPath = tempelateSavePath;
            }
        }

        [RelayCommand]
        private void FindUnit()
        {
            string imagePath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.RecipeMoudelDirectory, _waferMapInfo.WaferImageSaveName);

            List<ShapeMatchResult> unitsImgPos = new List<ShapeMatchResult>();

            if(IsShapeModel)
            {
                string modelPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.RecipeMoudelDirectory, _waferMapInfo.UnitTemplateSaveName+".shm");
                unitsImgPos = HalconService.FindAllShape(imagePath,_waferMapInfo.ShapeModelFindArg);
            }
            else
            {
                string modelPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.RecipeMoudelDirectory, _waferMapInfo.UnitTemplateSaveName+".ncm");
                unitsImgPos = HalconService.FindAllNCC(imagePath, _waferMapInfo.NccModelFindArg);
            }

            FindUnitCount = unitsImgPos.Count;
            //给结果画十字
            int[] xs = unitsImgPos.Select(x => (int) x.Column).ToArray();
            int[] ys = unitsImgPos.Select(x => (int) x.Row).ToArray();
            var bitmap = CrossMarker.DrawCrossesOnBmp(imagePath, xs, ys,_crossSize,Color.Red);
            FrameData frameData = FrameData.FromBitmap(bitmap);
            CurrentFrameData = frameData;

            HTuple mat = new HTuple();
            string matPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.RecipeMoudelDirectory, _waferMapInfo.WaferMatSaveName);
            bool res = HalconService.ReadTupele(matPath, out mat);
            int i = 1;
            //var rect = GetUnitByROI(new Rect());
            //获取Unit直接的间隔
           
            _activeUnits.Clear();
            FindUnitPos.Clear();
            foreach (var item in unitsImgPos)
            {
                HalconService.TileImgTrans(mat, item.Row,item.Column,out double posY,out double posX);
                FindUnitPos.Add(new Position2D(posX, posY));
                _activeUnits.Add(new UnitInfo()
                {
                    Id = i,
                    StagePosition = new Position2D() { X = posX, Y = posY },
                    Width = UnitSize.X,
                    Height = UnitSize.Y,
                    IsActive = true
                });
                i++;
            }
            mat.Dispose();

            //临时，用于查看获取的机械坐标
            List<Position2D> stagepos = new List<Position2D>();
            foreach (var item in _activeUnits)
            {
                var p = new Position2D();
                p.X = item.StagePosition.X;
                p.Y = item.StagePosition.Y;
                stagepos.Add(p);
            }
           // CreateWaferMap();
           ;
           
        }

        private List<UnitInfo> _activeUnits = new List<UnitInfo>();
        [ObservableProperty]
        private ObservableCollection<Position2D> findUnitPos = new ObservableCollection<Position2D>();
        [ObservableProperty]
        private Position2D selectedFindUnitPos;
        [RelayCommand]
        private void MoveSelectedFindUnitPos()
        {
            if(selectedFindUnitPos != null)
            {
                _motionService.AxesAbsMove2D(selectedFindUnitPos);
            }
        }
        [RelayCommand]
        private void CreateWaferMap()
        {
            string whiteCamera = _cameraService.GetAllCameras().Where(x => x.Config.CameraType == CameraType.WhiteLightCamera).FirstOrDefault().Config.Name;
            string lensKey = _cameraService.GetCamera(whiteCamera).MFTurret.TurretConfig.LensList.Where(x => x.Magnification == Magnification.Lens_2X).FirstOrDefault().Name;

            //获取wafer中心点
            var waferCenter = new Position2D(GlobalData.RotationCenterCaliResult.CenterX, GlobalData.RotationCenterCaliResult.CenterY);
            waferCenter.X = 187.5106;
            waferCenter.Y = 242.2474;
        
            //拿到chuck中心点偏移量 拍map图相机镜头对应chuck中心标定相机镜头
            var waferCenterOffset = SynthesisService.GetOffsetByKey(_waferMapInfo.WaferMapCameraKey, _waferMapInfo.WaferMapLensKey, whiteCamera, lensKey);
            var newWaferCenter = new Position2D();
            newWaferCenter.X = waferCenter.X - waferCenterOffset.X;
            newWaferCenter.Y = waferCenter.Y - waferCenterOffset.Y;
            double waferDiameter = _currentRecipe.WaferInfo.WaferRadius * 2;
            MapColumn = (int)Math.Floor((waferDiameter /  UnitStep.X));
            MapRow = (int)Math.Floor((waferDiameter / UnitStep.Y));
            //根据unit大小和中心点位置和半径创建wafer map
            var allUnits = GetAllUnitsStartCenter(MapRow, MapColumn, _currentRecipe.WaferInfo.WaferRadius, UnitStep,newWaferCenter);
            List<UnitInfo> acUn = new List<UnitInfo>();

            foreach (var item in allUnits)
            {
                foreach(var unit in item)
                {
                    Rect itemRect = new Rect(unit.StagePosition.X - UnitStep.X / 2, unit.StagePosition.Y - UnitStep.Y / 2, unit.Width, unit.Height);
                    for (int n = 0;n< _activeUnits.Count;n++) 
                    {
                        var actUnit = _activeUnits[n];
                        Position2D pos = new Position2D(actUnit.StagePosition.X, actUnit.StagePosition.Y);
                        if (IsPosInRect(itemRect, pos))
                        {
                            unit.StagePosition.X = actUnit.StagePosition.X;
                            unit.StagePosition.Y = actUnit.StagePosition.Y;
                            unit.IsActive = true;
                            unit.DieInfos = CreateUnitAllDie(_currentRecipe.WaferInfo.DieCount, unit);
                            acUn.Add(unit);
                            break;
                        }
                    }
                }
            }

            UnitInfos = allUnits;

            _waferMapInfo.UnitInfos = allUnits;
            DrawWaferMapInfo info = new DrawWaferMapInfo();
            info.WaferRadius = _currentRecipe.WaferInfo.WaferRadius;
            info.UnitStep.X = UnitStep.X;
            info.UnitStep.Y = UnitStep.Y;
            info.RowCount = MapRow;
            info.ColumnCount = MapColumn;
            info.AllUnits = _waferMapInfo.UnitInfos;
            info.DrawNotchInfo = new DrawNotchInfo();

            DrawWaferMapInfo = info;
        }
        private List<DieInfo> CreateUnitAllDie(int dieCount,UnitInfo unit)
        {
            List<DieInfo> dies = new List<DieInfo>();
            for (int i = 0; i < dieCount; i++)
            {
                DieInfo die = new DieInfo();
                die.Index = i;
                die.UnitInfo = unit;
                dies.Add(die);
            }
            return dies;
        }
        //获取所有Unit从中间开始排列
        private List<List<UnitInfo>> GetAllUnitsStartCenter(int row,int col,double radius,Position2D unitStep, Position2D waferCenter)
        {
            List<List<UnitInfo>> res = new List<List<UnitInfo>>();
            //行列是否为偶数
            bool rowEven = row % 2 == 0;
            bool colEven = col % 2 == 0;
            for(int i = 1; i <= row; i++)
            {
                List<UnitInfo> units = new List<UnitInfo>();
                for(int j = 1; j <= col; j++)
                {
                    double posx = 0;
                    double posy = 0;
                    posx = waferCenter.X + ((j - 1) - (col / 2)) * unitStep.X + unitStep.X / 2;
                    posy = waferCenter.Y + ((i - 1) - (row / 2)) * unitStep.Y + unitStep.Y / 2;
 

                    UnitInfo unit = new UnitInfo()
                    {

                        Id = (i - 1) * col + j,
                        StagePosition = new Position2D()
                        {
                            X = posx,
                            Y = posy,
                            /* X = (j - 1) * unitStep.X + UnitSize.X/2,
                             Y = (i - 1) * unitStep.Y + UnitSize.Y/ 2,*/
                        },
                        IsActive = false,
                        Width = UnitSize.X,
                        Height = UnitSize.Y,
                        Row = i,
                        Column = j
                    };
                    units.Add(unit);
                }
                res.Add(units);
            }
            UnitInfo baseUnit = null;

            //基于当前晶圆图左上角为0，0，对应右下角为机械坐标系0，0
            /*int centerRow = 0;
            int centerCol = 0;
            if (rowEven)
            {
                centerRow =(int) (row / 2);
                if (colEven)
                {
                    centerCol = (int)(col % 2);
                    baseUnit = res[centerRow][centerCol];
                    baseUnit.StagePosition.X = waferCenter.X - unitStep.X/2;
                    baseUnit.StagePosition.Y = waferCenter.Y - unitStep.Y/2;
                }
                else
                {
                    centerCol = (int)(col / 2) + 1;
                    baseUnit = res[centerRow][centerCol];
                    baseUnit.StagePosition.X = waferCenter.X ;
                    baseUnit.StagePosition.Y = waferCenter.Y - unitStep.Y / 2;
                }
            }
            else
            {
                centerRow = (int)(row / 2) + 1;
                if (colEven)
                {
                    centerCol = (int)(col / 2);
                    baseUnit = res[centerRow][centerCol];
                    baseUnit.StagePosition.X = waferCenter.X - unitStep.X / 2;
                    baseUnit.StagePosition.Y = waferCenter.Y;
                }
                else
                {
                    centerCol = (int)(col / 2);
                    baseUnit = res[centerRow][centerCol];
                    baseUnit.StagePosition.X = waferCenter.X;
                    baseUnit.StagePosition.Y = waferCenter.Y;
                }
            }
            if(baseUnit != null)
            {
                foreach(var units in res)
                {
                    foreach(var unit in units)
                    {
                        //根据baseUnit的坐标计算其他Unit的坐标
                        unit.StagePosition.X = baseUnit.StagePosition.X + (unit.Column - baseUnit.Column) * unitStep.X;
                        unit.StagePosition.Y = baseUnit.StagePosition.Y + (unit.Row - baseUnit.Row) * unitStep.Y;
                    }
                }
            }*/
            return res;
        }
        private bool IsPosInRect(Rect rect, Position2D pos)
        {
            return pos.X >= rect.Left && pos.X <= rect.Right && pos.Y >= rect.Top && pos.Y <= rect.Bottom;
        }

        private bool CreateTemplate(string imagePath, Rect roiRect)
        {
            if (imagePath == string.Empty)
            {
                return false;
            }
            if (!File.Exists(imagePath))
            {
                return false;
            }

            // Local iconic variables 

            HObject ho_Image, ho_ROI_0, ho_ImageReduced;

            // Local control variables 

            HTuple hv_ModelID = new HTuple(), hv_isSerializable = new HTuple();
            HTuple hv_SerializedItemHandle = new HTuple(), hv_FileHandle = new HTuple();

            HOperatorSet.GenEmptyObj(out ho_Image);
            HOperatorSet.GenEmptyObj(out ho_ROI_0);
            HOperatorSet.GenEmptyObj(out ho_ImageReduced);

            ho_Image.Dispose();
            HOperatorSet.ReadImage(out ho_Image, imagePath);

            ho_ROI_0.Dispose();
            HOperatorSet.GenRectangle1(out ho_ROI_0, roiRect.TopLeft.Y, roiRect.TopLeft.X, roiRect.BottomRight.Y, roiRect.BottomRight.X);

            ho_ImageReduced.Dispose();
            HOperatorSet.ReduceDomain(ho_Image, ho_ROI_0, out ho_ImageReduced);

            //创建边缘模板(精度高，易漏)
            hv_ModelID.Dispose();
            HOperatorSet.CreateShapeModel(ho_ImageReduced, "auto", -0.39, 0.79, "auto", "auto", "use_polarity", "auto", "auto", out hv_ModelID);



            string modelPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.RecipeMoudelDirectory, _waferMapInfo.UnitTemplateSaveName);
            HOperatorSet.WriteShapeModel(hv_ModelID, modelPath);
            hv_ModelID.Dispose();



            ho_Image.Dispose();
            ho_ROI_0.Dispose();
            ho_ImageReduced.Dispose();


            hv_isSerializable.Dispose();
            hv_SerializedItemHandle.Dispose();
            hv_FileHandle.Dispose();

            return true;
        }
        private void DrawRes(string imgPath, HTuple model, HTuple rows, HTuple cols, HTuple angles)
        {
            HTuple hv_HomMat2D = new HTuple();
            HObject ho_ContoursAffineTrans = new HObject(), image = new HObject(), ho_ImageCopy = new HObject(), hv_Model = new HObject();
            hv_HomMat2D.Dispose();
            hv_Model.Dispose();
            HOperatorSet.GetShapeModelContours(out hv_Model, model, 1);
            //计算从"原始位置"到"匹配位置"的变换矩阵
            HOperatorSet.VectorAngleToRigid(0, 0, 0, rows, cols, angles, out hv_HomMat2D);
            ho_ContoursAffineTrans.Dispose();
            //将模板轮廓按照变换矩阵进行旋转和平移
            HOperatorSet.AffineTransContourXld(hv_Model, out ho_ContoursAffineTrans, hv_HomMat2D);
            image.Dispose();
            HOperatorSet.ReadImage(out image, imgPath);

            HOperatorSet.CopyImage(image, out ho_ImageCopy);
            string LogSource = "CaliService";
            // 创建请求
            var caliData = new CaliData
            {
                ContoursAffineTrans = ho_ContoursAffineTrans.Clone(),
            };
            //uIMutualService.AddContour(calidata);
        }

        /// <summary>
        /// 拼图坐标转换接口
        /// </summary>
        /// <param name="AffineMat">平移矩阵</param>
        /// <param name="ImgRow">图像行坐标:Y</param>
        /// <param name="ImgCol">图像列坐标:X</param>
        /// <param name="PlcY">PlcY坐标</param>
        /// <param name="PlcX">PlcX坐标</param>
        /// <returns>成功true，失败返回false</returns>
        public bool TileImgTrans(HTuple AffineMat, double ImgRow, double ImgCol, out double PlcY, out double PlcX)
        {
            PlcY = -1; PlcX = -1;
            try
            {
                HTuple PlcRow, PlcCol;
                HOperatorSet.AffineTransPoint2d(AffineMat, ImgRow, ImgCol, out PlcRow, out PlcCol);
                PlcX = PlcCol.D;
                PlcY = PlcRow.D;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
        #endregion

        #region test

        [ObservableProperty]
        private bool _isCircle = true;
        [ObservableProperty]
        private int _testRow = 0;

        [ObservableProperty]
        private int _testCol = 0;

        [ObservableProperty]
        private double _testUnitSizeWidth = 0;

        [ObservableProperty]
        private double _testUnitSizeHeight = 0;

        [ObservableProperty]
        private double _testUnitStepX = 0;

        [ObservableProperty]
        private double _testUnitStepY = 0;

        [ObservableProperty]
        private double _firstUnitLeftTopX = 0;

        [ObservableProperty]
        private double _firstUnitLeftTopY = 0;

        [ObservableProperty]
        private ObservableCollection<UnitInfo> _testUnits = new ObservableCollection<UnitInfo>();

        [ObservableProperty]
        private UnitInfo _selectedTestUnit = new UnitInfo();

        [RelayCommand]
        private void SetTestWaferMapInfo()
        {
            
            TestUnits.Clear();
            int index = 1;
            MapRow = TestRow;
            MapColumn = TestCol;

            for (int col = 1; col <= TestCol; col++)
            {
                for (int row = 1; row <= TestRow; row ++)
                {
                    UnitInfo unitInfo = new UnitInfo();
                    unitInfo.Row = row;
                    unitInfo.Column = col;
                    unitInfo.Width = TestUnitSizeWidth;
                    unitInfo.Height = TestUnitSizeHeight;
                    unitInfo.IsActive = true;
                    unitInfo.Id = index;

                    TestUnits.Add(unitInfo);
                    index++;
                }
            }
        }


        [RelayCommand]
        private void ConfrimUnit()
        {
            if(SelectedTestUnit != null)
            {

                Position2D pos = new Position2D(_axisX.GetPosition(), _axisY.GetPosition());
                if (SelectedTestUnit.StagePosition == null)
                    SelectedTestUnit.StagePosition = new Position2D();
                SelectedTestUnit.StagePosition.X = pos.X+ SelectedTestUnit.Width/2;
                SelectedTestUnit.StagePosition.Y = pos.Y+ SelectedTestUnit.Height/2;
                SetAllUnitPos();
                _isCircle = false;
                //UnitInfos = TestUnits;
               // _waferMapInfo.UnitInfos = _testUnits.ToList();
            }
        }

        private void SetAllUnitPos()
        {
            foreach(UnitInfo unitInfo in TestUnits)
            {
                int delRow = unitInfo.Row - SelectedTestUnit.Row;
                int delCol = unitInfo.Column - SelectedTestUnit.Column ;
                if (unitInfo.StagePosition == null)
                    unitInfo.StagePosition = new Position2D();
                unitInfo.StagePosition.X = delCol * TestUnitStepX + SelectedTestUnit.StagePosition.X;
                unitInfo.StagePosition.Y = delRow * TestUnitStepY + SelectedTestUnit.StagePosition.Y;
            }
        }

        [RelayCommand]
        private void MoveUnit()
        {
            if (SelectedTestUnit != null)
            {
                var leftop = new Position2D(SelectedTestUnit.StagePosition.X - SelectedTestUnit.Width/2, SelectedTestUnit.StagePosition.Y - SelectedTestUnit.Height / 2);
                _motionService.AxesAbsMove2D(leftop);
            }
        }

        #endregion

        #region base func

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            _waferMapInfo = recipeModule as WaferMapInfo;
            if (_waferMapInfo == null || recipe == null)
                return;

            if (recipe.WaferMapInfo == _waferMapInfo)
            {
                _currentRecipe = recipe;
            }
            else
            {
                LogService.Error("WaferInfoEditViewModel LoadRecipeData Error: wafer info dose not match recipe");
                return;
            }
            if (_waferMapInfo.UnitSize == null)
            {
                _waferMapInfo.UnitSize = new Position2D();
            }
            UnitInfos = _waferMapInfo.UnitInfos;
            IsUseShapeModel = _waferMapInfo.IsUseShapeModel;
            UnitSize = _waferMapInfo.UnitSize;
            UnitStep = _waferMapInfo.UnitStep;
          

            MapRow = _waferMapInfo.MapRow;
            MapColumn = _waferMapInfo.MapColumn;


            MapRow = _waferMapInfo.MapRow;
            MapColumn = _waferMapInfo.MapColumn;
            DrawWaferMapInfo = _waferMapInfo.GetDrawWaferInfo(recipe.WaferInfo.WaferRadius);
            _cameraService = NavContainer.NavService.Services?.GetService<ICameraService>();
            _motionService = NavContainer.NavService.Services?.GetService<IMotionService>();
            _axisX = _motionService?.AxisX;
            _axisY = _motionService?.AxisY;
            _axisZ = _motionService?.AxisZ;
            _axisR = _motionService?.AxisR;

            SetUnitTip();
            SetUnitStepTip();
        }

        public bool SaveRecipeData()
        {
            try
            {
                //保存非引用类型数据
                _waferMapInfo.MapRow = MapRow;
                _waferMapInfo.MapColumn = MapColumn;
                _waferMapInfo.UnitInfos = UnitInfos.ToList();
                _waferMapInfo.IsUseShapeModel = IsUseShapeModel;
            }
            catch (Exception ex)
            {
                LogService.Error("WaferMapInfoEditViewModel SaveRecipeData Error:" + ex.ToString());
                return false;
            }
            if(_currentRecipe==null)
            {
                LogService.Error("WaferMapInfoEditViewModel SaveRecipeData Error: current recipe is null");
                return false;
            }
            SaveRecipeDataEvent?.Invoke(_currentRecipe);
            return true;
        }

        public bool RunTeach()
        {
            //检查wafer map参数
            if(_waferMapInfo.UnitSize.X == 0 || _waferMapInfo.UnitSize.Y == 0)
            {
                LogService.Error("WaferMapInfo args error: UnitSize is zero！", "RecipeEditModule");
                return false;
            }
            if (_waferMapInfo.UnitStep.X == 0 || _waferMapInfo.UnitStep.Y == 0)
            {
                LogService.Error("WaferMapInfo args error: UnitStep is zero！", "RecipeEditModule");
                return false;
            }
            if(_waferMapInfo.UnitInfos.Count == 0)
            {
                LogService.Error("WaferMapInfo args error: UnitInfos count is zero！", "RecipeEditModule");
                return false;
            }


            return true;
        }

        public bool CancelTeach()
        {
            return true;
        }
        public void UnLoadedView(object sender, RoutedEventArgs e)
        {
            //当页面被卸载时保存recipe数据
            SaveRecipeData();
        }

        #endregion
        public void LoadedView(object sender, RoutedEventArgs e)
        {

        }
    }

   

}
