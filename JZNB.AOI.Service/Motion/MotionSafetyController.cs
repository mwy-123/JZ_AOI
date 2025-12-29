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
        private readonly IMotionService? motionService;
        public MotionSafetyController()
        {
            motionService = NavService.Services!.GetService<IMotionService>();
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
                    Console.WriteLine($"Unknown axis: {axisName}, always return safe");
                    return true;
                }
            };
        }

        private bool CheckAxisMotionSafety_Y(double targetPosition)
        {
            if (!CheckAxisSoftLimit(eAxisName.Y.ToString(), targetPosition)) return false;
            return true;
        }

        private bool CheckAxisMotionSafety_X(double targetPosition)
        {
            if (!CheckAxisSoftLimit(eAxisName.X.ToString(), targetPosition)) return false;
            return true;
        }
        private bool CheckAxisMotionSafety_Z(double targetPosition)
        {
            if (!CheckAxisSoftLimit(eAxisName.Z.ToString(), targetPosition)) return false;
            return true;
        }

        private bool CheckAxisMotionSafety_R(double targetPosition)
        {
            if (!CheckAxisSoftLimit(eAxisName.R.ToString(), targetPosition)) return false;

            return true;
        }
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
                LogService.Instance.Warn($"{targetPosition}轴运动越界，目标位置：{targetPosition}，软极限范围：[{negativeSoftLimit}, {positiveSoftLimit}]", "MotionSafetyController");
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
            return true;
        }

        private bool CheckAxisHomeSafety_X()
        {

            return true;
        }
        private bool CheckAxisHomeSafety_Z()
        {

            return true;
        }

        private bool CheckAxisHomeSafety_R()
        {


            return true;
        }
        #endregion


    }
}
