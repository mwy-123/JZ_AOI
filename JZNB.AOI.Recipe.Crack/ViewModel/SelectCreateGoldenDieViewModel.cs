using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Camera;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.RecipeModel.Crack;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using JZNB.AOI.Recipe.Crack.Helpers;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.VisionService;
using JZNB.AOI.ViewTool.RecipeTool;
using Microsoft.Extensions.DependencyInjection;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Recipe.Crack.ViewModel
{
    public partial class CrackEditViewModel
    {
        #region 参数
        /// <summary>
        /// 创建模板参数
        /// </summary>
        [ObservableProperty]
        private CreateModelInfo createModelInfo = new CreateModelInfo();

        /// <summary>
        /// 选中Unit的所有Die信息列表
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<DieInfo> dieInfoList = new();

        private DieInfo selectedDieInfo;
        /// <summary>
        /// 当前选择Die
        /// </summary>
        public DieInfo SelectedDieInfo
        {
            get { return selectedDieInfo; }
            set { selectedDieInfo = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 选择左上还是右下集合
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<SelectDieCorner> selectDieCorners = new ObservableCollection<SelectDieCorner>();


        private SelectDieCorner currentSelectDieCorner;
        /// <summary>
        /// 当前选择Die 的角
        /// 左上还是右下
        /// </summary>
        public SelectDieCorner CurrentSelectDieCorner
        {
            get { return currentSelectDieCorner; }
            set { currentSelectDieCorner = value; OnPropertyChanged(); }
        }
        #endregion


        #region  命令
        /// <summary>
        /// Recipe 中  加载UnitMap 图
        /// </summary>
        [RelayCommand]
        public void RecipeLoadUnitMap()
        {
            if (SelectUnitLists == null)
            {
                LogService.Error("当前选择的Unit为空");
                return;
            }
            if (SelectUnitLists.Count != 1)
            {
                LogService.Error("当前选择的Unit需要为单颗");
                return;
            }

            DieInfoList?.Clear();
            foreach (var item in SelectUnitLists)
            {
                foreach (var die in item.DieInfos)
                {
                    DieInfoList?.Add(die);
                }
                if (DieInfoList?.Count != 0)
                {
                    SelectedDieInfo = DieInfoList.First();
                }
            }
        }

        [RelayCommand]
        public void LocaLoadUnitMap()
        {
            return;
        }

        /// <summary>
        /// 设置Die左上角位置
        /// </summary>
        [RelayCommand]
        public void SetDiePos()
        {
            if (SelectedDieInfo == null)
            {
                LogService.Instance.Error("当前未选择Die", LogSource);
                return;
            }
            if (currentSelectDieCorner == null)
            {
                LogService.Instance.Error("未选择是Die的那个角", LogSource);
                return;
            }

            switch (currentSelectDieCorner)
            {
                case SelectDieCorner.LeftTop:
                    SelectedDieInfo.CrackSelectDieData.LeftTopMarkPos.X = AxisX.GetPosition();
                    SelectedDieInfo.CrackSelectDieData.LeftTopMarkPos.Y = AxisY.GetPosition();
                    break;
                case SelectDieCorner.RightDown:
                    SelectedDieInfo.CrackSelectDieData.RightDownMarkPos.X = AxisX.GetPosition();
                    SelectedDieInfo.CrackSelectDieData.RightDownMarkPos.Y = AxisY.GetPosition();
                    break;
            }


        }


        /// <summary>
        /// 创建模板
        /// </summary>
        [RelayCommand]
        public void CreateModel()
        {
            // 1. 前置检查
            if (SelectedDieInfo == null)
            {
                LogService.Instance.Error("当前未选择Die", LogSource);
                return;
            }

            if (CurrentSelectDieCorner == null)
            {
                LogService.Instance.Error("未选择是Die的哪个角", LogSource);
                return;
            }

            if (ROILayers?.SelectedROI == null)
            {
                LogService.Instance.Error("未选择ROI区域", LogSource);
                return;
            }

            // 2. 创建模板
            string cornerName = CurrentSelectDieCorner.ToString();
            var findModelParam = new FindModelParam(cornerName)
            {
                ShapeModeRoi = ROILayers.SelectedROI.Clone(),
                ShapeModeSavePath = Path.Combine(CurrentRecipe.RecipeAttachmentPath, "Crack", cornerName)
            };

            // 3. 创建Shape模型
            HalconService.CreateShapeModel(
                CurrentFrameData.ToHObject(),
                ROILayers.SelectedROI.Region,
                CreateModelInfo,
                out HTuple modelHandle);

            // 4. 设置模板句柄并保存
            findModelParam.ShapeModeHandle = modelHandle.Clone(); ;
            findModelParam.SaveToFile();

            // 5. 添加到集合
            SelectedDieInfo.CrackSelectDieData.CrackMark.Add(findModelParam);

            LogService.Instance.Info($"模板 [{cornerName}] 创建成功", LogSource);
            modelHandle?.Dispose();
        }

        /// <summary>
        /// 计算Die的宽高  相对于 Unit中心位置的距离
        /// </summary>
        [RelayCommand]
        public void Calculate()
        {
            foreach (var die in DieInfoList)
            {
                die.CrackSelectDieData.CurrentCamera = SelectedCamera.Config.CameraType;
                die.CrackSelectDieData.CurrentLen = SelectLens.Magnification;
                //计算每一个Die的宽高
                die.CrackSelectDieData.DieSize.Width = Math.Abs(die.CrackSelectDieData.RightDownMarkPos.X - die.CrackSelectDieData.LeftTopMarkPos.X);
                die.CrackSelectDieData.DieSize.Height = Math.Abs(die.CrackSelectDieData.RightDownMarkPos.Y - die.CrackSelectDieData.LeftTopMarkPos.Y);

                //计算Die中心的机械坐标 => 左上角 + 宽高的一半
                Position2D dieCenter = new Position2D();
                dieCenter.X = die.CrackSelectDieData.LeftTopMarkPos.X + die.CrackSelectDieData.DieSize.Width / 2;
                dieCenter.Y = die.CrackSelectDieData.LeftTopMarkPos.Y - die.CrackSelectDieData.DieSize.Height / 2;

                UnitInfo selectunit = SelectUnitLists.Single();

                //计算Die中心  相对于Unit 中心的距离
                die.CrackSelectDieData.DieRelativeUnitPos.X = dieCenter.X - selectunit.StagePosition.X;
                die.CrackSelectDieData.DieRelativeUnitPos.Y = dieCenter.Y - selectunit.StagePosition.Y;
            }

            //遍历到每行的unit
            foreach (var usitInfos in CurrentRecipe.WaferMapInfo.UnitInfos)
            {
                //遍历每个unit
                foreach (var unit in usitInfos)
                {
                    UnitInfo selectunit = SelectUnitLists.Single();

                    for (int i = 0; i < unit.DieInfos.Count; i++)
                    {
                        //宽高都= 0  说明没有被赋值过
                        if (unit.DieInfos[i].CrackSelectDieData.DieSize.Width == 0 && unit.DieInfos[i].CrackSelectDieData.DieSize.Height == 0)
                        {
                            unit.DieInfos[i].CrackSelectDieData.BelongUnitStagePos = unit.StagePosition;
                            unit.DieInfos[i].CrackSelectDieData.DieSize = selectunit.DieInfos[i].CrackSelectDieData.DieSize;
                            unit.DieInfos[i].CrackSelectDieData.DieRelativeUnitPos = selectunit.DieInfos[i].CrackSelectDieData.DieRelativeUnitPos;  
                        }
                    }

                }
            }
        }
        #endregion
    }
}
