using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Recipe.Model
{
    //这个类主要用于表示配方树中的一个节点项，包含索引、名称、显示名称、参数和关联对象等属性。
    //一个节点项可以表示配方中的一个具体步骤、参数设置或其他相关信息。
    public partial class RecipeTreeItem :TreeItemBase
    {
        [ObservableProperty]
        private bool _isCompleted = false;
        public RecipeTreeItem(uint index, string name)
        {
            this.Name = name;
            this.Index = index;
            this.DisplayName = name;
        }
        public RecipeTreeItem(uint index, string name, string displayName, object parameter)
        {
            this.Name = name;

            this.Index = index;

            this.Parameter = parameter;

            if (string.IsNullOrEmpty(displayName))
            {
                this.DisplayName = name;
            }
            else
            {
                this.DisplayName = displayName;
            }
        }

        public RecipeTreeItem(uint index, string name, string displayName, object parameter,object itemObject)
        {
            this.Name = name;

            this.Index = index;

            this.Parameter = parameter;

            this.ItemObject = itemObject;

            if (string.IsNullOrEmpty(displayName))
            {
                this.DisplayName = name;
            }
            else
            {
                this.DisplayName = displayName;
            }
        }

    }
}
