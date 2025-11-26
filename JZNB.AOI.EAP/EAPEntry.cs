
using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using Microsoft.Extensions.Options;
using Secs4Net;
using System.Data;
using System.Formats.Tar;
using System.Reflection;
using ConnectionState = Secs4Net.ConnectionState;

namespace JZNB.AOI.EAP
{
    public class EAPEntry
    {
        public string ModuleName { get; set; } = "EAP";

        private static EAPEntry instance;
        private EAPEntry() { }

        private static object locker = new object();

        public static EAPEntry Instance
        {
            get
            {
                if (instance == null)
                {
                    lock (locker)
                    {
                        if (instance == null)
                        {
                            instance = new EAPEntry();
                        }
                    }
                }
                return instance;

            }
        }

        private SecsGem? secsGem;
        private HsmsConnection? connector;
        private readonly ISecsGemLogger logger = new SecsLogger();

        private CancellationTokenSource CTS = new();
        public async Task StartAsync()
        {
            secsGem?.Dispose();

            if (connector is not null)
            {
                await connector.DisposeAsync();
            }

            var options = Options.Create(new SecsGemOptions
            {
                IsActive = false,
                IpAddress = "127.0.0.1",
                Port = 5000,
                SocketReceiveBufferSize = 65535,
                DeviceId = 1,
                LinkTestInterval = 5000,

            });

            connector = new HsmsConnection(options, logger);
            connector.LinkTestEnabled = true;
            connector.ConnectionChanged += Connector_ConnectionChanged;
            secsGem = new SecsGem(options, connector, logger);
            connector.Start(CTS.Token);
            StartHandleMessageAsync();
        }
        private async Task StartHandleMessageAsync()
        {
            try
            {
                LogService.Instance.Debug($"{MethodBase.GetCurrentMethod()?.Name} start",ModuleName);
                await foreach (var primaryMessage in secsGem!.GetPrimaryMessageAsync(CTS.Token))
                {
                    HandleMessage(primaryMessage);
                }
            }
            catch (OperationCanceledException ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}",ModuleName);
            }
        }


        private async void HandleMessage(PrimaryMessageWrapper wrapper)
        {
            try
            {
                LogService.Instance.Debug($"{MethodBase.GetCurrentMethod()?.Name} start", ModuleName);
                string sf = $"S{wrapper.PrimaryMessage.S}F{wrapper.PrimaryMessage.F}";
                switch (sf)
                {
                    case "S1F1":
                    case "S1F13":
                        await ProcesS1F1_S1F13MessageAsync(wrapper);
                        break;
                }


            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        private async Task ProcesS1F1_S1F13MessageAsync(PrimaryMessageWrapper wrapper)
        {
            try
            {
                var version = Assembly.GetExecutingAssembly().GetName()?.Version?.ToString();
                var S = wrapper.PrimaryMessage.S;
                var F = (byte)(wrapper.PrimaryMessage.F + 1);
                SecsMessage response = new SecsMessage(S, F, false);
                response.SecsItem = Item.L(
                    Item.B(0),
                            Item.L(
                                Item.A("JZNB EAP"),
                                Item.A($"V{version}")
                                )
                            );
                await wrapper.TryReplyAsync(response, CTS.Token);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }

        }
        private void Connector_ConnectionChanged(object? sender, ConnectionState e)
        {
            LogService.Instance.Debug($"{connector!.State.ToString()}",ModuleName);
            WeakReferenceMessenger.Default.Send<object, string>(connector!.State, Commons.TOKEN_UPDATE_HOST);
        }
    }

}
