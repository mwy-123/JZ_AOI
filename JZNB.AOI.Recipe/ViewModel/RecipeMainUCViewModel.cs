using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Dm.util;
using JZ.AOI.Common;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Recipe;
using JZNB.AOI.Controls.Views.Recipe;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.Views;
using JZNB.AOI.Service.Dialog;
using JZNB.AOI.Service.VisionService;
using JZNB.AOI.ViewTool.RecipeTool;
using Microsoft.Extensions.DependencyInjection;
using SqlSugar;
using System.Collections.ObjectModel;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;


namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class RecipeMainUCViewModel : ViewModelBase
    {
        [ObservableProperty]
        private ObservableCollection<RecipeModuleTreeItem> _recipeEditTreeItems  = new ObservableCollection<RecipeModuleTreeItem>();

        [ObservableProperty]
        private RecipeModuleTreeItem _recipeEditSelectedItem;

        public SelectRecipeTreeView SelectRecipeTreeView {  get; set; }

        private RecipeDiretoryTreeItem _selectedRecipeTreeNode;

        [ObservableProperty]
        private UserControl _currentRecipeEditView;

        [ObservableProperty]
        private bool _deleteEnable = false;

        [ObservableProperty]
        private string _currentRecipeName = string.Empty;

        [ObservableProperty]
        private bool _saveEnable = false;

        [ObservableProperty]
        private bool _runEnable = false;

        private IDialogService _dialogService = NavService.Services!.GetRequiredService<IDialogService>();
        public RecipeMainUCViewModel()
        {

            Title = "Recipe Main ViewModel";
            Init();
        }
        private void Init()
        {
            //从容器获取选择recipe的TreeView 
            SelectRecipeTreeView = NavService.Services!.GetRequiredService<SelectRecipeTreeView>();
            //注册接收选中节点变化的消息
            WeakReferenceMessenger.Default.Register<RecipeSelectionChangedMessage>(this,(obj, objitem) =>
            {
                CurrentRecipeName = string.Empty;
                CurrentRecipeEditView = null;
                RecipeEditTreeItems.Clear();
                SaveEnable = false;
                RunEnable = false;
                RecipeEditSelectedItem = null;
                _selectedRecipeTreeNode = objitem.Value;
                if(_selectedRecipeTreeNode!=null)
                {
                    DeleteEnable = true;
                    if(_selectedRecipeTreeNode.IsRecipeFile)
                    {
                        if(_selectedRecipeTreeNode.RecipeModel == null)
                        {
                            LogService.Error($"{_selectedRecipeTreeNode.Name} model is null！", "RecipeModel");
                            MessageBox.Show("Failed to load the selected recipe file, please check whether the file is valid!", "Load Recipe Error", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }
                        CurrentRecipeName = _selectedRecipeTreeNode.RecipeModel.RecipeName;
                        //加载recipe编辑界面
                        LoadRecipeEditTree(_selectedRecipeTreeNode.RecipeModel);
                    }
                }
                else
                {
                    DeleteEnable = false;
                }
            });
        }
        private void LoadRecipeEditTree(MeasureRecipe recipe)
        {
            
            RecipeEditTreeItems.Clear(); 
            PropertyInfo[] propertyInfos = recipe.GetType().GetProperties();
            for(int i=0;i< propertyInfos.Length;i++)
            {
                string viewNamespace = "JZNB.AOI.Recipe.Views";
                string viewModelNamespace = "JZNB.AOI.Recipe.ViewModel";
                string directory = "";
                var prop = propertyInfos[i];
                var baseType = prop.PropertyType.BaseType;
                if(baseType == typeof(RecipeModuleBase))
                {
                    var recipeModule= prop.GetValue(recipe) as RecipeModuleBase;
                    if(recipeModule != null)
                    {
                        string moduleName = AppSettingHelper.GetAppSettingByKey(prop.Name);

                        if(moduleName != null)
                        {
                            //已配置项目dll
                            string currentAppPath = AppDomain.CurrentDomain.BaseDirectory;
                            if(!File.Exists(currentAppPath + moduleName+".dll"))
                            {
                                continue;
                            }
                            else
                            {
                                viewNamespace = moduleName + ".Views";
                                viewModelNamespace = moduleName + ".ViewModel";
                                directory = currentAppPath;
                            }
                        }
                        var types = GetRecipeModuleEditViewType(recipeModule.Name, viewNamespace, viewModelNamespace, directory);
                        if(types.Item1 == null || types.Item2 == null)
                        {
                            continue;
                        }
                        RecipeModuleTreeItem treeItem = new RecipeModuleTreeItem((uint)i, recipeModule.Name, recipeModule.DisplayName, recipeModule);
                        treeItem.EditViewType = types.Item1;
                        treeItem.EditViewModelType = types.Item2;
                        RecipeEditTreeItems.Add(treeItem); 
                        treeItem.IsRoot = true;
                        //加载子节点
                        LoadRecipeModuleItems(treeItem, recipeModule);
                    }
                }
            }
        }

        //一般recipe的编辑就分两级节点
        private void LoadRecipeModuleItems(RecipeModuleTreeItem parentItem, RecipeModuleBase recipeModule)
        {
            PropertyInfo[] propertyInfos = recipeModule.GetType().GetProperties();
            for (int i = 0; i < propertyInfos.Length; i++)
            {
                var prop = propertyInfos[i];
                var baseType = prop.PropertyType.BaseType;
                if (baseType == typeof(RecipeModuleBase))
                {
                    var subRecipeModule = prop.GetValue(recipeModule);
                    if (subRecipeModule != null)
                    {
                        RecipeModuleTreeItem treeItem = new RecipeModuleTreeItem((uint)i, prop.Name, subRecipeModule as RecipeModuleBase);
                        parentItem.Children.Add(treeItem);
                        treeItem.SetParent(parentItem);
                    }
                }
            }
        }

        private Tuple<Type, Type> GetRecipeModuleEditViewType(string recipeModuleName,string viewNamespace, string viewModelNamespace, string directoryName)
        {

            var typeDic = ReflectionDicService.TypeDic;
            string viewTypeName = recipeModuleName + "EditView";
            string viewModelTypeName = recipeModuleName + "EditViewModel";
          
            Type viewType = null;
            Type viewModelType = null;
            if(typeDic.ContainsKey(viewTypeName) )
            {
                if(typeDic[viewTypeName].Namespace == viewNamespace)
                {
                    viewType = typeDic[viewTypeName];
                }
                else
                {
                    LogService.Error($"{viewTypeName} namespace is error！", "RecipeModule");
                }

            }
            else
            {
                LogService.Error($"{viewTypeName} type is null！", "RecipeModule");
            }
            if(typeDic.ContainsKey(viewModelTypeName))
            {
                if(typeDic[viewModelTypeName].Namespace == viewModelNamespace)
                {
                    viewModelType = typeDic[viewModelTypeName];
                }
                else
                {
                    LogService.Error($"{viewModelTypeName} namespace is error！", "RecipeModule");
                }
            }
            else
            {
                LogService.Error($"{viewModelTypeName} type is null！", "RecipeModule");
            }
            return new Tuple<Type, Type>(viewType, viewModelType);
        }
        public static List<Type> FindTypesInNamespace(string namespaceName)
        {
            var types = new List<Type>();

            // 获取当前应用程序域中所有已加载的程序集
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();

            foreach (var assembly in assemblies)
            {
                try
                {
                    // 筛选出指定命名空间的类型
                    var namespaceTypes = assembly.GetTypes()
                        .Where(t => t.Namespace == namespaceName);

                    types.AddRange(namespaceTypes);
                }
                catch (ReflectionTypeLoadException ex)
                {
                    // 处理可能加载失败的类型
                    var loadedTypes = ex.Types.Where(t => t != null && t.Namespace == namespaceName);
                    types.AddRange(loadedTypes);
                }
            }

            return types;
        }

        public static List<Type> FindTypesInNamespaceFromDirectory(string directoryPath, string namespaceName)
        {
            var types = new List<Type>();

            if (!Directory.Exists(directoryPath))
                return types;

            // 获取目录下所有dll文件
            var dllFiles = Directory.GetFiles(directoryPath, "*.dll");

            foreach (var dllFile in dllFiles)
            {
                try
                {
                    // 加载程序集
                    var assembly = Assembly.LoadFrom(dllFile);
                    var assemblyTypes = assembly.GetTypes()
                        .Where(t => t.Namespace == namespaceName && t.IsPublic);

                    types.AddRange(assemblyTypes);
                }
                catch (Exception ex) when (
                    ex is BadImageFormatException ||
                    ex is ReflectionTypeLoadException ||
                    ex is FileLoadException)
                {
                    // 忽略无法加载的程序集
                    Console.WriteLine($"无法加载程序集 {dllFile}: {ex.Message}");
                }
            }

            return types;
        }

        /// <summary>
        /// recipe编辑界面选择变化
        /// </summary>
        /// <param name="selectedItem"></param>
        [RelayCommand]
        public void RecipeEditSelectionChanged(RecipeModuleTreeItem selectedItem)
        {
            RecipeEditSelectedItem = selectedItem;
            _runRecipeFunc = null;

            _pauseRecipeFunc = null;
            if (selectedItem == null)
            {
                return;
            }
            RecipeModuleBase recipeModule = selectedItem.RecipeModule;
            Type viewType = selectedItem.EditViewType; 
            var viewModelType = selectedItem.EditViewModelType;
            try
            {
                var editView = NavService.Services!.GetRequiredService(viewType) as UserControl;
                var editViewModel = NavService.Services!.GetRequiredService(viewModelType) as IRecipeEditViewModel;
                _editViewModel = editViewModel;
                if (editView == null || editViewModel == null)
                {
                    LogService.Error("Recipe edit view or viewmodel is null!", "RecipeMoudel");
                    return;
                }
                if (editView.DataContext != editViewModel)
                {
                    editView.DataContext = editViewModel;
                }
                editView.Loaded += editViewModel.LoadedView;
                editView.Unloaded += editViewModel.UnLoadedView;
                CurrentRecipeEditView = editView;
                editViewModel.LoadRecipeData(recipeModule, _selectedRecipeTreeNode.RecipeModel);
                editViewModel.SaveRecipeDataEvent += (recipe) =>
                {
                    //保存recipe数据事件
                    recipe.SaveRecipe();
                };
                SaveEnable = true;
                RunEnable = true;
                _runRecipeFunc = editViewModel.RunTeach;
                _pauseRecipeFunc = editViewModel.CancelTeach;
            }
            catch (Exception ex)
            {
                LogService.Error("编辑界面加载异常，检查编辑界面命名和是否注册容器！", "RecipeMoudel");
                return;
            }
            
           

        }
        Func<bool> _runRecipeFunc = null;

        Func<bool> _pauseRecipeFunc = null;

        private IRecipeEditViewModel _editViewModel;
        [RelayCommand]
        private void SaveRecipeData()
        {
            try
            {
                _editViewModel.SaveRecipeData();
                _selectedRecipeTreeNode.RecipeModel.SaveRecipe();
            }
            catch (Exception ex)
            {
                LogService.Error("RecipeMainUCViewModel SaveRecipeData Error:" + ex.ToString(), "RecipeMoudel");
            }
        }

        [RelayCommand]
        public async Task<bool> RunRecipe()
        {
            bool result = false;
            try
            {
                RecipeEditSelectedItem.RecipeModule.IsCompleted = false;
                RunEnable = false;
                SaveEnable = false;
                await Task.Run(() =>
                {
                    result = _runRecipeFunc();
                    RecipeEditSelectedItem.RecipeModule.IsCompleted = result;
                });
            }
            catch (Exception ex)
            {
                LogService.Error("RecipeMainUCViewModel RunRecipe Error:" + ex.ToString(), "RecipeMoudel");
            }
            RunEnable = true;
            SaveEnable = true;
            return result;
        }

        [RelayCommand]
        public async Task<bool> PuaseRecipe()
        {

            try
            {
                await Task.Run(() =>
                {
                    _pauseRecipeFunc();

                });
            }
            catch (Exception ex)
            {
                LogService.Error("RecipeMainUCViewModel RunRecipe Error:" + ex.ToString(), "RecipeMoudel");
            }
            RunEnable = true;
            SaveEnable = true;
            return true;
        }

        string rootPath = "D:\\AB1Config\\Recipes\\";

        #region select recipe command

        // private RelayCommand? addRecipeCommand;
        // public IRelayCommand AddRecipeCommand => AddRecipeCommand ??= new RelayCommand(new Action(AddRecipe), CanAddRecipe);

        bool CanAddRecipe() => true;
        [RelayCommand(CanExecute =nameof(CanAddRecipe))]
        private void AddRecipe()
        {
            if(_selectedRecipeTreeNode == null)
            {
                _dialogService.ShowCustomDialog<AddRecipeDialog, AddRecipeDialogModel>(rootPath, (buttonResult, parameter) =>
                {
                    //没有选中节点，添加到根目录
                    AddRecipeDialogCallback(buttonResult, parameter);
                });
            }
            else
            {
                _dialogService.ShowCustomDialog<AddRecipeDialog, AddRecipeDialogModel>(_selectedRecipeTreeNode, (buttonResult,parameter) => 
                {
                    //根据节点信息创建目录或者文件
                    AddRecipeDialogCallback(buttonResult, parameter);
                } );
            }
        }
        private void AddRecipeDialogCallback(ButtonResult dialogResult, object param)
        {
            if (dialogResult == ButtonResult.OK )
            {
                //添加节点逻辑
                DialogResultParameter dialogResultParameter = param as DialogResultParameter;
                bool isCreateRecipeFile = (bool)dialogResultParameter.Parameters["IsCreateRecipeFile"];
                if(isCreateRecipeFile)
                {
                    //创建recipe文件
                    string createName = (string)dialogResultParameter.Parameters["CreateName"];
                    if (_selectedRecipeTreeNode == null)
                    {
                        LogService.Error("The parent directory cannot be found when creating the file", "RecipeMoudel");
                        return;
                    }
                    if(!CanCreate(_selectedRecipeTreeNode, createName, true))
                    {
                        //todo弹窗
                        LogService.Error("Existing recipe file cannot be created!", "RecipeMoudel");
                        return;
                    }
                    string s = Path.Combine(_selectedRecipeTreeNode.Path, _selectedRecipeTreeNode.Name);
                    var treeItem = new RecipeDiretoryTreeItem((uint)_selectedRecipeTreeNode.Children.Count, createName+".rcp", Path.Combine( _selectedRecipeTreeNode.Path, _selectedRecipeTreeNode.Name), true);
                    treeItem.SetParent(_selectedRecipeTreeNode);
                    treeItem.RecipeModel = new MeasureRecipe();
                    treeItem.RecipeModel.RecipeName = createName;
                    _selectedRecipeTreeNode.Children.Add(treeItem);
                    //序列化
                    string filePath = Path.Combine(_selectedRecipeTreeNode.Path, _selectedRecipeTreeNode.Name, createName+".rcp");
                    treeItem.RecipeModel.RecipeFullPath = filePath;
                    XmlSerializationHelper.SerializeToXml((MeasureRecipe)treeItem.RecipeModel, filePath);
                    LogService.Info($"{createName}.rcp file has been created.", "RecipeMoudel");
                }
                else
                {
                    //创建recipe文件目录
                    string createName = (string)dialogResultParameter.Parameters["CreateName"];
                    bool isSubdirectory = (bool)dialogResultParameter.Parameters["IsSubdirectory"];
                    if(_selectedRecipeTreeNode == null || _selectedRecipeTreeNode.IsRoot == !isSubdirectory)
                    {
                        var treeVM = SelectRecipeTreeView.DataContext as SelectRecipeTreeViewModel;
                        foreach (var item in treeVM.RecipeDirectoryTreeItems)
                        {
                            if(item.Name == createName)
                            {
                                //todo弹窗
                                LogService.Error("Existing directory cannot be created!", "RecipeMoudel");
                                return;
                            }
                        }
                        string fullPath = Path.Combine(rootPath, createName);
                        Directory.CreateDirectory(fullPath);
                        RecipeDiretoryTreeItem recipeDiretoryTreeItem = new RecipeDiretoryTreeItem((uint)treeVM.RecipeDirectoryTreeItems.Count, createName, rootPath, false);
                        treeVM.RecipeDirectoryTreeItems.Add(recipeDiretoryTreeItem);
                        LogService.Info($"{createName} directory has be created.", "RecipeMoudel");
                    }
                    else
                    {
                        var parentItem = _selectedRecipeTreeNode.Parent as RecipeDiretoryTreeItem;
                        if (_selectedRecipeTreeNode.IsRecipeFile || !isSubdirectory)
                        {
                            if (!CanCreate(parentItem, createName, false))
                            {
                                //todo弹窗
                                LogService.Error("Existing directory cannot be created!", "RecipeMoudel");
                                return;
                            }
                            string fullPath = Path.Combine(parentItem.Path, parentItem.Name, createName);
                            Directory.CreateDirectory(fullPath);
                            RecipeDiretoryTreeItem recipeDiretoryTreeItem = new RecipeDiretoryTreeItem((uint)parentItem.Children.Count, createName, Path.Combine(parentItem.Path, parentItem.Name), false);
                            parentItem.Children.Add(recipeDiretoryTreeItem);
                            recipeDiretoryTreeItem.SetParent(parentItem);
                            LogService.Info($"{createName} directory has been created!", "RecipeMoudel");
                        }
                        else
                        {
                            if (!CanCreate(_selectedRecipeTreeNode, createName, false))
                            {
                                //todo弹窗
                                LogService.Error("Existing directory cannot be created!", "RecipeMoudel");
                                return;
                            }
                            string fullPath = Path.Combine(_selectedRecipeTreeNode.Path, _selectedRecipeTreeNode.Name, createName);
                            Directory.CreateDirectory(fullPath);
                            RecipeDiretoryTreeItem recipeDiretoryTreeItem = new RecipeDiretoryTreeItem((uint)_selectedRecipeTreeNode.Children.Count, createName, Path.Combine(_selectedRecipeTreeNode.Path, _selectedRecipeTreeNode.Name), false);
                            recipeDiretoryTreeItem.SetParent(_selectedRecipeTreeNode);
                            _selectedRecipeTreeNode.Children.Add(recipeDiretoryTreeItem);
                            LogService.Info($"{createName} directory has be created.", "RecipeMoudel");
                        }
                    }
                }
            }
        }

        private static bool CanCreate(RecipeDiretoryTreeItem parentItem,string createName,bool isRecpeFile)
        {
            foreach (var item in parentItem.Children)
            {
                RecipeDiretoryTreeItem child = item as RecipeDiretoryTreeItem;

                if (child.IsRecipeFile != isRecpeFile)
                {
                    continue;
                }
                if (child.Name == createName)
                {
                    return false;
                }
            }
            return true;
        }

        private string _deleteRootPath = "D:\\AB1Config\\";
        [RelayCommand()]
        private void DeleteRecipe()
        {
            var result = MessageBox.Show("Are you sure to delete the selected recipe?", "Delete Recipe", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            var treeVM = SelectRecipeTreeView.DataContext as SelectRecipeTreeViewModel;
            bool isRoot = treeVM.RecipeDirectoryTreeItems.Where(n => n == _selectedRecipeTreeNode).ToList().Count == 1;
            if (result == MessageBoxResult.Yes)
            {
                RecipeDiretoryTreeItem parentItem = _selectedRecipeTreeNode.Parent as RecipeDiretoryTreeItem;
                if(parentItem == null && !isRoot)
                {
                    LogService.Error("The parent directory cannot be found when deleting the node!", "RecipeMoudel");
                    return;
                }
                if (isRoot)
                {
                    string fullPath = Path.Combine(_selectedRecipeTreeNode.Path, _selectedRecipeTreeNode.Name);
                    DirectoryInfo dirInfo = new DirectoryInfo(fullPath);
                    string deletePath = Path.Combine(_deleteRootPath, "DeletedRecipes", $"{_selectedRecipeTreeNode.Name}_{DateTime.Now.ToString("yyyyMMddHHmmss")}");
                    dirInfo.MoveTo(deletePath);
                    treeVM.RecipeDirectoryTreeItems.Remove(_selectedRecipeTreeNode);
                    LogService.Info($"Diretory {_selectedRecipeTreeNode.Name} has been remove","RecipeModule");
                }
                else
                {
                    if(_selectedRecipeTreeNode.IsRecipeFile)
                    {
                        //删除文件
                        string fullPath = Path.Combine(_selectedRecipeTreeNode.Path, _selectedRecipeTreeNode.Name);
                        FileInfo fileInfo = new FileInfo(fullPath);
                        string deletePath = Path.Combine(_deleteRootPath, "DeletedRecipes", $"{_selectedRecipeTreeNode.Name}_{DateTime.Now.ToString("yyyyMMddHHmmss")}");
                        if(File.Exists(deletePath))
                        {
                            fileInfo.MoveTo(deletePath);
                        }

                        LogService.Info($"Recipe {_selectedRecipeTreeNode.Name} has been remove", "RecipeModule");
                    }
                    else
                    {
                        //删除目录
                        string fullPath = Path.Combine(parentItem.Path, _selectedRecipeTreeNode.Name);
                        DirectoryInfo dirInfo = new DirectoryInfo(fullPath);
                        string deletePath = Path.Combine(_deleteRootPath, "DeletedRecipes", $"{_selectedRecipeTreeNode.Name}_{DateTime.Now.ToString("yyyyMMddHHmmss")}");
                        dirInfo.MoveTo(deletePath);
                        LogService.Info($"Diretory {_selectedRecipeTreeNode.Name} has been remove", "RecipeModule");
                    }
                    parentItem.Children.Remove(_selectedRecipeTreeNode);
                   
                }
            }
        }
        [RelayCommand()]
        private void EditRecipe()
        {

        }

        [RelayCommand()]
        private void CopyRecipe()
        {

        }
        #endregion




    }
}
