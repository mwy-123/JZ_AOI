using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Model;
using System.IO;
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
            
        private bool _isCompleted = false;

        public bool IsCompleted
        {
            get { return _isCompleted; }
            set
            {
                SetProperty(ref _isCompleted, value);
            }
        }

        private string _recipeAttachmentPath;
        public string RecipeAttachmentPath
        {
            get { return _recipeAttachmentPath; }
            set
            {
                SetProperty(ref _recipeAttachmentPath, value);
            }
        }
        /*public RecipeModuleBase(string attachmentPath)
        {
            RecipeAttachmentPath = attachmentPath;
        }*/
        public abstract void SaveMarkTempelates(string documentPath);
        public abstract void LoadMarkTempelates(string documentPath);
        public abstract void InitMarks();
        public bool Run()
        {
            return true;
        }
    }
}
