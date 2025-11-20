using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Recipe.Model;
using JZNB.AOI.Service.Dialog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using JZNB.AOI.Logging;

namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class AddRecipeDialogModel: DialogViewModelBase
    {
        [ObservableProperty]
        private bool _createRecipeFileEnable = true;

        [ObservableProperty]
        private bool _reateRecipeDirectoryEnable = true;

        [ObservableProperty]
        private string _tipsText = "";

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CreateRecipeFileVisible))]
        private bool _isCreateRecipeFile = true;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CreateRecipeDirectoryVisible))]
        private bool _isCreateRecipeDirectory = false;

        [ObservableProperty]
        private bool _isSubdirectory = false;

        [ObservableProperty]
        private bool _isCurrentDirectory = true;

        [ObservableProperty]
        private bool _subdirectoryEnable = true;


        public DialogResultParameter DialogResultParameter { get; set; } = new DialogResultParameter();

        public Visibility CreateRecipeFileVisible => IsCreateRecipeFile ? Visibility.Visible : Visibility.Hidden;

        public Visibility CreateRecipeDirectoryVisible => _isCreateRecipeDirectory ? Visibility.Visible : Visibility.Hidden;

        [ObservableProperty]
        private string _recipeName = "";
        [ObservableProperty]
        private string _directoryName = "";



        public AddRecipeDialogModel()
        {
            Title = "Create recipe dialog";
        }

        public override void OnDialogOpened(object parameter)
        {
            if(parameter.GetType() == typeof(string))
            {
                _tipsText = "Tips: Recipe cannot be created in the base directory";
                _createRecipeFileEnable = false;
                _isCreateRecipeFile = false;
                _isCreateRecipeDirectory = true;
                _subdirectoryEnable = false;

            }
            else if(parameter.GetType() == typeof(RecipeDiretoryTreeItem))
            {
                RecipeDiretoryTreeItem item = parameter as RecipeDiretoryTreeItem;
                if(item.IsRecipeFile)
                {
                    var parent = item.Parent as RecipeDiretoryTreeItem;
                    _subdirectoryEnable = false;
                }
            }
            else
            {
                LogService.Error("AddRecipeDialogModel OnDialogOpen parameter type error","RecipeMoudel");
                CloseDialog();
            }
        }
        public override void OnDialogClosing(ButtonResult buttonResult)
        {
            DialogResultParameter.Parameters.Clear();
            string createName = "";
            if (_isCreateRecipeDirectory)
            {
                createName = DirectoryName;
                DialogResultParameter.Parameters.Add("IsCreateRecipeFile", _isCreateRecipeFile);
                DialogResultParameter.Parameters.Add("CreateName", createName);
                DialogResultParameter.Parameters.Add("IsSubdirectory", IsSubdirectory);
            }
            else
            {
                createName = RecipeName;
                DialogResultParameter.Parameters.Add("IsCreateRecipeFile", _isCreateRecipeFile);
                DialogResultParameter.Parameters.Add("CreateName", createName);
            }
        }
        public override void OnDialogClosed(ButtonResult buttonResult)
        {
            //dispose resources if needed
        }

        public void CloseDialog(ButtonResult dialogResulst = ButtonResult.None)
        {
            base.CloseDialog(dialogResulst);
        }
    }

 

}
