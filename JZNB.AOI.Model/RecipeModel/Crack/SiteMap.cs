using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZNB.AOI.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.RecipeModel.Crack
{
    public class SiteMap : ObservableObject, ISiteBase
    {
        private string posInfo = "";
        /// <summary>
        ///存储这个Site的位置描述信息（文字形式）
        /// </summary>
        public string PosInfo
        {
            get { return posInfo; }
            set { posInfo = value; OnPropertyChanged(); }
        }

        private bool isActivate;
        /// <summary>
        /// 标记这个Site是否需要检测
        /// </summary>
        public bool IsActivate
        {
            get { return isActivate; }
            set { isActivate = value; OnPropertyChanged(); }
        }

        private int trainCount;
        /// <summary>
        /// 训练的次数，显示在界面
        /// </summary>
        public int TrainCount
        {
            get { return trainCount; }
            set { trainCount = value; OnPropertyChanged(); }
        }

        private int row;
        /// <summary>
        /// 行号
        /// </summary>
        public int Row
        {
            get { return row; }
            set { row = value; OnPropertyChanged(); }
        }

        private int col;
        /// <summary>
        /// 列号
        /// </summary>
        public int Col
        {
            get { return col; }
            set { col = value; OnPropertyChanged(); }
        }

        private string color;

        public string Color
        {
            get { return color; }
            set { color = value; OnPropertyChanged(); }
        }

        private HImage siteImage;
        /// <summary>
        /// 黄金模板图像
        /// 存储这个Site的"标准图像"，用于后续对比检测
        /// </summary>
        public HImage SiteImage
        {
            get { return siteImage; }
            set { siteImage = value; OnPropertyChanged(); }
        }

        private HObject regionFOV;

        public HObject RegionFOV
        {
            get { return regionFOV; }
            set { regionFOV = value; OnPropertyChanged(); }
        }

        private int stitchImgX;
        /// <summary>
        /// 在拼接图上的位置X
        /// </summary>
        public int StitchImgX
        {
            get { return stitchImgX; }
            set { stitchImgX = value; OnPropertyChanged(); }
        }

        private int stitchImgY;
        /// <summary>
        /// 在拼接图上的位置Y
        /// </summary>
        public int StitchImgY
        {
            get { return stitchImgY; }
            set { stitchImgY = value; OnPropertyChanged(); }
        }


        public SiteMap() { }

        public SiteMap Clone()
        {
            SiteMap siteMap = new SiteMap();
            siteMap.isActivate = IsActivate;
            siteMap.row = Row;
            siteMap.col = Col;
            siteMap.color = Color;
            siteMap.trainCount = TrainCount;
            siteMap.stitchImgX = StitchImgX;
            siteMap.stitchImgY = StitchImgY;

            HImage hImage = new HImage();
            HObject rect = new HObject();

            HOperatorSet.GenEmptyObj(out rect);
            HOperatorSet.CopyObj(RegionFOV, out rect, 1, -1);
            hImage = SiteImage.CopyImage();
            siteMap.siteImage = hImage;
            siteMap.regionFOV = rect;
            return siteMap;
        }

        public override string ToString()
        {
            return PosInfo;
        }

        public void Dispose()
        {
            SiteImage?.Dispose();
            RegionFOV?.Dispose();
        }
    }
}
