using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.NavContainer;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Printing;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Motion
{
    public class MotionSafetyController
    {
        public string ModuleName { get; set; } = "MotionSafetyController";
        IMotionService? motionService;
        public MotionSafetyController()
        {
            motionService = NavService.Services!.GetRequiredService<IMotionService>();
        }

        #region 检查单轴运动安全
        public Func<double, bool> CheckSingleAxisMotionSafety(string axisName)
        {
            return axisName.ToUpper() switch
            {
                "X" => CheckAxisMotionSafety_X,
                "Y" => CheckAxisMotionSafety_Y,
                "Z" => CheckAxisMotionSafety_Z,
                "R" => CheckAxisMotionSafety_R,
                _ => (pos) =>
                {
                    LogService.Instance.Warn($"未找到对应轴的安全检查，直接返回true", ModuleName);
                    return true;
                }
            };
        }

        private bool CheckAxisMotionSafety_Y(double targetPosition)
        {
            if (!CheckTopPinCylinder()) return false;
            if (!CheckAxisSoftLimit(eAxisName.Y.ToString(), targetPosition)) return false;
            return true;
        }

        private bool CheckAxisMotionSafety_X(double targetPosition)
        {
            if ( !CheckTopPinCylinder()) return false;
            if (!CheckAxisSoftLimit(eAxisName.X.ToString(), targetPosition)) return false;
            double curYPos = motionService!.AxisY!.GetPosition();
            if (curYPos < -1 && !motionService.IoControl!.GetBigFlowModuleCylBackArrive())
            {
                LogService.Instance.Warn($"大流量模块气缸在伸出状态，Y轴不在安全位置，X轴禁止移动", ModuleName);
                return false;
            }
            return true;
        }
        private bool CheckAxisMotionSafety_Z(double targetPosition)
        {
            if (!CheckTopPinCylinder()) return false;
            if (!CheckAxisSoftLimit(eAxisName.Z.ToString(), targetPosition)) return false;
            return true;
        }

        private bool CheckAxisMotionSafety_R(double targetPosition)
        {
            if (!CheckTopPinCylinder()) return false;
            if (!CheckAxisSoftLimit(eAxisName.R.ToString(), targetPosition)) return false;
            double curYPos = motionService!.AxisY!.GetPosition();
            if (curYPos < -1 && !motionService.IoControl!.GetBigFlowModuleCylBackArrive())
            {
                LogService.Instance.Warn($"大流量模块气缸在伸出状态，Y轴不在安全位置，R轴禁止移动", ModuleName);
                return false;
            }
            return true;
        }

        #endregion

        #region 检查单轴回零安全
        public Func<bool> CheckSingleAxisHomeSafety(string axisName)
        {
            return axisName.ToUpper() switch
            {
                "X" => CheckAxisHomeSafety_X,
                "Y" => CheckAxisHomeSafety_Y,
                "Z" => CheckAxisHomeSafety_Z,
                "R" => CheckAxisHomeSafety_R,
                _ => () =>
                {
                    Console.WriteLine($"Unknown axis: {axisName}, always return safe");
                    return true;
                }
            };
        }

        private bool CheckAxisHomeSafety_Y()
        {
            bool result = false;
            result = CheckBigFlowModule() && CheckTopPinCylinder();
            return result;
        }

        private bool CheckAxisHomeSafety_X()
        {
            bool result = false;
            result = CheckBigFlowModule() && CheckTopPinCylinder();
            return result;
        }
        private bool CheckAxisHomeSafety_Z()
        {
            bool result = false;
            result = CheckTopPinCylinder();
            return true;
        }

        private bool CheckAxisHomeSafety_R()
        {
            bool result = false;
            result = CheckBigFlowModule() && CheckTopPinCylinder();

            return result;
        }
        #endregion

        #region 私有方法
        /// <summary>
        /// 轴软极限检查
        /// </summary>
        /// <param name="axisName">轴名</param>
        /// <param name="targetPosition">目标位置</param>
        /// <returns></returns>
        private bool CheckAxisSoftLimit(string axisName, double targetPosition)
        {
            AxisInfo axisInfo = GlobalData.AxisInfos.FirstOrDefault(eAxisName => eAxisName.AxisName == axisName)!;
            double positiveSoftLimit = axisInfo.PositiveSoftLimit;
            double negativeSoftLimit = axisInfo.NegativeSoftLimit;
            if (targetPosition > positiveSoftLimit || targetPosition < negativeSoftLimit)
            {
                LogService.Instance.Warn($"{axisName}轴运动越界，目标位置：{targetPosition}，软极限范围：[{negativeSoftLimit}, {positiveSoftLimit}]", ModuleName);
                return false;
            }
            return true;
        }

        private bool CheckBigFlowModule()
        {
            if (!motionService!.IoControl!.SetExtendFlowCylinder(false))
            {
                LogService.Instance.Warn($"大流量模块气缸缩回失败，大流量模块气缸不在安全位置，禁止回零", ModuleName);
                return false;
            }
            if (!motionService!.IoControl!.GetBigFlowModuleCylBackArrive())
            {
                LogService.Instance.Warn($"未检测到大流量模块气缸在缩回状态，大流量模块气缸不在安全位置，禁止回零", ModuleName);
                return false;
            }
            return true;
        }
        private bool CheckTopPinCylinder()
        {
            //if (!motionService!.IoControl!.SetPinCylinderUp(false))
            //{
            //    LogService.Instance.Warn($"未检测到顶PIN气缸在缩回状态，禁止移动", ModuleName);
            //    return false;
            //}
            //if (!motionService!.IoControl!.GetTopPinCylDownArrive())
            //{
            //    LogService.Instance.Warn($"未检测到顶PIN气缸在缩回状态，禁止移动", ModuleName);
            //    return false;
            //}
            return true;
        }

        #endregion

    }
}
