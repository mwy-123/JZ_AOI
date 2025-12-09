using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Base
{
    /// <summary>
    /// 位置信息
    /// </summary>
    public class PositionInfo
    {

        public double X { get; set; }

        /// <summary>
        /// y轴脉冲位置
        /// </summary>
        public double Y { get; set; }

        /// <summary>
        /// z轴脉冲位置
        /// </summary>
        public double Z { get; set; }


        /// <summary>
        /// R轴脉冲位置
        /// </summary>
        public double R { get; set; }
      
        public PositionInfo Clone() => JsonConvert.DeserializeObject<PositionInfo>(JsonConvert.SerializeObject(this));
    }
}
