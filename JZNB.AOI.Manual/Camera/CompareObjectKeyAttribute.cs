using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Manual.Camera
{
    /// <summary>
    /// 某些字段不需要比较
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public class IgnoreCompareAttribute : Attribute { }
    /// <summary>
    /// 某些字段标的xmlignore但是又要比较
    /// </summary>
    public class NeedCompareAttribute : Attribute { }


    /// <summary>
    /// 当两个集合进行比较时，使用该字段来  让  A集合的元素  匹配到B集合的元素，匹配到后，进行比较
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public class CompareObjectKeyAttribute : Attribute { }
}
