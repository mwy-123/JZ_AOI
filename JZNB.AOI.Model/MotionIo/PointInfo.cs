using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.MotionIo
{
    /// <summary>
    /// 点位信息
    /// </summary>
    public class PointInfo
    {

        /// <summary>
        /// 各轴的位置
        /// </summary>
        public double[] Pos = new double[4] { 0, 0, 0, 0 };
        /// <summary>
        /// x轴脉冲位置
        /// </summary>
        public double x
        {
            get
            {
                return Pos[0];
            }

            set
            {
                Pos[0] = value;
            }
        }
        /// <summary>
        /// y轴脉冲位置
        /// </summary>
        public double y
        {
            get
            {
                return Pos[1];
            }

            set
            {
                Pos[1] = value;
            }
        }

        /// <summary>
        /// z轴脉冲位置
        /// </summary>
        public double z
        {
            get
            {
                return Pos[2];
            }

            set
            {
                Pos[2] = value;
            }
        }
        /// <summary>
        /// u轴脉冲位置
        /// </summary>
        public double t
        {
            get
            {
                return Pos[3];
            }

            set
            {
                Pos[3] = value;
            }
        }
        public PointInfo Clone() => JsonConvert.DeserializeObject<PointInfo>(JsonConvert.SerializeObject(this));
    }
}
