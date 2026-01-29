using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Model.RecipeModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Base
{
    /// <summary>
    /// 规则信息类
    /// </summary>
    public partial class RuleInfo : ObservableObject
    {
        /// <summary>
        /// 原LoadPort
        /// </summary>
        [ObservableProperty]
        private eLoadPort inLoadPort = eLoadPort.LP1;


        /// <summary>
        /// 目的LoadPort
        /// </summary>
        [ObservableProperty]
        private eLoadPort outLoadPort = eLoadPort.LP1;

        /// <summary>
        /// 原槽号
        /// </summary>
        [ObservableProperty]
        private string inSlot="";

        /// <summary>
        /// 目的槽号
        /// </summary>
        [ObservableProperty]
        private string outSlot="";

        /// <summary>
        /// 配方
        /// </summary>
        [ObservableProperty]
        private MeasureRecipe? recipe;

        /// <summary>
        /// 循环次数
        /// </summary>
        [ObservableProperty]
        private int cycleNumber = 1;


    }
}
