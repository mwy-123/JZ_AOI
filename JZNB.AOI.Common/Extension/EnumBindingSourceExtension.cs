using System;
using System.Linq;
using System.Windows.Markup;
using System.Collections.Generic;

namespace JZ.AOI.Common
{
    // 用法： ItemsSource="{Binding Source={common:EnumBindingSource {x:Type common:WaferSize}}}"
    public class EnumBindingSourceExtension : MarkupExtension
    {
        public Type EnumType { get; set; }

        public EnumBindingSourceExtension() { }

        public EnumBindingSourceExtension(Type enumType)
        {
            EnumType = enumType;
        }

        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            if (EnumType == null)
                return null;

            if (!EnumType.IsEnum)
                throw new ArgumentException("EnumType must be an enum type");

            // 返回枚举值列表（object 列表），便于 SelectedItem 直接绑定到枚举值
            return Enum.GetValues(EnumType).Cast<object>().ToList();
        }
    }
}