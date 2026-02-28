using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera.ROI;
using JZNB.AOI.Model.RecipeModel.Crack;
using JZNB.AOI.Recipe.Crack.Helpers;
using JZNB.AOI.Recipe.Crack.Interface;
using JZNB.AOI.Recipe.Crack.Views;
using Microsoft.Win32;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Xml.Serialization;

namespace JZNB.AOI.Recipe.Crack.ViewModel
{
    /// <summary>
    /// Site ROI 核心配置模型
    /// 管理所有的Zone、算法、图像，是整个检测系统的"总控制面板"
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public partial class SetRegionInterestViewModel :  CrackChildVMlBase
    {

        [ObservableProperty]
        private ICrackContext crackBaseData;

        public override string LogSource => "SetRegionInterestVM";

        #region 构造函数
        public SetRegionInterestViewModel(ICrackContext crackBaseData) : base(crackBaseData)
        {
            CrackBaseData = crackBaseData;
        }
        #endregion

        #region 命令
        /// <summary>
        /// 设置ROI区域
        /// </summary>
        [RelayCommand]
        private void SetRegion()
        {
            // 2. 实例化 Window 并传入 ViewModel (通过你已有的构造函数)
            var roiWindow = new UCSiteROIView(this);

            // 3. 设置所有者（可选，这样弹窗会居中于主窗体，且任务栏合并）
            roiWindow.Owner = Application.Current.MainWindow;

            // 4. 以对话框形式弹出
            bool? result = roiWindow.ShowDialog();

            if (result == true)
            {
                // 处理保存逻辑
            }
        }
        #endregion

        #region 公有方法

        #endregion

        #region Zone图像处理

        /// <summary>
        /// 加载并显示所有图像Zone
        /// </summary>
        public void LoadAndShowAllImageZone(HObject originImg)
        {
            if (originImg == null || !originImg.IsInitialized())
                return;

            if (SetRegionInterestConfig.ImageZoneList.Count > 0)
            {
                foreach (var imgZone in SetRegionInterestConfig.ImageZoneList)
                {
                    CreateOneZoneMergeImages(originImg, imgZone);
                }
            }
            UpdateZoneFinalImage();
        }

        /// <summary>
        /// 直接显示所有图像Zone
        /// </summary>
        public void ShowAllImageZone(HObject originImg)
        {
            if (originImg == null || !originImg.IsInitialized())
                return;

            // 如果ImageZoneList为空，从ZoneList创建
            if (SetRegionInterestConfig.ImageZoneList.Count <= 0 && SetRegionInterestConfig.ZoneList.Count > 0)
            {
                var imageZoneList = new ObservableCollection<ImageZoneParame>();
                foreach (var zone in SetRegionInterestConfig.ZoneList)
                {
                    var found = imageZoneList.FirstOrDefault(item => item.ZoneName == zone.ZoneName);
                    if (found == null)
                    {
                        var imageZone = new ImageZoneParame { ZoneName = zone.ZoneName };
                        imageZoneList.Add(imageZone);
                        MergeImages(zone.ZoneName, originImg, zone.ZoneImage, ref imageZone);
                    }
                    else
                    {
                        MergeImages(zone.ZoneName, originImg, zone.ZoneImage, ref found);
                    }
                }
                SetRegionInterestConfig.ImageZoneList = imageZoneList;

                if (SetRegionInterestConfig.SelectedImageZoneIndex < imageZoneList.Count)
                {
                    SetRegionInterestConfig.SelectedImageZone = imageZoneList[SetRegionInterestConfig.SelectedImageZoneIndex];
                }
            }
            SetRegionInterestConfig.LoadZoneNameList();
        }

        /// <summary>
        /// 创建一个Zone的合成图
        /// </summary>
        public void CreateOneZoneMergeImages(HObject gddImage, ImageZoneParame imageZone)
        {
            if (gddImage == null || !gddImage.IsInitialized() || imageZone == null)
                return;

            try
            {
                HOperatorSet.GetImageSize(gddImage, out HTuple width, out HTuple height);

                HObject zoneImg = null;
                string posName = SetRegionInterestConfig.GetPosName();

                // 如果是定位区，处理添加/删除区域
                if (imageZone.ZoneName == posName)
                {
                    var addImg = BinaryImgHelper.UpdateImg(width.I, height.I, SetRegionInterestConfig.AddZoneMapList);
                    if (addImg != null)
                    {
                        if (zoneImg != null && zoneImg.IsInitialized())
                        {
                            //zoneImg = BinaryImgHelper.AddImages(zoneImg, addImg);
                        }
                        else
                        {
                            //zoneImg = addImg;
                        }
                    }

                    var delImg = BinaryImgHelper.UpdateImg(width.I, height.I, SetRegionInterestConfig.DelZoneMapList);
                    if (delImg != null)
                    {
                        delImg = BinaryImgHelper.InverseImage(delImg);
                        if (zoneImg != null && zoneImg.IsInitialized())
                        {
                            //zoneImg = BinaryImgHelper.MergeZoneImages(zoneImg, delImg);
                        }
                        else
                        {
                            //zoneImg = delImg;
                        }
                    }
                }

                // 更新二值图
                var regions = UpdateBinaryImage(imageZone, gddImage);
                if (regions != null && regions.IsInitialized())
                {
                    imageZone.RegionsImage = regions;
                    if (zoneImg != null && zoneImg.IsInitialized())
                    {
                        //zoneImg = BinaryImgHelper.MergeZoneImages(zoneImg, regions);
                    }
                    else
                    {
                        zoneImg = regions;
                    }
                }

                // 合并掩膜图
                if (imageZone.MaskImage != null && imageZone.MaskImage.IsInitialized() && zoneImg != null)
                {
                    //zoneImg = BinaryImgHelper.MergeZoneImages(zoneImg, imageZone.MaskImage);
                }

                // 合并二值图
                if (imageZone.BinaryImage != null && imageZone.BinaryImage.IsInitialized() && zoneImg != null)
                {
                    //zoneImg = BinaryImgHelper.MergeZoneImages(zoneImg, imageZone.BinaryImage);
                }

                imageZone.ZoneImage = zoneImg;

                if (zoneImg == null || !zoneImg.IsInitialized())
                {
                    imageZone.OffsetImage = null;
                    HOperatorSet.CopyObj(gddImage, out HObject mergedCopy, 1, -1);
                    imageZone.MergedImage = mergedCopy;
                    return;
                }

                // 移动并合并图像
                MoveMergedImages(gddImage, imageZone);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"创建Zone合成图失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 移动合并图像
        /// </summary>
        public void MoveMergedImages(HObject gddImage, ImageZoneParame imageZone)
        {
            if (gddImage == null || !gddImage.IsInitialized())
                return;

            if (imageZone == null || imageZone.ZoneImage == null || !imageZone.ZoneImage.IsInitialized())
            {
                CreateOneZoneMergeImages(gddImage, imageZone);
                return;
            }

            try
            {
                HOperatorSet.GetImageSize(gddImage, out HTuple width, out HTuple height);

                // 移动Zone图像
                //var offsetImg = BinaryImgHelper.MoveImage(
                //    imageZone.ZoneImage,
                //    imageZone.ZoneImageOffsetX,
                //    imageZone.ZoneImageOffsetY,
                //    width.I, height.I);
                //imageZone.OffsetImage = offsetImg;

                // 根据Zone类型用不同颜色合并
                string posName = SetRegionInterestConfig.GetPosName();
                //if (posName == imageZone.ZoneName)
                //{
                //    imageZone.MergedImage = BinaryImgHelper.MergeImagesWithRed(gddImage, offsetImg, "red");
                //}
                //else
                //{
                //    imageZone.MergedImage = BinaryImgHelper.MergeImagesWithBlue(gddImage, offsetImg, "blue");
                //}

                //RefreshMergedImage(imageZone.MergedImage);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"移动合并图像失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 更新选中Zone的合成图
        /// </summary>
        public void UpdateSelectedZoneMergeImages()
        {
            //if (GoldDieImage == null || !GoldDieImage.IsInitialized() || SelectedImageZone == null)
            //    return;

            //CreateOneZoneMergeImages(GoldDieImage, SelectedImageZone);
        }

        /// <summary>
        /// 合并图像（用于显示）
        /// </summary>
        public void MergeImages(string zoneName, HObject originImg, HObject zoneImg, ref ImageZoneParame imageZone)
        {
            if (zoneImg == null || !zoneImg.IsInitialized())
                return;

            try
            {
                HOperatorSet.GetImageSize(originImg, out HTuple width, out HTuple height);

                // 存储ZoneImage
                HOperatorSet.CopyObj(zoneImg, out HObject zoneCopy, 1, -1);
                imageZone.ZoneImage = zoneCopy;

                // 移动Zone图像
                BinaryImgHelper.MoveImage(0,0,originImg, ref zoneImg);
                //imageZone.OffsetImage = offsetImg;

                // 根据Zone类型用不同颜色合并
                string posName = SetRegionInterestConfig.GetPosName();
                if (zoneName == posName)
                {
                    //imageZone.MergedImage = BinaryImgHelper.MergeImagesWithRed(originImg, offsetImg);
                }
                else
                {
                    //imageZone.MergedImage = BinaryImgHelper.MergeImagesWithBlue(originImg, offsetImg);
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"合并图像失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 更新二值图
        /// </summary>
        public HObject UpdateBinaryImage(ImageZoneParame zone, HObject gddImage)
        {
            if (zone == null || gddImage == null || !gddImage.IsInitialized())
                return null;

            // 如果有AllRegion但AllRegions为空，复制过去
            if (zone.AllRegion.Count > 0 && zone.AllRegions.Count == 0)
            {
                foreach (var roi in zone.AllRegion)
                {
                    zone.AllRegions.Add(roi.Clone());
                }
            }

            if (zone.AllRegions == null || zone.AllRegions.Count <= 0)
                return null;

            //return BinaryImgHelper.UpdateBinaryImg(gddImage, zone.AllRegions);
            return null;
        }

        /// <summary>
        /// 更新Zone最终图像
        /// </summary>
        private void UpdateZoneFinalImage()
        {
            foreach (var zone in SetRegionInterestConfig.ZoneList)
            {
                var found = SetRegionInterestConfig.ImageZoneList.FirstOrDefault(item => item.ZoneName == zone.ZoneName);
                if (found != null)
                {
                    //zone.ZoneImage = ScaleOutImage(found.OffsetImage);
                    //zone.InspectedZoneImage = ScaleOutImage(found.MergedImage);
                }
            }
        }

        /// <summary>
        /// 更新Zone图像列表
        /// </summary>
        public void UpdateZoneImageList()
        {
            SetRegionInterestConfig.LoadZoneNameList();
            UpdateZoneFinalImage();
        }

        /// <summary>
        /// 绘制矩形区域
        /// </summary>
        public void DrawRectangles()
        {
            SetRegionInterestConfig.AllRegion.Clear();

            foreach (var zoneMap in SetRegionInterestConfig.AddZoneMapList)
            {
                if (zoneMap.RegionFOV != null)
                {
                    zoneMap.RegionFOV.DrawColor = "red";
                    SetRegionInterestConfig.AllRegion.Add(zoneMap.RegionFOV);
                }
            }

            foreach (var zoneMap in SetRegionInterestConfig.DelZoneMapList)
            {
                if (zoneMap.RegionFOV != null)
                {
                    zoneMap.RegionFOV.DrawColor = "blue";
                    SetRegionInterestConfig.AllRegion.Add(zoneMap.RegionFOV);
                }
            }

            if (SetRegionInterestConfig.SelectedImageZone != null)
            {
                SetRegionInterestConfig.SelectedImageZone.AllRegions.Clear();
                foreach (var roi in SetRegionInterestConfig.AllRegion)
                {
                    SetRegionInterestConfig.SelectedImageZone.AllRegions.Add(roi);
                }
            }
        }

        /// <summary>
        /// 平移定位Zone列表
        /// </summary>
        public void TranslatePositionZoneList(double deltaX, double deltaY)
        {
            if (SetRegionInterestConfig.SelectedImageZone == null)
                return;

            string posName = SetRegionInterestConfig.GetPosName();
            if (SetRegionInterestConfig.SelectedImageZone.ZoneName == posName)
            {
                foreach (var item in SetRegionInterestConfig.AddZoneMapList)
                {
                    if (item.RegionFOV != null)
                    {
                        item.RegionFOV.X += (int)deltaX;
                        item.RegionFOV.Y += (int)deltaY;
                        item.RegionFOV.Col += deltaX;
                        item.RegionFOV.Row += deltaY;
                    }
                }

                foreach (var item in SetRegionInterestConfig.DelZoneMapList)
                {
                    if (item.RegionFOV != null)
                    {
                        item.RegionFOV.X += (int)deltaX;
                        item.RegionFOV.Y += (int)deltaY;
                        item.RegionFOV.Col += deltaX;
                        item.RegionFOV.Row += deltaY;
                    }
                }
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

        #endregion

        #region 保存/加载

        [RelayCommand]
        private void SaveCropImage()
        {
            // 1. 前置检查
            if (SetRegionInterestConfig?.SelectedImageZone == null)
            {
                MessageBox.Show("请先选择一个图像区域！", "提示",
                              MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (SetRegionInterestConfig.GoldenDieImage == null ||
                !SetRegionInterestConfig.GoldenDieImage.IsInitialized())
            {
                MessageBox.Show("黄金模板图像不存在！", "错误",
                              MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            HObject rect = SetRegionInterestConfig.SelectedImageZone.PatternRegion?.Region;
            if (rect == null || !rect.IsInitialized())
            {
                MessageBox.Show("未设置裁剪区域！", "提示",
                              MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 2. 裁剪图像
            HObject img = null;
            try
            {
                img = BinaryImgHelper.CropImage(
                    SetRegionInterestConfig.GoldenDieImage,
                    SetRegionInterestConfig.SelectedImageZone.PatternRegion.DrawingObject);

                if (img == null || !img.IsInitialized())
                {
                    MessageBox.Show("图像裁剪失败！", "错误",
                                  MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
            }
            catch (HalconException ex)
            {
                MessageBox.Show($"裁剪图像时出错：\n{ex.Message}", "Halcon错误",
                              MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }


            // 3. 打开保存对话框
            SaveFileDialog saveFile = new SaveFileDialog
            {
                Filter = "BMP图像 (*.bmp)|*.bmp|JPEG图像 (*.jpg)|*.jpg|PNG图像 (*.png)|*.png|TIFF图像 (*.tif)|*.tif",
                DefaultExt = "bmp",
                FileName = $"{SetRegionInterestConfig.SelectedImageZone.ZoneName}_Cropped_{DateTime.Now:yyyyMMdd_HHmmss}",
                Title = "保存裁剪图像"
            };

            if (saveFile.ShowDialog() != true)
            {
                // 用户点击了取消
                img?.Dispose();
                return;
            }

            // 4. 保存图像
            string filePath = saveFile.FileName;
            string extension = System.IO.Path.GetExtension(filePath).ToLower();

            // 根据扩展名确定图像格式
            string format = extension switch
            {
                ".bmp" => "bmp",
                ".jpg" or ".jpeg" => "jpeg",
                ".png" => "png",
                ".tif" or ".tiff" => "tiff",
                _ => "bmp"
            };

            try
            {
                // Halcon 保存图像
                HOperatorSet.WriteImage(img, format, 0, filePath);

                MessageBox.Show($"图像保存成功！\n路径：{filePath}", "成功",
                              MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (HalconException ex)
            {
                MessageBox.Show($"保存图像失败：\n{ex.Message}", "Halcon错误",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                // 5. 释放资源
                img?.Dispose();
            }
        }

        /// <summary>
        /// 保存配置
        /// </summary>
        public override void Save()
        {
            //try
            //{
            //    if (string.IsNullOrEmpty(CurrentRecipe.RecipeFullPath))
            //        return ;

            //    string filePath = Path.Combine(CurrentRecipe.RecipeFullPath, $"{SetRegionInterestConfig.GetPosName()}.json");
            //    string json = JsonConvert.SerializeObject(this, Formatting.Indented);
            //    File.WriteAllText(filePath, json);

            //    // 保存图像
            //    SaveZoneImages();

            //    return ;
            //}
            //catch (Exception ex)
            //{
            //    LogService.Instance.Error($"保存SiteRoiModel失败: {ex.Message}");
            //    return ;
            //}
        }

        /// <summary>
        /// 保存Zone图像
        /// </summary>
        [RelayCommand]
        private void SaveZoneImages()
        {
            // 1. 前置检查
            if (SetRegionInterestConfig?.SelectedImageZone == null)
            {
                MessageBox.Show("请先选择一个图像区域！", "提示",MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (SetRegionInterestConfig?.SelectedImageZone.ZoneImage == null ||
                !SetRegionInterestConfig.SelectedImageZone.ZoneImage.IsInitialized())
            {
                MessageBox.Show("区域图像不存在！", "错误",MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }


            // 3. 打开保存对话框
            SaveFileDialog saveFile = new SaveFileDialog
            {
                Filter = "BMP图像 (*.bmp)|*.bmp|JPEG图像 (*.jpg)|*.jpg|PNG图像 (*.png)|*.png|TIFF图像 (*.tif)|*.tif",
                DefaultExt = "bmp",
                FileName = $"{SetRegionInterestConfig.SelectedImageZone.ZoneName}_Cropped_{DateTime.Now:yyyyMMdd_HHmmss}",
                Title = "保存裁剪图像"
            };

            if (saveFile.ShowDialog() != true)
            {
                return;
            }

            // 4. 保存图像
            string filePath = saveFile.FileName;
            string extension = System.IO.Path.GetExtension(filePath).ToLower();

            // 根据扩展名确定图像格式
            string format = extension switch
            {
                ".bmp" => "bmp",
                ".jpg" or ".jpeg" => "jpeg",
                ".png" => "png",
                ".tif" or ".tiff" => "tiff",
                _ => "bmp"
            };

            try
            {
                // Halcon 保存图像
                HOperatorSet.WriteImage(SetRegionInterestConfig?.SelectedImageZone.ZoneImage, format, 0, filePath);

                MessageBox.Show($"图像保存成功！\n路径：{filePath}", "成功",
                              MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (HalconException ex)
            {
                MessageBox.Show($"保存图像失败：\n{ex.Message}", "Halcon错误",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        /// <summary>
        /// 创建掩膜
        /// </summary>
        [RelayCommand]
        private void CreateMask()
        { 
            
        }

        /// <summary>
        /// 加载Zone图像
        /// </summary>
        private void LoadZoneImages()
        {
            string imagePath = Path.Combine(CurrentRecipe.RecipeFullPath, "ZoneImages");
            if (!Directory.Exists(imagePath))
                return;

            foreach (var zone in SetRegionInterestConfig.ImageZoneList)
            {
                string zoneFile = Path.Combine(imagePath, $"{zone.ZoneName}_Zone.tiff");
                if (File.Exists(zoneFile))
                {
                    HOperatorSet.ReadImage(out HObject zoneImg, zoneFile);
                    zone.ZoneImage = zoneImg;
                }

                string maskFile = Path.Combine(imagePath, $"{zone.ZoneName}_Mask.tiff");
                if (File.Exists(maskFile))
                {
                    HOperatorSet.ReadImage(out HObject maskImg, maskFile);
                    zone.MaskImage = maskImg;
                }

                string binaryFile = Path.Combine(imagePath, $"{zone.ZoneName}_Binary.tiff");
                if (File.Exists(binaryFile))
                {
                    HOperatorSet.ReadImage(out HObject binaryImg, binaryFile);
                    zone.BinaryImage = binaryImg;
                }
            }
        }


        public override void Load()
        {
        }
        #endregion

        #region IDisposable

        public void Dispose()
        {
            SetRegionInterestConfig.BinaryImage?.Dispose();
            SetRegionInterestConfig.PositionZone?.Dispose();

            foreach (var zone in SetRegionInterestConfig.ImageZoneList)
            {
                zone?.Dispose();
            }
            SetRegionInterestConfig.ImageZoneList.Clear();

            foreach (var zone in SetRegionInterestConfig.ZoneList)
            {
                zone?.Dispose();
            }
            SetRegionInterestConfig.ZoneList.Clear();

            foreach (var roi in SetRegionInterestConfig.SiteRegionList)
            {
                roi?.Dispose();
            }
            SetRegionInterestConfig.SiteRegionList.Clear();

            foreach (var roi in SetRegionInterestConfig.AllRegion)
            {
                roi?.Dispose();
            }
            SetRegionInterestConfig.AllRegion.Clear();

            foreach (var zone in SetRegionInterestConfig.AddZoneMapList)
            {
                zone?.Dispose();
            }
            SetRegionInterestConfig.AddZoneMapList.Clear();

            foreach (var zone in SetRegionInterestConfig.DelZoneMapList)
            {
                zone?.Dispose();
            }
            SetRegionInterestConfig.DelZoneMapList.Clear();
        }

        #endregion
    }
}
