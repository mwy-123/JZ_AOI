using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace JZNB.AOI.Model.RecipeModel.Crack.VMConfig
{
    public partial class TrainGoldenConfig : ObservableObject
    {



        private ObservableCollection<HImage> goldDieImages = new();
        /// <summary>
        /// 黄金模板图像列表（每个Die一个）
        /// </summary>
        [XmlIgnore]
        public ObservableCollection<HImage> GoldDieImages
        {
            get { return goldDieImages; }
            set { goldDieImages = value;  OnPropertyChanged(); }
        }



        private ObservableCollection<Tuple<int, int, HImage>> goldDieImageList = new();
        /// <summary>
        /// 多模板训练产生的图像列表
        /// </summary>
        [XmlIgnore]
        public ObservableCollection<Tuple<int, int, HImage>> GoldDieImageList
        {
            get { return goldDieImageList; }
            set { goldDieImageList = value;  OnPropertyChanged(); }
        }

        /// <summary>
        /// 黄金模板保存路径
        /// </summary>
        public string GoldDieImagePath { get; set; }

    }
}
