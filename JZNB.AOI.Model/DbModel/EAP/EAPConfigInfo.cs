using JZNB.AOI.Model.DbModel.Base;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel.EAP
{
    public class EAPConfigInfo
    {
        [SugarColumn(IsPrimaryKey = true,IsIdentity =true)]
        public int Id { get; set; }
        public string HostIP { get; set; } = "127.0.0.1";
        public int HostPort { get; set; } = 5000;

        public int DeviceID { get; set; } = 1;

        public EAPConfigInfo Clone()
        {
            return (EAPConfigInfo)this.MemberwiseClone();
        }

        public override string ToString()
        {
            return $"HostIP is {HostIP},HostPort is {HostPort},DeviceID is {DeviceID}";
        }
    }
}
