using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Service.Motion;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Service.Recipe.Warpage
{
    public class WarpageService : IRecipeService
    {
        public string ModuleName { get; set; } = "WarpageService";
        public MeasureRecipe? Recipe { get; set; }
        WarpageMeasure? warpage;
        IMotionService? motionService;

        WarpageMeasureEvent? warpageModel;

        public WarpageService(IMotionService motion, WarpageMeasureEvent warpageModel)
        {
            motionService = motion;
            this.warpageModel = warpageModel;
        }
        public bool Run(MeasureRecipe recipe)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            //脱机时候调试用
            //if (GlobalData.Simulation)
            //{
            //    return true;
            //}
            Recipe = recipe;

            warpage = Recipe.WarpageMeasure;

            //流程

            if (warpage.IsLoopMeasure)
            {
                CreateLoopMeasure();
            }
            else
            {
                CreateRandomMeasure();
            }

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return true;
        }
        /// <summary>
        /// 圆环测量
        /// </summary>
        /// <returns></returns>
        private bool CreateLoopMeasure()
        {
            try
            {
                warpageModel!.ClearAllCanvas();
                warpageModel!.UpdateLoopMap();
                int pointIndex = 0;
                for (int i = 0; i < warpage!.MeasureLoop.Count; i++)
                {
                    WarpageLoopParam curLoopParam = warpage!.MeasureLoop[i];
                    double innerRadius = i == warpage!.MeasureLoop.Count - 1 ? 0 : warpage!.MeasureLoop[i + 1].X;
                    int count = curLoopParam.Count;

                    int startPointIndex = pointIndex;// 计算当前圈的起始索引
                    bool isClockwise = i % 2 == 0; // 偶数圈顺时针

                    double firstAngle = 0;

                    // 遍历当前圈的所有点
                    for (int j = 0; j < count; j++)
                    {

                        int actualIndex;  // 根据方向计算实际点索引

                        if (isClockwise)
                        {
                            // 顺时针：从起始点开始正向遍历
                            actualIndex = startPointIndex + j;
                        }
                        else
                        {
                            // 逆时针：从起始点开始反向遍历
                            // 对于第一点，使用起始点
                            // 对于后续点，向前移动
                            actualIndex = startPointIndex + count - j - 1;
                        }

                        WarpageMeasurePosition point = warpage.MeasurePoint[actualIndex];

                        // 计算目标角度（考虑方向）
                        double targetAngle = /*isClockwise ?*/ point.R /*: 360 - point.R*/;
                        //if (targetAngle >= 360) targetAngle -= 360;

                        // 执行移动
                        motionService!.AxisX!.MoveAbsolute(curLoopParam.X);
                        motionService!.AxisR!.MoveAbsolute(targetAngle);

                        // 记录第一个点的角度
                        if (j == 0)
                            firstAngle = targetAngle;

                        // 计算下一个角度
                        double startAngle = 0;
                        double endAngle = 0;

                        // 计算下一个点的索引
                        int nextIndex;
                        if (isClockwise)
                        {
                            startAngle = point.R;
                            nextIndex = startPointIndex + j + 1;
                            endAngle = j == count - 1 ? firstAngle : warpage.MeasurePoint[nextIndex].R;
                        }
                        else
                        {
                            endAngle = point.R;
                            nextIndex = startPointIndex + count - j - 1 - 1;
                            startAngle = j == count - 1 ? firstAngle : warpage.MeasurePoint[nextIndex].R;
                        }

                        //WarpageMeasurePosition nextPoint = warpage.MeasurePoint[nextIndex];
                        //nextAngle = isClockwise ? nextPoint.R : 360 - nextPoint.R;
                        //if (nextAngle >= 360) nextAngle -= 360;

                        // 通知更新
                        warpageModel!.NoticeUpdateMap(point, startAngle, endAngle, curLoopParam.X, innerRadius);

                        Thread.Sleep(500);
                    }

                    // 更新 pointIndex，为下一圈做准备
                    pointIndex += count;

                    //for (int j = 0; j < count; j++)
                    //{
                    //    WarpageMeasurePosition point = warpage.MeasurePoint[pointIndex];
                    //    motionService!.AxisX!.MoveAbsolute(curLoopParam.X);
                    //    motionService!.AxisR!.MoveAbsolute(point.R);

                    //    if (j == 0)
                    //        firstAngle = point.R;
                    //    double nextAngle = j == count - 1 ? firstAngle : warpage.MeasurePoint[pointIndex + 1].R;
                    //    warpageModel!.NoticeUpdateMap(point, nextAngle, curLoopParam.X, innerRadius);

                    //    pointIndex++;
                    //    Thread.Sleep(500);
                    //}
                }
                return true;

            }
            catch (OperationCanceledException ex)
            {
                return false;
            }
        }
        /// <summary>
        /// 随机点测量
        /// </summary>
        /// <returns></returns>
        private bool CreateRandomMeasure()
        {
            try
            {
                //warpageModel!.ClearAllCanvas();
                warpageModel!.UpdateDotMap();
                foreach (var point in warpage!.MeasurePoint)
                {
                    //轴移动
                    motionService!.AxesAbsMove2D(point.StagePoint);
                    //获取测量值

                    //更新检测的点
                    warpageModel!.NoticeUpdateMap(point, 0, 0, 0, 0);

                    Thread.Sleep(500);
                }

                return true;
            }
            catch (Exception)
            {
                return false;
            }

        }
    }
}
