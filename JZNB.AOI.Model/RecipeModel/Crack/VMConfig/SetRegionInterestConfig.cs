using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera.ROI;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Xml.Serialization;

namespace JZNB.AOI.Model.RecipeModel.Crack.VMConfig
{
    public partial class SetRegionInterestConfig : ObservableObject
    {
        #region 基础参数
        private int alignmentTolerance = 100;
        /// <summary>
        /// 允许的对位偏差（单位：像素）
        /// 用途：对位偏移超过此值会报警
        /// </summary>
        public int AlignmentTolerance
        {
            get { return alignmentTolerance; }
            set { alignmentTolerance = value; OnPropertyChanged(); }
        }



        private int siteDefaultShiftX;
        /// <summary>
        /// Site的默认偏移量X
        /// SiteDefaultShiftX = 原宽 / 缩小倍数
        /// </summary>
        public int SiteDefaultShiftX
        {
            get { return siteDefaultShiftX; }
            set { siteDefaultShiftX = value; OnPropertyChanged(); }
        }




        private int siteDefaultShiftY;
        /// <summary>
        /// Site的默认偏移量Y
        /// SiteDefaultShiftY = 原高 / 缩小倍数
        /// </summary>
        public int SiteDefaultShiftY
        {
            get { return siteDefaultShiftY; }
            set { siteDefaultShiftY = value; OnPropertyChanged(); }
        }


        private int zoneNumber;
        /// <summary>
        /// 含义：Zone编号计数器
        /// 作用：每次新建Zone时，自动递增，用于生成唯一名称（如zone0, zone1, zone2...）
        /// </summary>
        public int ZoneNumber
        {
            get { return zoneNumber; }
            set { zoneNumber = value; OnPropertyChanged(); }
        }





        private bool isSaveImage = false;
        /// <summary>
        /// 是否保存图片
        /// </summary>
        public bool IsSaveImage
        {
            get { return isSaveImage; }
            set { isSaveImage = value; OnPropertyChanged(); }
        }


        private int scalingX;
        /// <summary>
        /// 缩小倍数X
        /// </summary>
        public int ScalingX
        {
            get { return scalingX; }
            set { scalingX = value; OnPropertyChanged(); }
        }


        private int scalingY;
        /// <summary>
        /// 缩小倍数Y
        /// </summary>
        public int ScalingY
        {
            get { return scalingY; }
            set { scalingY = value; OnPropertyChanged(); }
        }


        private int threshold;
        /// <summary>
        /// 阈值
        /// 灰度转黑白的分界线（>阈值=白，<阈值=黑）
        /// </summary>
        public int Threshold
        {
            get { return threshold; }
            set { threshold = value; OnPropertyChanged(); }
        }


        private bool inverse = false;
        /// <summary>
        /// 是否反转
        /// 	黑白颠倒
        /// </summary>
        public bool Inverse
        {
            get { return inverse; }
            set { inverse = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 外部标记需要更新 
        /// 比如其他模块修改了Zone配置       
        /// </summary>
        public bool IsUpdateMergedImages { get; set; }



        private bool isPreProcessSiteImg = false;
        /// <summary>
        /// 是否预处理
        /// 检测前是否先处理图像
        /// </summary>
        public bool IsPreProcessSiteImg
        {
            get { return isPreProcessSiteImg ; }
            set { isPreProcessSiteImg  = value;  OnPropertyChanged(); }
        }

        private bool isUseMorpAfertBin = true;
        /// <summary>
        /// 二值化后形态学操作
        /// 二值化后是否做开闭运算（去噪）
        /// </summary>
        public bool IsUseMorpAfertBin
        {
            get { return isUseMorpAfertBin; }
            set { isUseMorpAfertBin = value; }
        }

        #endregion

        #region 图像参数
        /// <summary>
        /// 黄金模板图
        /// 标准参考图像（没有缺陷的完美样本）
        /// </summary>
        [XmlIgnore]
        public HImage GoldenDieImage { get; set; }


        private HObject binaryImage = new HObject();
        /// <summary>
        /// 二值分布图 - 整体的检测区域分布
        /// </summary>
        [XmlIgnore]
        public HObject BinaryImage
        {
            get { return binaryImage; }
            set { binaryImage = value; OnPropertyChanged(); }
        }
        #endregion

        #region Site 区域
        private List<HObject> siteRegionList = new List<HObject>();
        /// <summary>
        /// Site区域列表集合 - 划分好的所有检测格子
        /// </summary>
        [XmlIgnore]
        public List<HObject> SiteRegionList
        {
            get { return siteRegionList; }
            set { siteRegionList = value; OnPropertyChanged(); }
        }
        #endregion

        #region Zone名称列表集合
        private ObservableCollection<string> zoneNameList = new ObservableCollection<string>();
        /// <summary>
        /// Zone名称列表 - 下拉框显示用
        /// </summary>
        public ObservableCollection<string> ZoneNameList
        {
            get { return zoneNameList; }
            set { zoneNameList = value; OnPropertyChanged(); }
        }
        #endregion

        #region 缺陷参数列表集合
        private ObservableCollection<ZoneDefectParam> zoneDefectParamaList = new ObservableCollection<ZoneDefectParam>();
        /// <summary>
        /// 缺陷参数列表
        /// 每个Zone的缺陷判定规则
        /// </summary>
        public ObservableCollection<ZoneDefectParam> ZoneDefectParamaList
        {
            get { return zoneDefectParamaList; }
            set { zoneDefectParamaList = value; OnPropertyChanged(); }
        }
        #endregion

        #region 定位检测区域参数
        private ImageZoneParame positionZone;
        /// <summary>
        /// 当前选中的定位区参数
        /// 用于图像对位的特殊区域
        /// </summary>
        public ImageZoneParame PositionZone
        {
            get { return positionZone; }
            set { positionZone = value; OnPropertyChanged(); }
        }


        private ObservableCollection<ImageZoneParame> positionZoneList = new ObservableCollection<ImageZoneParame>();
        /// <summary>
        /// 定位区域参数集合
        /// </summary>
        public ObservableCollection<ImageZoneParame> PositionZoneList
        {
            get { return positionZoneList; }
            set { positionZoneList = value; OnPropertyChanged(); }
        }


        private ObservableCollection<ZoneMap> addAutoZoneMapList = new ObservableCollection<ZoneMap>();
        /// <summary>
        /// 含义：自动对位区域列表
        /// 作用：算法自动识别出的对位点（系统自动找到的特征区域）
        /// </summary>
        [XmlIgnore]
        public ObservableCollection<ZoneMap> AddAutoZoneMapList
        {
            get { return addAutoZoneMapList; }
            set { addAutoZoneMapList = value; OnPropertyChanged(); }
        }


        private ObservableCollection<ZoneMap> addZoneMapList = new ObservableCollection<ZoneMap>();
        /// <summary>
        /// 含义：对位区域列表（自动+手动）
        /// 作用：包含自动识别和用户手动添加的所有对位区域
        /// </summary>
        public ObservableCollection<ZoneMap> AddZoneMapList
        {
            get { return addZoneMapList; }
            set { addZoneMapList = value; OnPropertyChanged(); }
        }

        private int myVselectedAddZoneMapIndexar = 0;
        /// <summary>
        /// 当前选中的对位区域序号
        /// </summary>
        public int SelectedAddZoneMapIndex
        {
            get { return myVselectedAddZoneMapIndexar; }
            set { myVselectedAddZoneMapIndexar = value; OnPropertyChanged(); }
        }


        private ZoneMap selectedAddZoneMap = new ZoneMap();
        /// <summary>
        /// 当前选中的对位区域
        /// </summary>
        public ZoneMap SelectedAddZoneMap
        {
            get { return selectedAddZoneMap; }
            set { selectedAddZoneMap = value; }
        }


        private ObservableCollection<ZoneMap> delZoneMapList = new ObservableCollection<ZoneMap>();
        /// <summary>
        /// 含义：删除区域列表
        /// 作用：标记不需要检测的区域（如晶圆上的标记区、边缘废料区）
        /// </summary>
        public ObservableCollection<ZoneMap> DelZoneMapList
        {
            get { return delZoneMapList; }
            set { delZoneMapList = value; OnPropertyChanged(); }
        }

        private int selectedDelZoneMapIndex = 0;
        /// <summary>
        /// 选中的删除Zone索引
        /// </summary>
        public int SelectedDelZoneMapIndex
        {
            get { return selectedDelZoneMapIndex; }
            set { selectedDelZoneMapIndex = value; OnPropertyChanged(); }
        }


        private ZoneMap selectedDelZoneMap = new ZoneMap();
        /// <summary>
        /// 当前选择的删除对位区域
        /// </summary>
        public ZoneMap SelectedDelZoneMap
        {
            get { return selectedDelZoneMap; }
            set { selectedDelZoneMap = value; OnPropertyChanged(); }
        }
        #endregion

        #region 图像检测区域参数
        private ObservableCollection<ImageZoneParame> imageZoneList;
        /// <summary>
        /// 图像检测区域列表
        /// 存放所有 区域的图像属性（大小、偏移、掩膜、二值图等）
        /// </summary>
        public ObservableCollection<ImageZoneParame> ImageZoneList
        {
            get { return imageZoneList; }
            set { imageZoneList = value; OnPropertyChanged(); }
        }

        private ImageZoneParame selectedImageZone;
        /// <summary>
        /// 当前选中图像Zone
        /// 用户正在编辑的Zone（图像层面）
        /// </summary>
        public ImageZoneParame SelectedImageZone
        {
            get { return selectedImageZone; }
            set { selectedImageZone = value; OnPropertyChanged(); }
        }


        private int selectedImageZoneIndex = 0;
        /// <summary>
        /// 含义：当前选中Zone的索引号
        /// 作用：记住用户选了第几个Zone
        /// </summary>
        public int SelectedImageZoneIndex
        {
            get { return selectedImageZoneIndex; }
            set { selectedImageZoneIndex = value; OnPropertyChanged(); }
        }
        #endregion

        #region 算法 配置 参数
        private ObservableCollection<AlgorithmZoneParame> zoneList = new ObservableCollection<AlgorithmZoneParame>();
        /// <summary>
        /// 算法配置列表
        /// 作用：存放所有Zone的算法设置（用什么算法、参数是什么、AI模型等）
        /// </summary>  
        public ObservableCollection<AlgorithmZoneParame> ZoneList
        {
            get { return zoneList; }
            set { zoneList = value; OnPropertyChanged(); }
        }


        private AlgorithmZoneParame selectedZone;
        /// <summary>
        /// 当前选中算法Zone
        /// 用户正在编辑的Zone（算法层面）
        /// </summary>
        public AlgorithmZoneParame SelectedZone
        {
            get { return selectedZone; }
            set { selectedZone = value; OnPropertyChanged(); }
        }


        private int selectedAlgIndex;
        /// <summary>
        /// 选中的检测算法行索引
        /// </summary>  
        public int SelectedAlgIndex
        {
            get { return selectedAlgIndex; }
            set { selectedAlgIndex = value; OnPropertyChanged(); }
        }

        /// <summary>
        ///  Inspection 类库 的 检测算法方法列表
        ///  系统支持的所有检测算法
        /// </summary>
        [XmlIgnore]
        public List<InspectionMethod> InspeMethodList = new List<InspectionMethod>();
        #endregion

        #region ROI 参数
        private ObservableCollection<RoiItem> allRegion = new ObservableCollection<RoiItem>();
        /// <summary>
        /// 含义：所有区域图形集合
        /// 作用：当前显示在界面上的所有可交互图形（矩形、圆形等）
        /// </summary>
        public ObservableCollection<RoiItem> AllRegion
        {
            get { return allRegion; }
            set { allRegion = value; OnPropertyChanged(); }
        }
        #endregion

        #region  通用基础方法
        /// <summary>
        /// 获取定位区域名称
        /// </summary>
        public string GetPosName()
        {
            return "POSITIONING";
        }

        /// <summary>
        /// 检查Zone名称是否存在
        /// </summary>
        public bool CheckName(string name)
        {
            return ImageZoneList.Any(x => x.ZoneName == name);
        }

        /// <summary>
        /// 创建唯一的Zone名称
        /// </summary>
        public void CreateNameID(ref string name)
        {
            name += ZoneNumber.ToString();
            string tempName = name;
            while (CheckName(name))
            {
                ZoneNumber++;
                name = tempName + ZoneNumber.ToString();
            }
            ZoneNumber++;
        }

        /// <summary>
        /// 加载区域名称列表
        /// </summary>
        public void LoadZoneNameList()
        {
            if (ImageZoneList.Count <= 0)
                return;

            var names = new ObservableCollection<string>();
            foreach (var item in ImageZoneList)
            {
                names.Add(item.ZoneName);
            }
            ZoneNameList = names;
        }


        /// <summary>
        /// 是否需要刷新ROI区域列表
        /// </summary>
        public bool IsRefreshROIZoneList()
        {
            if (ImageZoneList.Count > 0)
            {
                foreach (var imgZone in ImageZoneList)
                {
                    if (imgZone.MergedImage == null || !imgZone.MergedImage.IsInitialized())
                    {
                        return true;
                    }
                }
            }
            return false;
        }


        /// <summary>
        /// 设置当前选中的Zone
        /// </summary>
        /// <param name="imageZoneList"></param>
        public void SetSelectedImageZone(ref ObservableCollection<ImageZoneParame> imageZoneList)
        {
            //检查这个索引是否在列表范围内（防止越界崩溃）
            if (SelectedImageZoneIndex < imageZoneList.Count)
            {
                // 把列表中对应索引的Zone设为"当前选中"
                SelectedImageZone = imageZoneList[SelectedImageZoneIndex];
            }
        }

        /// <summary>
        /// 深拷贝ROI集合
        /// </summary>
        public ObservableCollection<RoiItem> CopyAllRegions(ObservableCollection<RoiItem> regionFrom)
        {
            var regionTo = new ObservableCollection<RoiItem>();
            foreach (var region in regionFrom)
            {
                regionTo.Add(region.Clone());
            }
            return regionTo;
        }

        /// <summary>
        /// 缩小Golden图像
        /// </summary>
        public HObject ScaleInImage(HObject image)
        {
            if (image == null || !image.IsInitialized())
                return image;

            try
            {
                HOperatorSet.GetImageSize(image, out HTuple width, out HTuple height);
                long imageLength = width.I * height.I;
                double imageSizeMB = imageLength / (1024.0 * 1024.0);
                int splitValue = 40;

                if (imageSizeMB > splitValue)
                {
                    ScalingX = ScalingY = (int)Math.Ceiling(imageSizeMB / splitValue);

                    int newWidth = width.I / ScalingX;
                    int newHeight = height.I / ScalingY;

                    HOperatorSet.ZoomImageSize(image, out HObject scaledImage, newWidth, newHeight, "constant");
                    return scaledImage;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"缩放图像失败: {ex.Message}");
            }

            return image;
        }

        /// <summary>
        /// 将图片按照缩小倍数放大
        /// </summary>
        public HObject ScaleOutImage(HObject image)
        {
            if (image == null || !image.IsInitialized() || ScalingX == 1)
                return image;

            try
            {
                HOperatorSet.GetImageSize(image, out HTuple width, out HTuple height);
                int newWidth = width.I * ScalingX;
                int newHeight = height.I * ScalingY;

                HOperatorSet.ZoomImageSize(image, out HObject scaledImage, newWidth, newHeight, "constant");
                return scaledImage;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"放大图像失败: {ex.Message}");
                return image;
            }
        }

        /// <summary>
        /// 检查算法参数是否符合范围
        /// </summary>
        public bool CheckAlgParams(out string strErr)
        {
            strErr = "";
            foreach (var zone in ZoneList)
            {
                if (zone.RegionParame != null && zone.RegionParame.ArgumentList.Count > 0)
                {
                    foreach (var argu in zone.RegionParame.ArgumentList)
                    {
                        if (argu.MinVal == "N/A" || argu.MaxVal == "N/A")
                            continue;

                        bool error = false;
                        if (argu.Value == null || argu.Value.ToString() == "")
                        {
                            error = true;
                        }

                        try
                        {
                            IComparable inputValue = Convert.ChangeType(argu.Value, argu.DataType) as IComparable;
                            IComparable minValue = Convert.ChangeType(argu.MinVal, argu.DataType) as IComparable;
                            IComparable maxValue = Convert.ChangeType(argu.MaxVal, argu.DataType) as IComparable;

                            if (inputValue != null && minValue != null && maxValue != null)
                            {
                                if (inputValue.CompareTo(maxValue) > 0 || minValue.CompareTo(inputValue) > 0)
                                {
                                    error = true;
                                }
                            }
                            else
                            {
                                error = true;
                            }

                            if (error)
                            {
                                strErr += $"{zone.RegionParame.FunctionName}-{argu.Name}：值：{inputValue}，最小值：{minValue}，最大值：{maxValue}，不符合范围！\n";
                            }
                        }
                        catch (Exception)
                        {
                            // 忽略转换异常
                        }
                    }
                }
            }

            return string.IsNullOrEmpty(strErr);
        }
        #endregion
    }
}
