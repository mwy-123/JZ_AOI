using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.VisionCalculate.CaliperInfo
{
    public class CaliperInfoBase : ObservableObject, ICloneable
    {
        #region 通用参数
        private double sigma = 1.0;
        /// <summary>
        /// 高斯滤波标准差，用于边缘检测前的图像平滑
        /// 值越大平滑效果越强，范围：0.4-100
        /// </summary>
        public double Sigma
        {
            get => sigma;
            set
            {
                sigma = Math.Max(0.4, Math.Min(100, value));
                OnPropertyChanged();
            }
        }

        private double threshold = 20.0;
        /// <summary>
        /// 边缘检测阈值，只有梯度大于此值的点才被认为是边缘
        /// 范围：1-255
        /// </summary>
        public double Threshold
        {
            get => threshold;
            set
            {
                threshold = Math.Max(1, Math.Min(255, value));
                OnPropertyChanged();
            }
        }

        private EdgeTransition transition = EdgeTransition.All;
        /// <summary>
        /// 边缘极性类型
        /// </summary>
        public EdgeTransition Transition
        {
            get => transition;
            set
            {
                if (transition != value)
                {
                    transition = value;
                    OnPropertyChanged();
                }
            }
        }

        private EdgeSelect select = EdgeSelect.First;
        /// <summary>
        /// 边缘选择策略
        /// </summary>
        public EdgeSelect Select
        {
            get => select;
            set
            {
                if (select != value)
                {
                    select = value;
                    OnPropertyChanged();
                }
            }
        }


        private int measureThreshold = 5;
        /// <summary>
        /// 抓点阈值（最少有效点数）
        /// </summary>
        public int MeasureThreshold
        {
            get => measureThreshold;
            set
            {
                if (measureThreshold != value)
                {
                    measureThreshold = Math.Max(1, value);
                    OnPropertyChanged();
                }
            }
        }

        #endregion

        #region 辅助方法
        /// <summary>
        /// 获取Halcon边缘极性字符串
        /// </summary>
        public string GetTransitionString()
        {
            return Transition switch
            {
                EdgeTransition.Positive => "positive",
                EdgeTransition.Negative => "negative",
                _ => "all"
            };
        }

        /// <summary>
        /// 获取Halcon边缘选择字符串
        /// </summary>
        public string GetSelectString()
        {
            return Select switch
            {
                EdgeSelect.First => "first",
                EdgeSelect.Last => "last",
                EdgeSelect.Max => "max",
                _ => "all"
            };
        }

        /// <summary>
        /// 从字符串设置边缘极性
        /// </summary>
        public void SetTransitionFromString(string transition)
        {
            Transition = transition?.ToLower() switch
            {
                "positive" => EdgeTransition.Positive,
                "negative" => EdgeTransition.Negative,
                _ => EdgeTransition.All
            };
        }

        /// <summary>
        /// 从字符串设置边缘选择
        /// </summary>
        public void SetSelectFromString(string select)
        {
            Select = select?.ToLower() switch
            {
                "first" => EdgeSelect.First,
                "last" => EdgeSelect.Last,
                "max" => EdgeSelect.Max,
                _ => EdgeSelect.All
            };
        }

        #endregion

        #region ICloneable

        /// <summary>
        /// 创建当前对象的 “浅拷贝”
        /// </summary>
        /// <returns></returns>
        public virtual object Clone()
        {
            return MemberwiseClone();
        }

        #endregion
    }
}
