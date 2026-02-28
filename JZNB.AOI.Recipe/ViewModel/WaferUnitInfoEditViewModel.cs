using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HalconDotNet;
using JZNB.AOI.Algo.Model;
using JZNB.AOI.Common;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.VisionService;
using JZNB.AOI.ViewTool.RecipeTool;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Windows;
using MessageBox = System.Windows.MessageBox;
using Path = System.IO.Path;


namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class WaferUnitInfoEditViewModel : RecipeEditViewModelBase , IRecipeEditViewModel
    {
        private WaferUnitInfo _waferUnitInfo;
        public event Action<MeasureRecipe> SaveRecipeDataEvent;

        #region args

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(UnitListVisibility))]
        private bool _isShowUnitList = false;
        public Visibility UnitListVisibility
        {
            get => IsShowUnitList ? Visibility.Visible : Visibility.Hidden;
            set
            {

            }
        }

        [ObservableProperty]
        private List<UnitInfo> _unitInfos = new List<UnitInfo>();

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

        [ObservableProperty]
        private int _dieNumber = 1;
      
        //拼wafer图的缩放倍数
        [ObservableProperty]
        private int _unitOverlap = 0;

        [ObservableProperty]
        private int _unitJumpDistance = 0;

        [ObservableProperty]
        private bool _isFlyGrabUnit = false;

        [ObservableProperty]
        private double _tilUnitImageScale = 0.05;

        private ICameraService _cameraService;
        private IMotionService _motionService;

        public WaferUnitInfoEditViewModel()
        {
            Title = "Wafer Unit Info Edit";
            Init();
        }

        #endregion

        #region func
        CancellationTokenSource _grabImagsCTS = new CancellationTokenSource();
        //线程安全队列存储采集的图片
        BlockingCollection<MarkImageInfo> _dieMarkImages = new BlockingCollection<MarkImageInfo>();
        //走点位拍图同步
        private bool GetMapImageMotion(List<List<Position3D>> grabPos,string cameraKey ,string savePath)
        {
            string subPath = Path.Combine(savePath,"imgs");
            Directory.CreateDirectory(subPath);
            string dataFileName = "PuzzlePoints.txt";
            int count = 0;
            foreach (var rowPos in grabPos)
            {
                foreach (var position in rowPos)
                {
                    if(_grabImagsCTS.IsCancellationRequested)
                    {
                        return false;
                    }
                    if (!_motionService.AxesAbsMove3D(position))
                    {
                        return false;
                    }
                    var img = _cameraService.GetImageByCameraKey(cameraKey);

                    string imgName = count.ToString() + ".jpg";
                    var bmp = img.ToBitmap();
                    string stageName = $"X_{position.X.ToString("0.0000000")}_Y_{position.Y.ToString("0.0000000")}" + ".bmp";
                    bmp.Save(Path.Combine(subPath, stageName), ImageFormat.Bmp);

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
                foreach (var pos in rowPos)
                {
                    positions.Add(count, new Position3D(pos.X, pos.Y, pos.Z));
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

        private string _lastDirPath;

        [RelayCommand]
        private void TilUnitIamge()
        {
            string attendDirPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferUnitInfo.Name);
            string iamgePath = Path.Combine(attendDirPath, _waferUnitInfo.UnitImageSaveName);
            string matPath = Path.Combine(attendDirPath, _waferUnitInfo.UnitMatSaveName);
            TilIamgeAndMoveFile(lastImagePath, iamgePath, matPath ,TilUnitImageScale) ;
        }


        private bool TilIamgeAndMoveFile(string sitesSavePath,string targetImageSavePath, string targetMatSavePath, double tilScale = 0.05)    
        {
            string dirPath = _currentRecipe.RecipeRunningDirPath;
            if (!System.IO.Directory.Exists(dirPath))
            {
                System.IO.Directory.CreateDirectory(dirPath);
            }

            if (!System.IO.Directory.Exists(sitesSavePath))
            {
                return false;
            }
            string dataFileName = "PuzzlePoints.txt";
            HTuple affineMat = new HTuple();
            HObject tileImg = new HObject();
            affineMat.Dispose();
            tileImg.Dispose();

            double scaleX = _cameraService.GetPixelEquivalentByCameraAndLens(SelectedCamera.GetKey(), SelectLens.Name).X;
            //scaleX = 0.00069;
            var res = TileImg.AB1TileImgs(Path.Combine(sitesSavePath, dataFileName), tilScale, scaleX * 1000, out tileImg, out affineMat);
            if (!res)
            {
                LogService.Error("拼图发生异常，拼图失败！", "RecipeModule");
                return false;
            }
            else
            {
                LogService.Info("拼图完成", "RecipeModule");
            }
            string tileImgPath = Path.Combine(sitesSavePath, "TileImg.bmp");
            string matPath = Path.Combine(sitesSavePath, "TileMat.tup");
            if (!Directory.Exists(Directory.GetParent(targetImageSavePath).FullName))
            {
                Directory.CreateDirectory(Directory.GetParent(targetImageSavePath).FullName);
            }
            //复制大图和mat矩阵文件
            FileInfo fileInfo = new FileInfo(tileImgPath);
            fileInfo.CopyTo(targetImageSavePath, true);
    
            FileInfo fileInfo1 = new FileInfo(matPath);
            fileInfo1.CopyTo(targetMatSavePath, true);

            return true;
        }

        [RelayCommand]
        private void CancelGrab()
        {
            //取消拍wafer的线程和流程
            _grabImagsCTS.Cancel();
        }

        [RelayCommand]
        private void MoveToSeletedUnit()
        {
            if(SelectedUnit != null)
            {
                string cameraKey = SelectedCamera.GetKey();
                string lensKey = SelectLens.Name;

                string waferC = _currentRecipe.WaferMapInfo.WaferMapCameraKey;
                string waferl = _currentRecipe.WaferMapInfo.WaferMapLensKey;

                var offset = SynthesisService.GetOffsetByKey(cameraKey, lensKey, waferC, waferl);
                var waferOffset = _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset;
                Position3D centerPos = new Position3D();
                centerPos.X = SelectedUnit.StagePosition.X + _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset.X;
                centerPos.Y = SelectedUnit.StagePosition.Y + _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset.Y;
                centerPos.X = centerPos.X - offset.X;
                centerPos.Y = centerPos.Y - offset.Y;
                centerPos.Z = _currentRecipe.WaferMapInfo.PositionZ - offset.Z;


                _motionService.AxesAbsMove3D(centerPos);
            }
        }

        [RelayCommand]
        private void LoadUnitImage()
        {
            string attendDirPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferUnitInfo.Name);
            string iamgePath = Path.Combine(attendDirPath, _waferUnitInfo.UnitImageSaveName);
            if(!File.Exists(iamgePath))
            {
                LogService.Error("图片不存在！", "RecipeModule");
                return;
            }
            var img = new Bitmap(iamgePath);
            var frameData =  FrameData.FromBitmap(img);
            CurrentFrameData = frameData;
        }

        private void Init()
        {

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
        private string lastImagePath;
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
            _grabImagsCTS = new CancellationTokenSource();
            string cameraKey = SelectedCamera.GetKey();
            string lensKey = SelectLens.Name;
            _waferUnitInfo.UnitImageCameraKey = cameraKey;
            _waferUnitInfo.UnitImageLensKey = lensKey;
            if (_waferUnitInfo.TemplateUnitRowColumn == null)
                _waferUnitInfo.TemplateUnitRowColumn = new RowColumn();
            _waferUnitInfo.TemplateUnitRowColumn.Row = SelectedUnit.Row;
            _waferUnitInfo.TemplateUnitRowColumn.Column = SelectedUnit.Column;
            string waferC = _currentRecipe.WaferMapInfo.WaferMapCameraKey;
            string waferl = _currentRecipe.WaferMapInfo.WaferMapLensKey;

            var offset = SynthesisService.GetOffsetByKey(cameraKey, lensKey, waferC, waferl);
            var waferOffset = _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset;
            Position2D centerPos = new Position2D();
            centerPos.X = SelectedUnit.StagePosition.X + _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset.X;
            centerPos.Y = SelectedUnit.StagePosition.Y + _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset.Y;
            centerPos.X = centerPos.X - offset.X;
            centerPos.Y = centerPos.Y - offset.Y;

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
            var pos2D = GetUnitPos2D(scale, centerPos, cameraSize);
            double posZ = MotionService.AxisZ.GetPosition();
            var pos3D = PositionTranTo3D(pos2D, posZ);
            _waferUnitInfo.GrabUnitZPosition = posZ;
            //拍照
            string dirPath = _currentRecipe.RecipeRunningDirPath;

            string newDirPath = Path.Combine(dirPath, _waferUnitInfo.Name, "UnitMapSites_" + DateTime.Now.ToString("yyyyMMddHHmmss"));
            if (!Directory.Exists(newDirPath))
            {
                Directory.CreateDirectory(newDirPath);
            }
            lastImagePath = newDirPath;
            string dataFileName = "PuzzlePoints.txt";
            int count = 0;
            if (IsFlyGrabUnit)
            {
                Task.Run(() =>
                {
                    if (GetMapImageFlyMotion(pos3D, cameraKey, newDirPath))
                    {
                        string attendDirPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferUnitInfo.Name);
                        string iamgePath = Path.Combine(attendDirPath, _waferUnitInfo.UnitImageSaveName);
                        string matPath = Path.Combine(attendDirPath, _waferUnitInfo.UnitMatSaveName);
                        if(TilIamgeAndMoveFile(newDirPath, iamgePath, matPath, TilUnitImageScale))
                        {
                            _waferUnitInfo.UnitImageFullPath = iamgePath;
                            _waferUnitInfo.UnitMatFullPath = matPath;
                        }
                        
                    }
                    else
                    {
                        LogService.Error("拍大图采集失败!", "RecipeModule");
                        return;
                    }
                }, _grabImagsCTS.Token);
            }
            else
            {
                Task task = Task.Run(() =>
                {
                    if (GetMapImageMotion(pos3D, cameraKey, newDirPath))
                    {
                        string attendDirPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferUnitInfo.Name);
                        string iamgePath = Path.Combine(attendDirPath, _waferUnitInfo.UnitImageSaveName);
                        string matPath = Path.Combine(attendDirPath, _waferUnitInfo.UnitMatSaveName);
                        if (TilIamgeAndMoveFile(newDirPath, iamgePath, matPath, TilUnitImageScale))
                        {
                            _waferUnitInfo.UnitImageFullPath = iamgePath;
                            _waferUnitInfo.UnitMatFullPath = matPath;
                        }
                    }
                    else
                    {
                        LogService.Error("拍大图采图失败!", "RecipeModule");
                    }
                    if(_grabImagsCTS.IsCancellationRequested)
                    {

                    }
                }, _grabImagsCTS.Token);
            }
        }

        private List<List<Position2D>> GetUnitPos2D(Position2D sacle,Position2D centerPos,Position2D cameraSize)
        {
            List<List<Position2D>> positions = new List<List<Position2D>>();
            double overlap = (float)UnitOverlap / 100;

            double centerX = centerPos.X;
            double centerY = centerPos.Y;
    

    
            //计算跃程mm       
            double jumpMM = UnitJumpDistance * sacle.X ;

            double endX = centerX + _selectedUnit.Width/2 + jumpMM;
            double endY = centerY + _selectedUnit.Height / 2 + jumpMM;

            double startX = centerX - _selectedUnit.Width / 2 - jumpMM;
            double startY = centerY - _selectedUnit.Height / 2 - jumpMM;

            double widthMM = endX - startX;
            double heightMM = endY - startY;

            double cameraWidthMM = cameraSize.X * sacle .X  * (1 - overlap);
            double cameraHeightMM = cameraSize.Y * sacle.Y  * (1 - overlap);

            int columns = (int)Math.Ceiling((double)widthMM / cameraWidthMM);
            int rows = (int)Math.Ceiling((double)heightMM / cameraHeightMM);
      
            double[] posX;
            double dw = widthMM / columns;
            posX = new double[columns];
            for (int i = 0; i < columns; i++)
            {
                posX[i] = startX+ (i+1)*(dw)- cameraWidthMM/2;
            }
  

            ;
            double[] posY;
            posY = new double[rows];
            double dh = heightMM / rows;
            for (int i = 0; i < rows; i++)
            {
                posY[i] = startY + (i+1) * (heightMM/ rows)- cameraHeightMM/2;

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
        private List<List<Position3D>> PositionTranTo3D(List<List<Position2D>> pos2D,double posZ)
        { 
            List<List<Position3D>> positions = new List<List<Position3D>>();
            foreach (var rowPos2D in pos2D)
            {
                List<Position3D> rowPos3D = new List<Position3D>();
                foreach (var pos in rowPos2D)
                {
                    rowPos3D.Add(new Position3D() { X = pos.X, Y = pos.Y, Z = posZ });
                }
                positions.Add(rowPos3D);
            }
            return positions;
        }
        #endregion

        #region base func
        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            _waferUnitInfo = recipeModule as WaferUnitInfo;
            if (_waferUnitInfo == null || recipe == null)
                return;

            if (recipe.WaferUnitInfo == _waferUnitInfo)
            {
                _currentRecipe = recipe;
            }
            else
            {
                LogService.Error("WaferUnitInfoEditViewModel LoadRecipeData Error: wafer info dose not match recipe");
                return;
            }
            UnitOverlap = _waferUnitInfo.OverlaPixel;
            UnitJumpDistance = _waferUnitInfo.JumpDistance;
            IsFlyGrabUnit = _waferUnitInfo.IsFlyGrab;
            TilUnitImageScale = _waferUnitInfo.TilUnitImageScale;
            DrawWaferMapInfo = _currentRecipe.WaferMapInfo.GetDrawWaferInfo();
            _cameraService = NavContainer.NavService.Services?.GetService<ICameraService>();
            _motionService = NavContainer.NavService.Services?.GetService<IMotionService>();

        }

        public bool SaveRecipeData()
        {
            try
            {
                //保存非引用类型数据
                _waferUnitInfo.OverlaPixel = UnitOverlap;
                _waferUnitInfo.JumpDistance = UnitJumpDistance;
                _waferUnitInfo.IsFlyGrab = IsFlyGrabUnit;
                _waferUnitInfo.TilUnitImageScale = TilUnitImageScale;
            }
            catch (Exception ex)
            {
                LogService.Error("WaferUnitInfoEditViewModel SaveRecipeData Error:" + ex.ToString());
                return false;
            }
            if(_currentRecipe==null)
            {
                LogService.Error("WaferUnitInfoEditViewModel SaveRecipeData Error: current recipe is null");
                return false;
            }
            SaveRecipeDataEvent?.Invoke(_currentRecipe);
            return true;
        }

        public bool RunTeach()
        {
            //检查wafer map参数
            /*if(_waferMapInfo.UnitSize.X == 0 || _waferMapInfo.UnitSize.Y == 0)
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
            }*/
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
        public void LoadedView(object sender, RoutedEventArgs e)
        {

        }
        #endregion
    }
}
