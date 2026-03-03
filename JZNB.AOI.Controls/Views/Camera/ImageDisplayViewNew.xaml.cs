using HalconDotNet;
using JZNB.AOI.Model.Camera.ROI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace JZNB.AOI.Controls.Views.Camera
{
    public class DispHObjectInfo
    {
        /// <summary>
        /// 显示对象名称
        /// </summary>
        public string Name { get; set; } = "";
        /// <summary>
        /// 显示颜色
        /// </summary>
        public string Color { get; set; } = "";
        /// <summary>
        /// 显示对象
        /// </summary>
        public HObject DispItem { get; set; } = new HObject();
        /// <summary>
        /// 是否显示
        /// </summary>
        public bool IsVisible { get; set; } = true;

    }
    /// <summary>
    /// ImageDisplayViewNew.xaml 的交互逻辑
    /// </summary>
    public partial class ImageDisplayViewNew : UserControl
    {
        #region 显示元素
        /// <summary>
        /// 当前显示的图像
        /// </summary>
        private HObject DispImage;
        /// <summary>
        /// 当前显示的ROI对象集合
        /// </summary>
        private List<RoiItem> DispRoiList = new List<RoiItem>();
        /// <summary>
        /// 当前显示的HObject对象集合
        /// </summary>
        private List<DispHObjectInfo> DispHObjectDic = new List<DispHObjectInfo>();

        #endregion

        #region 功能接口
        /// <summary>
        /// 设置显示图像
        /// </summary>
        public bool SetDispImage(HObject Img)
        {
            try
            {
                if (Img != null && Img.IsInitialized())
                {
                    DispImage = Img;
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public void Refresh()
        {
            Repaint();
        }
        #endregion
        #region 私有功能
        /// <summary>
        /// 重绘显示内容，包括图像、ROI和HObject等
        /// </summary>
        private void Repaint()
        {

        }


        #endregion

        public ImageDisplayViewNew()
        {
            InitializeComponent();
        }
    }
}
