using Dm.util;
using JZNB.AOI.Common;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel.Tower
{
    public partial class TowerConfigInfo
    {
        [SugarColumn(IsPrimaryKey = true,IsIdentity =true)]
        public int ID { get; set; }

        public string TowerState { get; set; } = eTowerState.IDLE.toString();

        public string RedLedState { get; set; } = eLedState.OFF.toString();
        public string GreenLedState { get; set; } = eLedState.OFF.toString();
        public string YellowLedState { get; set; } = eLedState.OFF.toString();
        public string BlueLedState { get; set; } = eLedState.OFF.toString();
        public string BuzzerState { get; set; } = eBuzzerState.OFF.toString();
       
        public TowerConfigInfo Clone()
        {
            return (TowerConfigInfo)this.MemberwiseClone();
        }
    }
}
