using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Windows.Data;
using System.Windows.Markup;

namespace JZ.AOI.Common
{
    // 将枚举值转换为 DescriptionAttribute 中的 DisplayName（使用已有的 DescriptionHelper）
    public class EnumDescriptionConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is Enum e)
            {
                return DisplayAttributeHelper.GetDisplayName(e);
            }
            return value?.ToString() ?? string.Empty;
        }

        // SelectedItem 使用枚举值，不需要 ConvertBack；若需要，可实现字符串->枚举的解析逻辑
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }

    /// <summary>
    /// DisplayAttribute 帮助类，用于获取应用了 DisplayAttribute 特性的成员信息
    /// </summary>
    public static class DisplayAttributeHelper
    {
        /// <summary>
        /// 获取类型的显示名称
        /// </summary>
        /// <param name="type">目标类型</param>
        /// <param name="fallbackToTypeName">当没有 DisplayAttribute 时是否回退到类型名称</param>
        /// <returns>显示名称</returns>
        public static string GetDisplayName(Type type, bool fallbackToTypeName = true)
        {
            if (type == null)
                throw new ArgumentNullException(nameof(type));

            var displayAttribute = type.GetCustomAttribute<DisplayAttribute>();
            return displayAttribute?.GetName() ?? (fallbackToTypeName ? type.Name : null);
        }

        /// <summary>
        /// 获取类型的描述信息
        /// </summary>
        /// <param name="type">目标类型</param>
        /// <param name="fallbackToTypeName">当没有 DisplayAttribute 时是否回退到类型名称</param>
        /// <returns>描述信息</returns>
        public static string GetDescription(Type type, bool fallbackToTypeName = false)
        {
            if (type == null)
                throw new ArgumentNullException(nameof(type));

            var displayAttribute = type.GetCustomAttribute<DisplayAttribute>();
            return displayAttribute?.GetDescription() ?? (fallbackToTypeName ? type.Name : null);
        }

        /// <summary>
        /// 获取属性的显示名称
        /// </summary>
        /// <param name="propertyInfo">属性信息</param>
        /// <param name="fallbackToPropertyName">当没有 DisplayAttribute 时是否回退到属性名称</param>
        /// <returns>显示名称</returns>
        public static string GetDisplayName(PropertyInfo propertyInfo, bool fallbackToPropertyName = true)
        {
            if (propertyInfo == null)
                throw new ArgumentNullException(nameof(propertyInfo));

            var displayAttribute = propertyInfo.GetCustomAttribute<DisplayAttribute>();
            return displayAttribute?.GetName() ?? (fallbackToPropertyName ? propertyInfo.Name : null);
        }

        /// <summary>
        /// 获取属性的描述信息
        /// </summary>
        /// <param name="propertyInfo">属性信息</param>
        /// <returns>描述信息</returns>
        public static string GetDescription(PropertyInfo propertyInfo)
        {
            if (propertyInfo == null)
                throw new ArgumentNullException(nameof(propertyInfo));

            var displayAttribute = propertyInfo.GetCustomAttribute<DisplayAttribute>();
            return displayAttribute?.GetDescription() ?? string.Empty;
        }

        /// <summary>
        /// 获取属性的提示信息
        /// </summary>
        /// <param name="propertyInfo">属性信息</param>
        /// <returns>提示信息</returns>
        public static string GetPrompt(PropertyInfo propertyInfo)
        {
            if (propertyInfo == null)
                throw new ArgumentNullException(nameof(propertyInfo));

            var displayAttribute = propertyInfo.GetCustomAttribute<DisplayAttribute>();
            return displayAttribute?.GetPrompt() ?? string.Empty;
        }

        /// <summary>
        /// 获取属性的分组名称
        /// </summary>
        /// <param name="propertyInfo">属性信息</param>
        /// <returns>分组名称</returns>
        public static string GetGroupName(PropertyInfo propertyInfo)
        {
            if (propertyInfo == null)
                throw new ArgumentNullException(nameof(propertyInfo));

            var displayAttribute = propertyInfo.GetCustomAttribute<DisplayAttribute>();
            return displayAttribute?.GetGroupName() ?? string.Empty;
        }

        /// <summary>
        /// 获取属性的排序顺序
        /// </summary>
        /// <param name="propertyInfo">属性信息</param>
        /// <returns>排序顺序，如果没有指定则返回null</returns>
        public static int? GetOrder(PropertyInfo propertyInfo)
        {
            if (propertyInfo == null)
                throw new ArgumentNullException(nameof(propertyInfo));

            var displayAttribute = propertyInfo.GetCustomAttribute<DisplayAttribute>();
            return displayAttribute?.GetOrder();
        }

        /// <summary>
        /// 获取字段的显示名称
        /// </summary>
        /// <param name="fieldInfo">字段信息</param>
        /// <param name="fallbackToFieldName">当没有 DisplayAttribute 时是否回退到字段名称</param>
        /// <returns>显示名称</returns>
        public static string GetDisplayName(FieldInfo fieldInfo, bool fallbackToFieldName = true)
        {
            if (fieldInfo == null)
                throw new ArgumentNullException(nameof(fieldInfo));

            var displayAttribute = fieldInfo.GetCustomAttribute<DisplayAttribute>();
            return displayAttribute?.GetName() ?? (fallbackToFieldName ? fieldInfo.Name : null);
        }

        /// <summary>
        /// 获取枚举值的显示名称
        /// </summary>
        /// <param name="enumValue">枚举值</param>
        /// <param name="fallbackToEnumName">当没有 DisplayAttribute 时是否回退到枚举名称</param>
        /// <returns>显示名称</returns>
        public static string GetDisplayName(Enum enumValue, bool fallbackToEnumName = true)
        {
            if (enumValue == null)
                throw new ArgumentNullException(nameof(enumValue));

            var type = enumValue.GetType();
            var memberInfo = type.GetMember(enumValue.ToString()).FirstOrDefault();

            if (memberInfo != null)
            {
                var displayAttribute = memberInfo.GetCustomAttribute<DisplayAttribute>();
                return displayAttribute?.GetName() ?? (fallbackToEnumName ? enumValue.ToString() : null);
            }

            return fallbackToEnumName ? enumValue.ToString() : null;
        }

        /// <summary>
        /// 获取枚举值的描述信息
        /// </summary>
        /// <param name="enumValue">枚举值</param>
        /// <returns>描述信息</returns>
        public static string GetDescription(Enum enumValue)
        {
            if (enumValue == null)
                throw new ArgumentNullException(nameof(enumValue));

            var type = enumValue.GetType();
            var memberInfo = type.GetMember(enumValue.ToString()).FirstOrDefault();

            if (memberInfo != null)
            {
                var displayAttribute = memberInfo.GetCustomAttribute<DisplayAttribute>();
                return displayAttribute?.GetDescription() ?? string.Empty;
            }

            return string.Empty;
        }

        /// <summary>
        /// 获取方法的显示名称
        /// </summary>
        /// <param name="methodInfo">方法信息</param>
        /// <param name="fallbackToMethodName">当没有 DisplayAttribute 时是否回退到方法名称</param>
        /// <returns>显示名称</returns>
        public static string GetDisplayName(MethodInfo methodInfo, bool fallbackToMethodName = true)
        {
            if (methodInfo == null)
                throw new ArgumentNullException(nameof(methodInfo));

            var displayAttribute = methodInfo.GetCustomAttribute<DisplayAttribute>();
            return displayAttribute?.GetName() ?? (fallbackToMethodName ? methodInfo.Name : null);
        }

        /// <summary>
        /// 获取参数的显示名称
        /// </summary>
        /// <param name="parameterInfo">参数信息</param>
        /// <param name="fallbackToParameterName">当没有 DisplayAttribute 时是否回退到参数名称</param>
        /// <returns>显示名称</returns>
        public static string GetDisplayName(ParameterInfo parameterInfo, bool fallbackToParameterName = true)
        {
            if (parameterInfo == null)
                throw new ArgumentNullException(nameof(parameterInfo));

            var displayAttribute = parameterInfo.GetCustomAttribute<DisplayAttribute>();
            return displayAttribute?.GetName() ?? (fallbackToParameterName ? parameterInfo.Name : null);
        }

        /// <summary>
        /// 检查类型是否有 DisplayAttribute
        /// </summary>
        /// <param name="type">目标类型</param>
        /// <returns>是否存在 DisplayAttribute</returns>
        public static bool HasDisplayAttribute(Type type)
        {
            if (type == null)
                throw new ArgumentNullException(nameof(type));

            return type.GetCustomAttribute<DisplayAttribute>() != null;
        }

        /// <summary>
        /// 检查属性是否有 DisplayAttribute
        /// </summary>
        /// <param name="propertyInfo">属性信息</param>
        /// <returns>是否存在 DisplayAttribute</returns>
        public static bool HasDisplayAttribute(PropertyInfo propertyInfo)
        {
            if (propertyInfo == null)
                throw new ArgumentNullException(nameof(propertyInfo));

            return propertyInfo.GetCustomAttribute<DisplayAttribute>() != null;
        }

        /// <summary>
        /// 检查字段是否有 DisplayAttribute
        /// </summary>
        /// <param name="fieldInfo">字段信息</param>
        /// <returns>是否存在 DisplayAttribute</returns>
        public static bool HasDisplayAttribute(FieldInfo fieldInfo)
        {
            if (fieldInfo == null)
                throw new ArgumentNullException(nameof(fieldInfo));

            return fieldInfo.GetCustomAttribute<DisplayAttribute>() != null;
        }

        /// <summary>
        /// 检查枚举值是否有 DisplayAttribute
        /// </summary>
        /// <param name="enumValue">枚举值</param>
        /// <returns>是否存在 DisplayAttribute</returns>
        public static bool HasDisplayAttribute(Enum enumValue)
        {
            if (enumValue == null)
                throw new ArgumentNullException(nameof(enumValue));

            var type = enumValue.GetType();
            var memberInfo = type.GetMember(enumValue.ToString()).FirstOrDefault();
            return memberInfo?.GetCustomAttribute<DisplayAttribute>() != null;
        }
    }

}