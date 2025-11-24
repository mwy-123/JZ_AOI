using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Base
{
    /// <summary>
    /// 对应显示Job信息的MonitorJob类型
    /// </summary>
    public partial class MonitorJob:ObservableObject
    {
        /// <summary>
        /// ControlJob Guid
        /// </summary>
        [ObservableProperty]
        private Guid _CJGuid;

        /// <summary>
        /// ProcessJob Guid
        /// </summary>
        [ObservableProperty]
        private Guid _PJGuid;
        /// <summary>
        /// ControlJob名称
        /// </summary>
        [ObservableProperty]
        private string _ControlJobName = "";

        /// <summary>
        /// ProcessJob名称
        /// </summary>
        [ObservableProperty]
        private string _ProcessJobName = "";


        /// <summary>
        /// 配方名称
        /// </summary>
        [ObservableProperty]
        private string _RecipeName = "";


        /// <summary>
        /// LoadPort
        /// </summary>
        [ObservableProperty]
        private string _LoadPort = "";

        /// <summary>
        /// 槽号
        /// </summary>
        [ObservableProperty]
        private string _Slots = "";


        /// <summary>
        /// ControlJob状态
        /// </summary>
        [ObservableProperty]
        private string _ControlJobState = "";

        /// <summary>
        /// ProcessJob状态
        /// </summary>
        [ObservableProperty]
        private string _ProcessJobState = "";
    }
}
