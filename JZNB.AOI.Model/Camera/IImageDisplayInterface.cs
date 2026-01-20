using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Camera.ROI;
using JZNB.AOI.Model.UIInteraction;

namespace JZNB.AOI.Model.Camera
{
    public interface IImageDisplayInterface
    {
        #region 窗口控制
        void FitToWindow();
        void Zoom1To1();
        void ClearWindow();
        void ClearAll();
        #endregion

        #region 图层访问

        /// <summary>
        /// 获取图层
        /// </summary>
        T? GetLayer<T>() where T : DisplayLayer;

        /// <summary>
        /// 获取图层（按类型）
        /// </summary>
        DisplayLayer? GetLayer(DisplayLayerType layerType);

        /// <summary>
        /// 图像图层
        /// </summary>
        ImageLayer ImageLayer { get; }

        /// <summary>
        /// 轮廓图层
        /// </summary>
        ContourLayer ContourLayer { get; }

        /// <summary>
        /// ROI图层
        /// </summary>
        ROILayer ROILayer { get; }

        /// <summary>
        /// 辅助线图层
        /// </summary>
        GuideLayer GuideLayer { get; }

        /// <summary>
        /// 标注图层
        /// </summary>
        AnnotationLayer AnnotationLayer { get; }

        /// <summary>
        /// 设置指定的图层类型是否显示
        /// </summary>
        /// <param name="layerType">图层类型</param>
        /// <param name="visible">是否显示</param>
        void SetLayerVisible(DisplayLayerType layerType, bool visible);

        /// <summary>
        /// 获取指定图层类型的可见性
        /// </summary>
        /// <param name="layerType"></param>
        /// <returns></returns>
        bool GetLayerVisible(DisplayLayerType layerType);
        #endregion

        #region 辅助线控制

        void SetCrosshair(bool show);
        void SetCrosshairCenter(double row, double column);
        void ToggleCrosshair();
        void SetGrid(bool show, string? color = null, int? rows = null, int? cols = null);
        void ToggleGrid();

        #endregion

        #region 标注控制

        void AddTextAnnotation(string text, double row, double column, string color = "green", bool showBox = false);

        void AddAnnotation(AnnotationItem annotation);

        void AddCrossAnnotation(double row, double column, double size = 20, string color = "red");
        void AddCircleAnnotation(double row, double column, double radius, string color = "green");
        void AddArrowAnnotation(double row1, double col1, double row2, double col2, double headLength = 10, double headWidth = 5, string color = "green");
        void AddLineAnnotation(double row1, double col1, double row2, double col2, string color = "green", int lineWidth = 1);
        void ClearAnnotations(string? group = null);

        void ClearAnnotations();
        #endregion

        #region 轮廓控制

        void AddContour(HObject contour, string color = "green",
            int lineWidth = 1, string? group = null);
        void ClearContours(string? group = null);
        void SetContoursVisible(string group, bool visible);

        #endregion

        #region ROI控制

        RoiItem DrawRectangle(string roiName = "");
        RoiItem DrawRectangle2(string roiName = "");
        RoiItem DrawCircle(string roiName = "");
        RoiItem DrawEllipse(string roiName = "");
        void ClearROIs();
        void AssignRoiName(RoiItem roi);


        void AttachROI(RoiItem roi);
        void DetachROI(RoiItem roi);


        void ManualMoveRoi();
        #endregion

        #region 渲染控制

        void RequestRender(bool fullRefresh = false);
        void MarkLayerDirty(DisplayLayerType layerType);
        void MarkAllLayersDirty();

        #endregion
    }
}
