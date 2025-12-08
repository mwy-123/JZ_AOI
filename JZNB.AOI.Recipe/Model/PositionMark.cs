using Cognex.VisionPro;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace JZNB.AOI.Recipe.Model
{
/*    [Serializable]
    public class PositionMark : ObservableObject, IDisposable
    {
        public void Dispose()
        {
            (SourceImage as IDisposable)?.Dispose();
            (MarkFovRegionInStage as IDisposable)?.Dispose();
            (MarkRegionInFov as IDisposable)?.Dispose();
        }
        /// <summary>
        /// 保存mark时的亮度
        /// </summary>
        public int LightWhenSave
        {
            get;
            set;
        } = 0;
        public string UseCamera
        {
            get;
            set;
        } 
        [XmlIgnore]
        public ICogImage SourceImage
        {
            get;
            set;
        }
        [CompareObjectKey]
        public string MarkType
        {
            get { return markId; }
            set { markId = value; OnPropertyChanged(); }
        }
        string markId { get; set; }
        /// <summary>
        /// 强制跳过算法，就使用当前位置作为这一片上mark所在位置（人眼识别）
        /// </summary>
        public bool ForceSkipAlg { get; set; } = false;
        /// <summary>
        /// Mark所在视野在Stage上的区域,做配方时选择的
        /// </summary>
        public virtual CogRectangle MarkFovRegionInStage
        {
            get { return markFovRegionInStage; }
            set
            {
                markFovRegionInStage = value;
                OnPropertyChanged();
            }
        }
        private CogRectangle markFovRegionInStage;

        /// <summary>
        /// Mark所在视野在Stage上的区域，某片经过校准后，得到的最终的mark所在stage坐标
        /// </summary>
        //public virtual CogRectangle RealMarkFovRegionInStage
        //{
        //    get { return realMarkFovRegionInStage; }
        //    set
        //    {
        //        realMarkFovRegionInStage = value;
        //        OnPropertyChanged();
        //    }
        //}
        //private CogRectangle realMarkFovRegionInStage;
        /// <summary>
        /// Mark在视野中的位置
        /// </summary>
        public virtual CogRectangle MarkRegionInFov
        {
            get { return markRegionInFov; }
            set
            {
                markRegionInFov = value;
                OnPropertyChanged();
            }
        }
        private CogRectangle markRegionInFov;

        public override object Clone()
        {
            var newMark = new PositionMark();
            if (SourceImage != null)
            {
                newMark.SourceImage = SourceImage.AClone();
            }
            newMark.MarkType = MarkType;
            newMark.MarkFovRegionInStage = new CogRectangle()
            {
                X = MarkFovRegionInStage.X,
                Y = MarkFovRegionInStage.Y,
            };
            newMark.MarkRegionInFov = new CogRectangle()
            {
                X = MarkRegionInFov.X,
                Y = MarkRegionInFov.Y,
                Width = MarkRegionInFov.Width,
                Height = MarkRegionInFov.Height,
            };
            return newMark;
        }


    }*/
}
