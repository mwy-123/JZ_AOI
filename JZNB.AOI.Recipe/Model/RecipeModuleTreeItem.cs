using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace JZNB.AOI.Recipe.Model
{
    //这个类主要用于表示配方树中的一个节点项，包含索引、名称、显示名称、参数和关联对象等属性。
    //一个节点项可以表示配方中的一个具体步骤、参数设置或其他相关信息。
    public partial class RecipeModuleTreeItem :TreeItemBase
    {
        
        [ObservableProperty]
        private RecipeModuleBase _recipeModule;

        private Type _editViewType = null;

        [XmlIgnore]
        public Type EditViewType
        {
            get { return _editViewType; }
            set
            {
                SetProperty(ref _editViewType, value);
                OnPropertyChanged();
            }
        }

        private Type _editViewModelType = null;

        [XmlIgnore]
        public Type EditViewModelType
        {
            get { return _editViewModelType; }
            set
            {
                SetProperty(ref _editViewModelType, value);
                OnPropertyChanged();
            }
        }

        public RecipeModuleTreeItem(uint index, string name, RecipeModuleBase recipeModule)
        {
            this.Name = name;
            this.Index = index;
            this.DisplayName = name;
            this._recipeModule = recipeModule;
        }
        public RecipeModuleTreeItem(uint index, string name, string displayName,RecipeModuleBase recipeModule)
        {
            this.Name = name;

            this.Index = index;

            this._recipeModule = recipeModule;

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
