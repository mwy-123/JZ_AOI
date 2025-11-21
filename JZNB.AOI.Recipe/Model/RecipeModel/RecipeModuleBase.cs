using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Xml.Serialization;

namespace JZNB.AOI.Recipe.Model
{
    public abstract class RecipeModuleBase: ObservableObject
    {
        private string _name = "";

        [XmlIgnore]
        public string Name
        {
            get { return _name; }
            set
            {
                SetProperty(ref _name, value);
                OnPropertyChanged();
            }
        }

        private string _displayName = "";

        [XmlIgnore]
        public string DisplayName
        {
            get { return _displayName; }
            set
            {
                SetProperty(ref _displayName, value);
                OnPropertyChanged();
            }
        }

        private string _description = "";

        [XmlIgnore]
        public string Description
        {             
            get { return _description; }
            set
            {
                SetProperty(ref _description, value);
                OnPropertyChanged();
            }
        }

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
            
        private bool _isCompleted = false;

        public bool IsCompleted
        {
            get { return _isCompleted; }
            set
            {
                SetProperty(ref _isCompleted, value);
                OnPropertyChanged();
            }
        }

        public bool Run()
        {
            return true;
        }
    }
}
