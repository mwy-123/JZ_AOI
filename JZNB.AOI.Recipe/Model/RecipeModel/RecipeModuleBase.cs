using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Model;
using System.IO;
using System.Xml.Serialization;

namespace JZNB.AOI.Recipe.Model
{
    public abstract class RecipeModuleBase: ObservableObject
    {
        private string _name = "";

        /// <summary>
        /// 名称
        /// </summary>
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

        /// <summary>
        /// 显示名称
        /// </summary>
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

        /// <summary>
        /// 描述信息
        /// </summary>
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
            
        private bool _isCompleted = false;

        /// <summary>
        /// 是否已经完成
        /// </summary>
        public bool IsCompleted
        {
            get { return _isCompleted; }
            set
            {
                SetProperty(ref _isCompleted, value);
            }
        }

        public abstract void SaveMarkTempelates(string documentPath);
        public abstract void LoadMarkTempelates(string documentPath);
        public abstract void InitMarks();
        public bool Run()
        {
            return true;
        }
    }
}
