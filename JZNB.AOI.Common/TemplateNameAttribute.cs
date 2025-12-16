using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Common
{
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum | AttributeTargets.Parameter,
                AllowMultiple = false)]
    public class TemplateNameAttribute : Attribute
    {
        /// <summary>
        /// 模板名称
        /// </summary>
        public string TemplateName { get; }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="displayName">显示名称</param>
        public TemplateNameAttribute(string templateName)
        {
            TemplateName = templateName ?? throw new ArgumentNullException(nameof(templateName));
        }
    }
}
