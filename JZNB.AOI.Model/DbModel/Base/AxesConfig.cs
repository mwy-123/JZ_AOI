using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel.Base
{ 
    //单个轴的配置，加入总的轴配置中然后添加进入数据库
    [Serializable]
    public class AxisConfig
    {
        //!!!轴的key,注意这个key是使用硬件对象唯一且不能重复的属性
        public string AxisKey;

        //轴的类型的Name
        public string AxisType;


        // 轴的显示名称可以和Key一样
        public string AxisName;

        /// <summary>
        /// 轴的品牌，比如acs、PI、音圈电机之类
        /// </summary>
        public string AxisBrand { get; set; }

        // 轴号，这个参数配置轴在驱动或者控制卡上唯一的轴号
        public short AxisNum { get; set; }

        // 卡号，这个参数配置轴所在控制卡的卡号
        public int CardIndex;

        // 回零模式
        public int HomeMode;

        // 脉冲当量 换算为mm
        public int PulseEquivalent;

        /// <summary>
        /// 最大能到的位置
        /// </summary>
        public double AxisRouteMax { get; set; }
        /// <summary>
        /// 最小能到的位置
        /// </summary>
        public double AxisRouteMin { get; set; }

        /// <summary>
        /// 伺服回原点buffer序号
        /// </summary>
        public int HomeBufferIndex { get; set; }

        /// <summary>
        /// 差值小于哪个值可以认定为移动到位
        /// </summary>
        public double AxisRouteOffset { get; set; }

        /// <summary>
        /// 自动运行速度
        /// </summary>
        public double AutoMoveVel { get; set; } = 50;

        /// <summary>
        /// 加速度
        /// </summary>
        public double AccelerationSpeed { get; set; }
        /// <summary>
        /// 减速度
        /// </summary>
        public double DecelerationSpeed { get; set; }
        /// <summary>
        /// 加加速度
        /// </summary>
        public double JerkSpeed { get; set; }
        /// <summary>
        /// 减减速度
        /// </summary>
        public double KillDecelerationSpeed { get; set; }

        /// <summary>
        /// PLC的轴的点位信息
        /// </summary>
        public string PLCPointAddress { get; set; }


        public bool LimitUpAndDownSpeed { get; set; } = false;


        /// <summary>
        /// T轴可以无限旋转，度数会很大。所以需要类似3600度=0度，快速回零
        /// </summary>
        public bool QuickSetThetaPos { get; set; } = false;
        public int UpSpeed { get; set; } = 5;
        public int DownSpeed { get; set; } = 5;
    }


}
