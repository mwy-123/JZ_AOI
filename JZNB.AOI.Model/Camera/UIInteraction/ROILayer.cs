using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Model.UIInteraction;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Model.Camera.ROI
{
    public partial class ROILayer : DisplayLayer
    {
        public ROILayer() : base(DisplayLayerType.Rois) { }

        /// <summary>
        /// ROI 列表（改用 ObservableCollection 支持绑定）
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<RoiItem> listROIs = new();


        /// <summary>
        /// 当前选中的 ROI 索引
        /// </summary>
        [ObservableProperty]
        private int selectedIndex = -1;


        /// <summary>
        /// 当前选中的 ROI
        /// </summary>
        [ObservableProperty]
        private RoiItem selectedROI;

        /// <summary>
        /// 绘制图像的窗口句柄
        /// </summary>
        public HWindow _hWindow;

        /// <summary>
        /// 是否已附加到窗口
        /// </summary>
        public bool IsAttached => _hWindow != null;


        #region 窗口附加

        /// <summary>
        /// 所有的ROI附加到 HWindow
        /// </summary>
        public void AttachAll()
        {
            if (_hWindow == null) return;

            // 重新附加所有 ROI
            foreach (var roi in ListROIs)
            {
                AttachROI(roi);
            }
        }

        /// <summary>
        /// 所有的ROI从窗口分离
        /// </summary>
        public void DetachAll()
        {
            if (_hWindow == null) return;

            foreach (var roi in ListROIs)
            {
                DetachROI(roi);
            }

            _hWindow = null;
        }

        #endregion


        #region ROI 管理

        public RoiItem GetROIByName(string roiName)
        {
            var roi = ListROIs.FirstOrDefault(r => r.RoiName == roiName);
            if(roi == null)
            {
                return null;
            }
            return roi;
        }

        /// <summary>
        /// 附加ROI到窗口显示
        /// </summary>
        /// <param name="roi"></param>
        public void AttachROI(RoiItem roi)
        {
            if (_hWindow == null || roi?.DrawingObject == null) return;

            try
            {
                _hWindow.AttachDrawingObjectToWindow(roi.DrawingObject);
            }
            catch { }
        }



        /// <summary>
        /// 取消附加ROI
        /// </summary>
        /// <param name="roi"></param>
        public void DetachROI(RoiItem roi)
        {
            if (_hWindow == null || roi?.DrawingObject == null) return;

            try
            {
                _hWindow.DetachDrawingObjectFromWindow(roi.DrawingObject);
            }
            catch { }
        }

        /// <summary>
        /// 添加 ROI
        /// </summary>
        public void AddROI(RoiItem roi)
        {
            if (roi == null) return;

            // 创建 DrawingObject
            if (roi.DrawingObject == null || !roi.DrawingObject.IsInitialized())
            {
                roi.CreateDrawingObject();
                OnLayerContentChanged();
            }
            else
                return;

            // 绑定回调
            roi.DrawingObject?.OnDrag(OnROIDragCallback);
            roi.DrawingObject?.OnResize(OnROIDragCallback);
            roi.DrawingObject?.OnSelect(OnROIDragCallback);


            // 设置默认样式
            roi.DrawingObject?.SetDrawingObjectParams("color", roi.DrawColor);

            // 添加到列表
            ListROIs.Add(roi);

            // 附加到窗口
            AttachROI(roi);
        }

        /// <summary>
        /// 移除 ROI
        /// </summary>
        public bool RemoveROI(RoiItem roi)
        {
            if (roi == null) return false;

            int index = ListROIs.IndexOf(roi);
            if (index < 0) return false;

            DetachROI(roi);
            ListROIs.Remove(roi);

            // 更新选中状态
            if (SelectedIndex == index)
            {
                SelectedIndex = -1;
                SelectedROI = null;
            }
            else if (SelectedIndex > index)
            {
                SelectedIndex--;
            }

            return true;
        }

        /// <summary>
        /// 根据索引移除 ROI
        /// </summary>
        public bool RemoveROI(int index)
        {
            if (index < 0 || index >= ListROIs.Count) return false;
            return RemoveROI(ListROIs[index]);
        }

        public bool RemoveROI(string roiName)
        {
            var roi = ListROIs.FirstOrDefault(r => r.RoiName == roiName);
            if (roi == null) return false;
            return RemoveROI(roi);
        }

        /// <summary>
        /// 清除所有 ROI
        /// </summary>
        public void ClearROIs()
        {
            foreach (var roi in ListROIs)
            {
                DetachROI(roi);
                roi.Dispose();
            }

            ListROIs.Clear();
            SelectedIndex = -1;
        }

        /// <summary>
        /// 设置选中的 ROI
        /// </summary>
        public void SetActiveROI(int index)
        {
            for (int i = 0; i < ListROIs.Count; i++)
            {
                if (ListROIs[i].DrawingObject == null) continue;

                if (i == index)
                {
                    ListROIs[i].DrawingObject.SetDrawingObjectParams("color", "red");
                    ListROIs[i].IsSelected = true;
                }
                else
                {
                    ListROIs[i].DrawingObject.SetDrawingObjectParams("color", "green");
                    ListROIs[i].IsSelected = false;
                }
            }

            SelectedIndex = index;
            SelectedROI = index >= 0 && index < ListROIs.Count ? ListROIs[index] : null;
        }

        /// <summary>
        /// 根据roi名称获取轮廓
        /// </summary>
        /// <param name="roiname"></param>
        /// <returns></returns>
        public HObject? GetROIRegion(string roiname)
        {
            RoiItem? roiBase =  ListROIs.Where(s => s.RoiName == roiname).FirstOrDefault();
            return roiBase?.Region;
        }

        /// <summary>
        /// 根据roi序号获取轮廓
        /// </summary>
        public HObject? GetROIRegion(int roiIndex)
        {
            RoiItem? roiBase = ListROIs.Where(s => s.RoiIndex == roiIndex).FirstOrDefault();
            return roiBase?.Region;
        }


        /// <summary>
        /// 获取所有 ROI 的 Region 合集
        /// </summary>
        public HObject GetAllRegions()
        {
            HObject result = new HObject();
            result.GenEmptyObj();

            foreach (var roi in ListROIs)
            {
                var region = roi.GetRegion();
                if (region != null && region.IsInitialized())
                {
                    HOperatorSet.ConcatObj(result, region, out result);
                }
            }

            return result;
        }

        #endregion

        #region 方法
        /// <summary>
        /// ROI 变化回调
        /// </summary>
        /// <param name="dobj"></param>
        /// <param name="window"></param>
        /// <param name="type"></param>
        public void OnROIDragCallback(HDrawingObject dobj, HWindow window, string type)
        {
            int index = FindROIIndex(dobj);
            if (index >= 0)
            {
                SetActiveROI(index);
            }
            UpdateROIParameters(dobj);
            // 触发图层变化事件
            OnLayerContentChanged();
        }

        private void UpdateROIParameters(HDrawingObject dobj)
        {
            int index = FindROIIndex(dobj);
            if (index >= 0)
            {
                var roi = ListROIs[index];
                roi.GenerateParameter();
                if (roi.RoiType == RoiType.RotatedRectangle || roi.RoiType == RoiType.Ellipse)
                {
                    roi.GetArrowParam();
                    roi.GenArrowContour_xld(out roi.ArrowContour, roi.DrawArrowInfo);
                }
            }
        }

        private int FindROIIndex(HDrawingObject dobj)
        {
            for (int i = 0; i < ListROIs.Count; i++)
            {
                if (ListROIs[i].DrawingObject?.ID == dobj.ID)
                    return i;
            }
            return -1;
        }

        #endregion

        #region 释放资源

        public void Dispose()
        {
            DetachAll();
            ClearROIs();
        }

        #endregion
    }

    public class ROIEventArgs : EventArgs
    {
        public int Index { get; set; }
        public RoiItem ROI { get; set; }
    }
}
