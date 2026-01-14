using JZNB.AOI.Common;
using JZNB.AOI.Model.Base;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Sequence
{
    /// <summary>
    /// 作业服务
    /// </summary>
    public interface ISequenceService
    {
        public Action<eVariableName,string> UpdateVariableAction { get; set; }
        double AlignAngle { get; set; }
        /// <summary>
        /// 实施作业
        /// </summary>
        /// <param name="rules">规则信息</param>
        /// <returns>true:成功，false:失败</returns>
        bool RunSequence(List<RuleInfo> rules);
    }
}
