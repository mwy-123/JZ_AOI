using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Light
{
    public class LightControlInfo
    {
        /// <summary>
        /// 亮度值（0-255或根据设备规格）
        /// </summary>
        private int intensity = 100;
        public int Intensity
        {
            get { return intensity; }
            set { intensity = value; }
        }

        /// <summary>
        /// 开关状态（true=开启，false=关闭）
        /// </summary>
        private bool isOn = false;
        public bool IsOn
        {
            get { return isOn; }
            set { isOn = value; }
        }

        /// <summary>
        /// 是否为常亮模式（true=常亮，false=触发模式）
        /// </summary>
        private bool isInNcMode = true;
        public bool IsInNcMode
        {
            get { return isInNcMode; }
            set { isInNcMode = value; }
        }
    }
}
