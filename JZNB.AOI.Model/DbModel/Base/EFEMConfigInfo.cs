using CommunityToolkit.Mvvm.ComponentModel;
using Dm.util;
using JZNB.AOI.Common;
using JZNB.AOI.Model.DbModel.Tower;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel.Base
{
    /// <summary>
    /// EFEM Config信息
    /// </summary>
    public class EFEMConfigInfo : ObservableObject
    {
        /// <summary>
        /// 主键
        /// </summary>
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
        public int Id { get; set; }


        /// <summary>
        /// IP
        /// </summary>
        private string _IP = "192.168.0.120";

        [SugarColumn(IsNullable = false)]
        public string IP
        {
            get { return _IP; }
            set { SetProperty(ref _IP, value); OnPropertyChanged(); }
        }


        /// <summary>
        /// 端口
        /// </summary>
        private int _Port = 13001;

        [SugarColumn(IsNullable = false)]
        public int Port
        {
            get { return _Port; }
            set { SetProperty(ref _Port, value); OnPropertyChanged(); }
        }


        /// <summary>
        /// 运动指令超时
        /// </summary>

        private int _InitTimeout = 60000;

        [SugarColumn(IsNullable = false)]
        public int InitTimeout
        {
            get { return _InitTimeout; }
            set { SetProperty(ref _InitTimeout, value); OnPropertyChanged(); }
        }

        /// <summary>
        /// 开关门指令超时
        /// </summary>

        private int _OpenCloseTimeout = 20000;

        [SugarColumn(IsNullable = false)]
        public int OpenCloseTimeout
        {
            get { return _OpenCloseTimeout; }
            set { SetProperty(ref _OpenCloseTimeout, value); OnPropertyChanged(); }
        }


        /// <summary>
        /// 运动指令超时
        /// </summary>

        private int _MoveTimeout = 10000;

        [SugarColumn(IsNullable = false)]
        public int MoveTimeout
        {
            get { return _MoveTimeout; }
            set { SetProperty(ref _MoveTimeout, value); OnPropertyChanged(); }
        }


        /// <summary>
        /// 非运动指令超时
        /// </summary>
        private int _NoMoveTimeout = 5000;

        [SugarColumn(IsNullable = false)]
        public int NoMoveTimeout
        {
            get { return _NoMoveTimeout; }
            set { SetProperty(ref _NoMoveTimeout, value); OnPropertyChanged(); }
        }

        private string brand = eEFEMBrand.FCD.toString();

        public string  Brand
        {
            get { return brand; }
            set { SetProperty(ref brand, value); OnPropertyChanged(); }
        }

        public EFEMConfigInfo Clone()
        {
            return (EFEMConfigInfo)this.MemberwiseClone();
        }

    }
}
