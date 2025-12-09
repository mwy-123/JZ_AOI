using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZ.AOI.Common;
using JZNB.AOI.Common;
using JZNB.AOI.Model;
using JZNB.AOI.Recipe.Model;
using JZNB.AOI.Recipe.Model.RecipeModel;
using JZNB.AOI.Service;

using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using static JZNB.AOI.Service.Motion.IMotionService;

namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class DieShiftEditViewModel : ViewModelBase, IRecipeEditViewModel
    {
        private DieShift _dieShift;
        private MeasureRecipe _currentRecipe;
        public event Action<MeasureRecipe> SaveRecipeDataEvent;


        [ObservableProperty]
        private ObservableCollection<Position> _dieMarks = new ObservableCollection<Position>();
        [ObservableProperty]
        private ObservableCollection<Position> _benchmarks = new ObservableCollection<Position>();

        [ObservableProperty]
        private Position _selectedBenchmark;

        [ObservableProperty]
        private Position _selectedDieMark;

        [ObservableProperty]
        private string _cameraKey;

       // private MotionService _motionService;
        public DieShiftEditViewModel()
        {
            Title = "Die shift edit";
        }


        [RelayCommand]
        private void AddBenchmark()
        {

        }

        [RelayCommand]
        private void MoveBenchmark()
        {

        }

        [RelayCommand]
        private void DeleteBenchmark()
        {
            if (SelectedBenchmark != null && Benchmarks.Any(item => item == SelectedBenchmark))
            {
                Benchmarks.Remove(SelectedBenchmark);
            }
        }


        //添加Mark点必须要先创建模板才能添加
        [RelayCommand]
        private void AddDieMark()
        {
            MarkPosition mark = new MarkPosition();
            //记录相机坐标系，位置
            mark.CameraKey = CameraKey;
            /*mark.X = _motionService.GetPosition(EnumAxis.X);
            mark.Y = _motionService.GetPosition(EnumAxis.Y);
            mark.Z = _motionService.GetPosition(EnumAxis.Z);
            mark.Theta = _motionService.GetPosition(EnumAxis.T);*/

        }

        //创建模板
        private void CreatePattern()
        {
            
        }


        [RelayCommand]
        private void MoveDieMark()
        {
            //
        }

        [RelayCommand]
        private void DeleteDieMark()
        {
            if(SelectedDieMark != null && DieMarks.Any(item => item == SelectedDieMark))
            {
                DieMarks.Remove(SelectedDieMark);
            }
        }
        
            

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            _dieShift = recipeModule as DieShift;
            if (_dieShift == null || recipe == null)
                return;

            if (recipe.DieShift == _dieShift)
            {
                _currentRecipe = recipe;
            }
            else
            {
                LogService.Error("DieShiftViewModel LoadRecipeData Error: wafer info dose not match recipe");
                return;
            }
        }

        public bool RunTeach()
        {
            return true;
        }

        public bool SaveRecipeData()
        {
            _dieShift.DieMark = _dieMarks.ToList();
            _dieShift.DieMark = _dieMarks.ToList();
            

            return true;

        }

        public void UnLoadedView(object sender, RoutedEventArgs e)
        {
     
        }
    }
}
