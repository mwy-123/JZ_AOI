using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.RecipeModel.Crack.VMConfig
{
    public partial class SelectCreateGoldenDieConfig : ObservableObject
    {
        /// <summary>
        /// 选中Unit的所有Die信息列表
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<DieInfo> dieInfoList = new();
    }
}
