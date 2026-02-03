using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Markup;

namespace JZNB.AOI.Resource.Converters
{
    public static class EnumExtensions
    {
        /// <summary>
        /// 获取枚举的Description特性值
        /// </summary>
        public static string GetDescription(this Enum value)
        {
            FieldInfo? field = value.GetType().GetField(value.ToString());
            if (field == null) return value.ToString();

            DescriptionAttribute? attribute = field.GetCustomAttribute<DescriptionAttribute>();
            return attribute?.Description ?? value.ToString();
        }


        /// <summary>
        /// 获取枚举的 Display 名称或 Description
        /// </summary>
        public static string GetDisplayName(this Enum enumValue)
        {
            var field = enumValue.GetType().GetField(enumValue.ToString());
            if (field == null) return enumValue.ToString();

            // 优先获取 DisplayAttribute
            var displayAttr = field.GetCustomAttribute<DisplayAttribute>();
            if (displayAttr != null)
                return displayAttr.Name ?? enumValue.ToString();

            // 其次获取 DescriptionAttribute
            var descAttr = field.GetCustomAttribute<DescriptionAttribute>();
            if (descAttr != null)
                return descAttr.Description;

            return enumValue.ToString();
        }
    }

    public class EnumBindingSourceExtension : MarkupExtension
    {
        public Type EnumType { get; private set; }

        public EnumBindingSourceExtension(Type enumType)
        {
            if (enumType == null || !enumType.IsEnum)
                throw new ArgumentException("必须是枚举类型");
            EnumType = enumType;
        }

        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            return Enum.GetValues(EnumType)
                .Cast<Enum>()
                .Select(e => new EnumDisplayItem
                {
                    Value = e,
                    DisplayName = e.GetDisplayName()
                })
                .ToList();
        }
    }

    /// <summary>
    /// 枚举显示项
    /// </summary>
    public class EnumDisplayItem
    {
        public Enum Value { get; set; }
        public string DisplayName { get; set; }
    }
}
