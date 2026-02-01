using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZ.AOI.Common
{
    public  partial  class TreeItemBase: ObservableObject
    {
        
        private string name ="";
        public string Name
        {
            get { return name; }
            set
            {
                name = value;
                DisplayName = name;
                OnPropertyChanged();
                
            }
        }

        [ObservableProperty]
        private string displayName = "";   

        [ObservableProperty]
        private uint index = 0;

        [ObservableProperty]
        private TreeItemBase parent = null;

        [ObservableProperty]
        private bool _isRoot = false;

        [ObservableProperty]
        private ObservableCollection<TreeItemBase> _children = new ObservableCollection<TreeItemBase>();

        [ObservableProperty]
        private bool isExpanded = false;

        [ObservableProperty]
        private bool isSelected = false;

        [ObservableProperty]
        private bool isEnabled = true;

        [ObservableProperty]
        private Visibility visibility = Visibility.Visible;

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
