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
        private Guid cJGuid;

        /// <summary>
        /// ProcessJob Guid
        /// </summary>
        [ObservableProperty]
        private Guid pJGuid;
        /// <summary>
        /// ControlJob名称
        /// </summary>
        [ObservableProperty]
        private string controlJobName = "";

        /// <summary>
        /// ProcessJob名称
        /// </summary>
        [ObservableProperty]
        private string processJobName = "";


        /// <summary>
        /// 配方名称
        /// </summary>
        [ObservableProperty]
        private string recipeName = "";


        /// <summary>
        /// LoadPort
        /// </summary>
        [ObservableProperty]
        private string loadPort = "";

        /// <summary>
        /// 槽号
        /// </summary>
        [ObservableProperty]
        private string slots = "";


        /// <summary>
        /// ControlJob状态
        /// </summary>
        [ObservableProperty]
        private string controlJobState = "";

        /// <summary>
        /// ProcessJob状态
        /// </summary>
        [ObservableProperty]
        private string processJobState = "";
    }
}
