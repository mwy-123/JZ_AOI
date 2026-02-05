using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.EFEM;
using JZNB.AOI.Service.EFEM;
using JZNB.AOI.Service.Motion;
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
            LoadCommand.NotifyCanExecuteChanged();
            UnloadCommand.NotifyCanExecuteChanged();
            GetCarrierIDCommand.NotifyCanExecuteChanged();
            GetMappingCommand.NotifyCanExecuteChanged();
            AlignCommand.NotifyCanExecuteChanged();
            SetBuzzerCommand.NotifyCanExecuteChanged();
            SetLedCommand.NotifyCanExecuteChanged();
            SetModeCommand.NotifyCanExecuteChanged();
            TrackStateCommand.NotifyCanExecuteChanged();
            ClearErrorCommand.NotifyCanExecuteChanged();
            GetModeCommand.NotifyCanExecuteChanged();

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
        /// 寻边角度
        /// </summary>
        [ObservableProperty]
        private double alignAngle;

        /// <summary>
        /// 选择的工位
        /// </summary>
        [ObservableProperty]
        private string selectedPosition = ePickPlacePostion.LP1.ToString();

        /// <summary>
        /// 选择的模式
        /// </summary>
        [ObservableProperty]
        private string selectedMode = eEFEMMode.AUTO.ToString();

        /// <summary>
        /// 所有模式
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<string>? modes;

        /// <summary>
        /// 所有ARM
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<string>? aRMs;

        /// <summary>
        /// 选择的ARM
        /// </summary>
        [ObservableProperty]
        private string _SelectedARM = eARM.ARM1.ToString();


        /// <summary>
        /// 所有的LoadPort
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<string>? loadPorts;

        /// <summary>
        /// 选择的LoadPort
        /// </summary>
        [ObservableProperty]
        private string selectedLoadPort = eLoadPort.LP1.ToString();


        /// <summary>
        /// 所有的Slot
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<string>? slots;

        /// <summary>
        /// 选择的Slot
        /// </summary>
        [ObservableProperty]
        private string selectedSlot = "1";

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
                efem.HomeAll();
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });

        }



        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Align()
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                efem.Align(AlignAngle);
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
                switch (postion)
                {
                    case ePickPlacePostion.LP1:
                        efem.PickFromLoadPort(arm, eLoadPort.LP1, SelectedSlot!);
                        break;
                    case ePickPlacePostion.LP2:
                        efem.PickFromLoadPort(arm, eLoadPort.LP2, SelectedSlot!);
                        break;
                    case ePickPlacePostion.ALIGNER:
                        efem.PickFromAligner(arm);
                        break;
                    case ePickPlacePostion.STAGE:
                        if (GlobalData.CommonConfig.ACSEnable)
                        {
                            if (GlobalData.StageLoadPosition == null)
                            {
                                break;
                            }
                            if (!motion.AxesAbsMove2D(GlobalData.StageLoadPosition!))
                            {
                                break;
                            }

                            if (!motion.AxisR!.MoveAbsolute(GlobalData.StageLoadPosition!.Theta))
                            {
                                break;
                            }

                            if (!motion.IoControl!.SetDetachWafer_12Inch())
                            {
                                break;
                            }

                            if (!motion.IoControl!.SetPinCylinderUp(true))
                            {
                                break;
                            }

                            if (!motion.IoControl.SetLLDoorOpen(true))
                            {
                                break;
                            }
                        }
                        efem.PickFromStage(arm);
                        break;
                    default:
                        break;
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
                switch (postion)
                {
                    case ePickPlacePostion.LP1:
                        efem.PlaceToLoadPort(arm, eLoadPort.LP1, SelectedSlot!);
                        break;
                    case ePickPlacePostion.LP2:
                        efem.PlaceToLoadPort(arm, eLoadPort.LP2, SelectedSlot!);
                        break;
                    case ePickPlacePostion.ALIGNER:
                        efem.PlaceToAligner(arm);
                        break;
                    case ePickPlacePostion.STAGE:
                        if (GlobalData.CommonConfig.ACSEnable)
                        {
                            if (GlobalData.StageLoadPosition == null)
                            {
                                break;
                            }

                            if (!motion.AxesAbsMove2D(GlobalData.StageLoadPosition!))
                            {
                                break;
                            }

                            if (!motion.AxisR!.MoveAbsolute(GlobalData.StageLoadPosition!.Theta))
                            {
                                break;
                            }

                            if (!motion.IoControl!.SetPinCylinderUp(true))
                            {
                                break;
                            }
                            if (!motion.IoControl.SetLLDoorOpen(true))
                            {
                                break;
                            }

                        }

                        efem.PlaceToStage(arm);

                        if (GlobalData.CommonConfig.ACSEnable)
                        {
                            if (!motion.IoControl!.SetTopPinVacuoAttach(true))
                            {
                                break;
                            }

                            if (!motion.IoControl!.SetPinCylinderUp(false))
                            {
                                break;
                            }


                            if (!motion.IoControl.SetTopPinVacuoAttach(false))
                            {
                                break;
                            }

                            if (!motion.IoControl!.SetAttachWafer_12Inch())
                            {
                                break;
                            }
                        }
                        break;
                    default:
                        break;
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
                efem.TrackState(out _, out _, out _);
            }).ContinueWith(t =>
                {
                    Commons.IsBusy = false;
                });
        }


        /// <summary>
        /// ClearErrorCommand执行逻辑
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void ClearError()
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                efem.ClearError();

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
                efem!.GetCarrierID(lp, out _);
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
                efem!.GetMapping(lp, out _);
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
                efem!.Lock(lp);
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
                efem!.Unlock(lp);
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
                efem!.Dock(lp);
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
                efem!.Undock(lp);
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
                efem!.OpenLoadPort(lp);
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
                efem!.CloseLoadPort(lp);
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
                    return;
                }
                if (!efem!.Dock(lp))
                {
                    return;
                }
                if (!efem!.OpenLoadPort(lp))
                {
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
                    return;
                }
                if (!efem!.Undock(lp))
                {
                    return;
                }
                if (!efem!.Unlock(lp))
                {
                    return;
                }
                str = Utils.TryFindResource("UnloadSucceedStr", "Unload Succeed");
                LogService.Info(str, ModuleName);
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });
        }


        /// <summary>
        /// SetModeCommand
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void SetMode()
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                var lp = (eLoadPort)Enum.Parse(typeof(eLoadPort), SelectedLoadPort!);
                var mode = (eEFEMMode)Enum.Parse(typeof(eEFEMMode), SelectedMode!);
                efem!.SetMode(lp, mode);

            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });
        }

        /// <summary>
        /// SetModeCommand
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void GetMode()
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                var lp = (eLoadPort)Enum.Parse(typeof(eLoadPort), SelectedLoadPort!);
                efem!.GetMode(lp, out _);

            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });
        }


        BaseEFEMService efem;
        IMotionService motion;
        public EFEMControlViewModel(BaseEFEMService efem, IMotionService motion)
        {
            this.motion = motion;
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

            list = Enum.GetNames(typeof(eEFEMMode));
            Modes = new ObservableCollection<string>(list);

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
