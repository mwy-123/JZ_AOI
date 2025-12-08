using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel.Base
{ 
    //单个轴的配置，加入总的轴配置中然后添加进入数据库
    [Serializable]
    public class MotionCardConfig
    {
        public string IP { get; set; }

        public string Port { get; set; }

        public string CardName { get; set; }

        public string CardType { get; set; }

        public string CardID { get; set; }

        public string Key { get; set; }

        public string Brand { get; set; }
    }
}
