using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Base
{
    public partial class RecipeItem : ObservableObject
    {

        [ObservableProperty]
        private bool isExpanded;

        [ObservableProperty]
        private bool isSelected;

        [ObservableProperty]
        private ObservableCollection<RecipeItem>? children;

        [ObservableProperty]
        private string? displayName;

        [ObservableProperty]
        [NotifyPropertyChangedFor("FullPath")]
        private string? groupName;

        [ObservableProperty]
        [NotifyPropertyChangedFor("FullPath")]
        private string? recipeName;

        public string? FullPath =>$"{GroupName}\\{RecipeName}";
    }
}
