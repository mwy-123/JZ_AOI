using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Controls.Model
{
    /// <summary>
    /// 对应显示Job信息的MonitorJob类型
    /// </summary>
    public partial class MonitorJob:ObservableObject
    {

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
        /// 状态
        /// </summary>
        [ObservableProperty]
        private string _State = "";
    }
}
