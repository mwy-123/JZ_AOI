using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.EFEM;
using JZNB.AOI.Service.EFEM;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace JZNB.AOI.Controls.ViewModels.EFEM
{
    public partial class EFEMControlViewModel : ViewModelBase
    {
        public string ModuleName { get; set; } = "EFEM";


        protected override void NotifyCanExecute()
        {
            ConnectCommand.NotifyCanExecuteChanged();
            InitCommand.NotifyCanExecuteChanged();
            PickCommand.NotifyCanExecuteChanged();
            PlaceCommand.NotifyCanExecuteChanged();
            LockCommand.NotifyCanExecuteChanged();
            UnlockCommand.NotifyCanExecuteChanged();
            DockCommand.NotifyCanExecuteChanged();
            UndockCommand.NotifyCanExecuteChanged();
            OpenLoadPortCommand.NotifyCanExecuteChanged();
            CloseLoadPortCommand.NotifyCanExecuteChanged();
        }
        private bool CanExecute()
        {
            return !Commons.IsBusy && !Commons.EAPRemote && efem.IsConnected;
        }

        private bool CanConnectExecute()
        {
            return true;
        }

        /// <summary>
        /// EFEM所有工位
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<string>? positions;


        /// <summary>
        /// 所有的Led
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<string>? leds;

        /// <summary>
        /// 所有的Led状态
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<string>? ledStates;

        /// <summary>
        /// 选择的Led
        /// </summary>
        [ObservableProperty]
        private int selectedLedIndex;

        /// <summary>
        /// 选择的Led状态
        /// </summary>
        [ObservableProperty]
        private int selectedLedStateIndex;

        /// <summary>
        /// 选择的工位
        /// </summary>
        [ObservableProperty]
        private string? selectedPosition;

        /// <summary>
        /// 所有ARM
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<string>? aRMs;

        /// <summary>
        /// 选择的ARM
        /// </summary>
        [ObservableProperty]
        private string? _SelectedARM;


        /// <summary>
        /// 所有的LoadPort
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<string>? loadPorts;

        /// <summary>
        /// 选择的LoadPort
        /// </summary>
        [ObservableProperty]
        private string? selectedLoadPort;


        /// <summary>
        /// 所有的Slot
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<string>? slots;

        /// <summary>
        /// 选择的Slot
        /// </summary>
        [ObservableProperty]
        private string? selectedSlot;

        /// <summary>
        /// 显示IO状态
        /// </summary>
        public EFEMIOState IOState { get => EFEMDevice.EFEMIOState; }

        [RelayCommand(CanExecute = nameof(CanConnectExecute))]
        private void Connect()
        {
            if (!efem.IsConnected)
            {
                efem.Connect(GlobalData.EFEM.IP, GlobalData.EFEM.Port);
                if (!efem.IsConnected)
                {
                    var str = Utils.TryFindResource("ConnectFailedStr", "Connect Failed");
                    LogService.Error(str, ModuleName);
                }
                else
                {
                    var str = Utils.TryFindResource("ConnectSucceedStr", "Connect Succeed");
                    LogService.Info(str, ModuleName);
                }
            }
            NotifyCanExecute();

        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Init()
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                if (!efem.HomeAll())
                {
                    var str = Utils.TryFindResource("InitFailedStr", "Init Failed");
                    LogService.Error(str, ModuleName);
                }
                else
                {
                    var str = Utils.TryFindResource("InitSucceedStr", "Init Succeed");
                    LogService.Info(str, ModuleName);
                }
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });

        }


        /// <summary>
        /// PickCommand执行逻辑
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Pick()
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                ePickPlacePostion postion = (ePickPlacePostion)Enum.Parse(typeof(ePickPlacePostion), SelectedPosition!);
                eARM arm = (eARM)Enum.Parse(typeof(eARM), SelectedARM!);
                bool result = true;
                switch (postion)
                {
                    case ePickPlacePostion.LP1:
                        result = efem.PickFromLoadPort(arm, eLoadPort.LP1, SelectedSlot!);
                        break;
                    case ePickPlacePostion.LP2:
                        result = efem.PickFromLoadPort(arm, eLoadPort.LP2, SelectedSlot!);
                        break;
                    case ePickPlacePostion.ALIGNER:
                        result = efem.PickFromAligner(arm);
                        break;
                    case ePickPlacePostion.STAGE:
                        result = efem.PickFromStage(arm);
                        break;
                    default:
                        break;
                }
                if (!result)
                {
                    var str = Utils.TryFindResource("PickFailedStr", "Pick Failed");
                    LogService.Error(str, ModuleName);
                }
                else
                {
                    var str = Utils.TryFindResource("PickSucceedStr", "Pick Succeed");
                    LogService.Info(str, ModuleName);
                }
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });

        }


        /// <summary>
        /// PlaceCommand执行逻辑
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Place()
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                ePickPlacePostion postion = (ePickPlacePostion)Enum.Parse(typeof(ePickPlacePostion), SelectedPosition!);
                eARM arm = (eARM)Enum.Parse(typeof(eARM), SelectedARM!);
                bool result = true;
                switch (postion)
                {
                    case ePickPlacePostion.LP1:
                        result = efem.PlaceToLoadPort(arm, eLoadPort.LP1, SelectedSlot!);
                        break;
                    case ePickPlacePostion.LP2:
                        result = efem.PlaceToLoadPort(arm, eLoadPort.LP2, SelectedSlot!);
                        break;
                    case ePickPlacePostion.ALIGNER:
                        result = efem.PlaceToAligner(arm);
                        break;
                    case ePickPlacePostion.STAGE:
                        result = efem.PlaceToStage(arm);
                        break;
                    default:
                        break;
                }
                if (!result)
                {
                    var str = Utils.TryFindResource("PlaceFailedStr", "Place Failed");
                    LogService.Error(str, ModuleName);
                }
                else
                {
                    var str = Utils.TryFindResource("PlaceSucceedStr", "Place Succeed");
                    LogService.Info(str, ModuleName);
                }
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });
        }


        /// <summary>
        /// SetLedCommand执行逻辑
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void SetLed()
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;

                var towerLed = (eTowerLed)SelectedLedIndex;
                var ledState = (eLedState)SelectedLedStateIndex;

                efem!.SetTowerLed(towerLed, ledState);

                var str = Utils.TryFindResource("SetLedSucceedStr", "Set Led Succeed");
                LogService.Info(str, ModuleName);

            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });
        }


        /// <summary>
        /// SetBuzzeerCommand执行逻辑
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void SetBuzzer(object obj)
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;

                eBuzzerState state = Enum.Parse<eBuzzerState>(obj.ToString()!);
                efem!.SetBuzzer(state);
                var str = Utils.TryFindResource("SetBuzzerSucceedStr", "Set BuzzerSucceed");
                LogService.Info(str, ModuleName);

            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });
        }

        /// <summary>
        /// TrackStateCommand执行逻辑
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void TrackState()
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;

                if (!efem.TrackState(out _, out _, out _))
                {
                    var str = Utils.TryFindResource("TrackStateFailedStr", "Track State Failed");
                    LogService.Error(str, ModuleName);                    
                }
                else
                {
                    var str = Utils.TryFindResource("TrackStateSucceedStr", "Track State Succeed");
                    LogService.Info(str, ModuleName);
                }

               

            }).ContinueWith(t =>
                {
                    Commons.IsBusy = false;
                });
        }

        /// <summary>
        /// GetCarrierIDCommand执行逻辑
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void GetCarrierID()
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                var lp = (eLoadPort)Enum.Parse(typeof(eLoadPort), SelectedLoadPort!);
                if (!efem!.GetCarrierID(lp, out _))
                {
                    var str = Utils.TryFindResource("GetCarrierIDFailedStr", "Get Carrier ID Failed");
                    LogService.Error(str, ModuleName);                    
                }
                else
                {
                    var str = Utils.TryFindResource("GetCarrierIDSucceedStr", "Get Carrier ID Succeed");
                    LogService.Info(str, ModuleName);
                }
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });
        }


        /// <summary>
        /// GetMappingCommand执行逻辑
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void GetMapping()
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                var lp = (eLoadPort)Enum.Parse(typeof(eLoadPort), SelectedLoadPort!);
                if (!efem!.GetMapping(lp, out _))
                {
                    var str = Utils.TryFindResource("GetMappingFailedStr", "Get Mapping Failed");
                    LogService.Error(str, ModuleName);                   
                }
                else
                {
                    var str = Utils.TryFindResource("GetMappingSucceedStr", "Get Mapping Succeed");
                    LogService.Info(str, ModuleName);
                }
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });
        }



        /// <summary>
        /// LockCommand执行逻辑
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Lock()
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                var lp = (eLoadPort)Enum.Parse(typeof(eLoadPort), SelectedLoadPort!);
                if (!efem!.Lock(lp))
                {
                    var str = Utils.TryFindResource("LockFailedStr", "Lock Failed");
                    LogService.Error(str, ModuleName);
                }
                else
                {
                    var str = Utils.TryFindResource("LockSucceedStr", "Lock Succeed");
                    LogService.Info(str, ModuleName);
                }
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });
        }

        /// <summary>
        /// UnlockCommand执行逻辑
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Unlock()
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                var lp = (eLoadPort)Enum.Parse(typeof(eLoadPort), SelectedLoadPort!);
                if (!efem!.Unlock(lp))
                {
                    var str = Utils.TryFindResource("UnlockFailedStr", "Unlock Failed");
                    LogService.Error(str, ModuleName);
                }
                else
                {
                    var str = Utils.TryFindResource("UnlockSucceedStr", "Unlock Succeed");
                    LogService.Info(str, ModuleName);
                }
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });
        }

        /// <summary>
        /// DockCommand执行逻辑
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Dock()
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                var lp = (eLoadPort)Enum.Parse(typeof(eLoadPort), SelectedLoadPort!);
                if (!efem!.Dock(lp))
                {
                    var str = Utils.TryFindResource("DockFailedStr", "Dock Failed");
                    LogService.Error(str, ModuleName);
                }
                else
                {
                    var str = Utils.TryFindResource("DockSucceedStr", "Dock Succeed");
                    LogService.Info(str, ModuleName);
                }
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });
        }

        /// <summary>
        /// UndockCommand执行逻辑
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Undock()
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                var lp = (eLoadPort)Enum.Parse(typeof(eLoadPort), SelectedLoadPort!);
                if (!efem!.Undock(lp))
                {
                    var str = Utils.TryFindResource("UndockFailedStr", "Undock Failed");
                    LogService.Error(str, ModuleName);
                }
                else
                {
                    var str = Utils.TryFindResource("UndockSucceedStr", "Undock Succeed");
                    LogService.Info(str, ModuleName);
                }
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });
        }

        /// <summary>
        /// OpenLoadPortCommand执行逻辑
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void OpenLoadPort()
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                var lp = (eLoadPort)Enum.Parse(typeof(eLoadPort), SelectedLoadPort!);
                if (!efem!.OpenLoadPort(lp))
                {
                    var str = Utils.TryFindResource("OpenFailedStr", "Open Failed");
                    LogService.Error(str, ModuleName);
                }
                else
                {
                    var str = Utils.TryFindResource("OpenSucceedStr", "Open Succeed");
                    LogService.Info(str, ModuleName);
                }
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });
        }

        /// <summary>
        /// CloseLoadPortCommand执行逻辑
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void CloseLoadPort()
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                var lp = (eLoadPort)Enum.Parse(typeof(eLoadPort), SelectedLoadPort!);
                if (!efem!.CloseLoadPort(lp))
                {
                    var str = Utils.TryFindResource("CloseFailedStr", "Close Failed");
                    LogService.Error(str, ModuleName);
                }
                else
                {
                    var str = Utils.TryFindResource("CloseSucceedStr", "Close Succeed");
                    LogService.Info(str, ModuleName);
                }
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });
        }

        /// <summary>
        /// LoadCommand
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Load()
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                var str = "";
                var lp = (eLoadPort)Enum.Parse(typeof(eLoadPort), SelectedLoadPort!);
                if (!efem!.Unlock(lp))
                {
                    str = Utils.TryFindResource("UnlockFailedStr", "Unlock Failed");
                    LogService.Error(str, ModuleName);
                    return;
                }
                if (!efem!.Dock(lp))
                {
                    str = Utils.TryFindResource("DockFailedStr", "Dock Failed");
                    LogService.Error(str, ModuleName);
                    return;
                }
                if (!efem!.OpenLoadPort(lp))
                {
                    str = Utils.TryFindResource("OpenFailedStr", "Open Failed");
                    LogService.Error(str, ModuleName);
                    return;
                }
                str = Utils.TryFindResource("LoadSucceedStr", "Load Succeed");
                LogService.Info(str, ModuleName);
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });
        }

        /// <summary>
        /// UnloadCommand
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Unload()
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                var str = "";
                var lp = (eLoadPort)Enum.Parse(typeof(eLoadPort), SelectedLoadPort!);
                if (!efem!.CloseLoadPort(lp))
                {
                    str = Utils.TryFindResource("CloseFailedStr", "Close Failed");
                    LogService.Error(str, ModuleName);
                    return;
                }
                if (!efem!.Undock(lp))
                {
                    str = Utils.TryFindResource("UndockFailedStr", "Undock Failed");
                    LogService.Error(str, ModuleName);
                    return;
                }
                if (!efem!.Unlock(lp))
                {
                    str = Utils.TryFindResource("UnlockFailedStr", "Unlock Failed");
                    LogService.Error(str, ModuleName);
                    return;
                }
                str = Utils.TryFindResource("UnloadSucceedStr", "Unload Succeed");
                LogService.Info(str, ModuleName);
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });
        }

        BaseEFEMService efem;
        public EFEMControlViewModel(BaseEFEMService efem)
        {
            this.efem = efem;
            efem.ConnectionChangedAction = HandleConnectionChanged;
            var list = Enum.GetNames(typeof(ePickPlacePostion));
            Positions = new ObservableCollection<string>(list);

            var arms = Enum.GetNames(typeof(eARM));
            ARMs = new ObservableCollection<string>(arms);

            var lps = Enum.GetNames(typeof(eLoadPort));
            LoadPorts = new ObservableCollection<string>(lps);

            Slots = new ObservableCollection<string>();
            for (int i = 1; i <= 25; i++)
            {
                Slots.Add(i.ToString());
            }

            Leds = new ObservableCollection<string>();
            var str = Utils.TryFindResource("RedLedStr", "RED");
            Leds.Add(str);
            str = Utils.TryFindResource("GreenLedStr", "GREEN");
            Leds.Add(str);
            str = Utils.TryFindResource("BlueLedStr", "BLUE");
            Leds.Add(str);
            str = Utils.TryFindResource("YellowLedStr", "YELLOW");
            Leds.Add(str);


            LedStates = new ObservableCollection<string>();
            str = Utils.TryFindResource("LedOnStr", "ON");
            LedStates.Add(str);
            str = Utils.TryFindResource("LedOffStr", "OFF");
            LedStates.Add(str);
            str = Utils.TryFindResource("LedBlinkStr", "BLINK");
            LedStates.Add(str);

        }

        private void HandleConnectionChanged()
        {
            Utils.InvokeOnUIThread(() =>
            {
                NotifyCanExecute();
            });

        }
    }
}
