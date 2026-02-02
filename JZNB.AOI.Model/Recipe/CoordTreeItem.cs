using JZ.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Recipe
{
    public class CoordTreeItem: TreeItemBase
    {
        private object nodeObject;
        public object NodeObject
        {
            get=> nodeObject;
            set
            {
                if(nodeObject != value)
                {
                    SetProperty(ref nodeObject, value);
                }
            }
        }

        private object parentObject;
        public object ParentObject
        {
            get => parentObject;
            set
            {
                if (parentObject != value)
                {
                    SetProperty(ref parentObject, value);
                }
            }
        }

        private PropertyInfo nodePropertyInfo;
        public PropertyInfo NodePropertyInfo
        {
            get => nodePropertyInfo;
            set
            {
                if (nodePropertyInfo != value)
                {
                    SetProperty(ref nodePropertyInfo, value);
                }
            }
        }

        public CoordTreeItem(string name, object nodeObject)
        {
            Name = name;
            NodeObject = nodeObject;
            DisplayName = name;
        }
    }
}
