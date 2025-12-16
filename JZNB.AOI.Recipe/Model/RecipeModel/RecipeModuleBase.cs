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

        private Dictionary<string, MarkPosition> _marks = new Dictionary<string, MarkPosition>();
        public Dictionary<string, MarkPosition> Marks
        {
            get => _marks;
            set => SetProperty(ref _marks, value);
        }
        public MarkPosition GetMarkByKey(string key)
        {
            key = Name + "_" + key;
            if (_marks.ContainsKey(key))
            {
                return _marks[key];
            }
            return null;
        }

        public void SaveMarkTempelates(string documentPath)
        {
           foreach(var mark in Marks)
           {
               string fileName = mark.Key+ ".bmp";
               mark.Value.SaveTemplate(Path.Combine(documentPath, fileName));
           }
        }
        public void LoadMarkTempelates(string documentPath)
        {
            foreach (var mark in Marks)
            {
                string fileName = mark.Key + ".bmp";
                string filePath = Path.Combine(documentPath, fileName);
                try 
                {
                    mark.Value.Template = MarkPosition.LoadJZMatFromFile(filePath);
                    mark.Value.TemplatePath = filePath;
                }
                catch (Exception)
                {
                    Logging.LogService.Instance.Error("加载模板失败：" + filePath,"LoadRecipe");
                    continue;
                }
            }
        }
        public void AddMark(string key, MarkPosition mark)
        {
            key = Name+ "_" + key;
            if (!_marks.ContainsKey(key))
            {
                _marks.Add(key, mark);
            }
        }
        public abstract void InitMarks();
        public bool Run()
        {
            return true;
        }
    }
}
