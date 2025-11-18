using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZ.AOI.Common
{
    public partial class TreeItemBase: ObservableObject
    {
        [ObservableProperty]
        private string _name ="";

        [ObservableProperty]
        private string _displayName = "";   

        [ObservableProperty]
        private uint _index = 0;

        [ObservableProperty]
        private TreeItemBase _parent = null;

        [ObservableProperty]
        private ObservableCollection<TreeItemBase> _children = new ObservableCollection<TreeItemBase>();

        [ObservableProperty]
        private bool _isExpanded = false;

        [ObservableProperty]
        private bool _isSelected = false;

        [ObservableProperty]
        private object _parameter = null;

        [ObservableProperty]
        private object _itemObject = null;

        [ObservableProperty]
        private bool _isEnabled = true;

        [ObservableProperty]
        private bool _isVisible = true;

        //向子节点集合中添加子节点
        public void AddChild(TreeItemBase child)
        {
            if (child != null)
            {
                child.Parent = this;
                this.Children.Add(child);
            }
        }

        //从子节点集合中移除指定子节点
        public void RemoveChild(TreeItemBase child)
        {
            if (child != null && this.Children.Contains(child))
            {
                this.Children.Remove(child);
                child.Parent = null;
            }
        }

        //清空所有子节点
        public void ClearChildren()
        {
            foreach (var child in this.Children)
            {
                child.Parent = null;
            }
            this.Children.Clear();
        }

        //将本节点及其所有子节点展开或折叠
        public void SetExpandedRecursive(bool isExpanded)
        {
            this.IsExpanded = isExpanded;
            foreach (var child in this.Children)
            {
                child.SetExpandedRecursive(isExpanded);
            }
        }

        //设置父节点
        public void SetParent(TreeItemBase parent)
        {
            this.Parent = parent;
        }

        public TreeItemBase(uint index, string name, string displayName)
        {
            this.Name = name;

            this.Index = index;

            if (string.IsNullOrEmpty(displayName))
            {
                this.DisplayName = name;
            }
            else
            {
                this.DisplayName = displayName;
            }
        }

        public TreeItemBase()
        {
        }

        public override string ToString()
        {
            return DisplayName;
        }
    }
}
