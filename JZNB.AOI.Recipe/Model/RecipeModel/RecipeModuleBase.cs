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
                OnPropertyChanged();
                SetProperty(ref _name, value);
            }
        }

        private string _description = "";

        [XmlIgnore]
        public string Description
        {             
            get { return _description; }
            set
            {
                OnPropertyChanged();
                SetProperty(ref _description, value);
            }
        }

        private Type _editViewType = null;

        [XmlIgnore]
        public Type EditViewType
        {
            get { return _editViewType; }
            set
            {
                OnPropertyChanged();
                SetProperty(ref _editViewType, value);
            }
        }

        private Type _editViewModelType = null;

        [XmlIgnore]
        public Type EditViewModelType
        {
            get { return _editViewModelType; }
            set
            {
                OnPropertyChanged();
                SetProperty(ref _editViewModelType, value);
            }
        }
            
        private bool _isCompleted = false;

        public bool IsCompleted
        {
            get { return _isCompleted; }
            set
            {
                OnPropertyChanged();
                SetProperty(ref _isCompleted, value);
            }
        }

        public bool Run()
        {
            return true;
        }
    }
}
