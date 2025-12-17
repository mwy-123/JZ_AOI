using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.Light;
using JZNB.AOI.Globals.Turret;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.Light;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.DbService;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Printing;
using System.Runtime.Intrinsics.Arm;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Media3D;

namespace JZNB.AOI.Service.Turret
{
    public class MFTurretService : ITurretService
    {
        /// <summary>
        /// 所有已注册的转塔（线程安全）
        /// </summary>
        private readonly ConcurrentDictionary<CameraType, MFTurret> _turrets = new();

        private const string MODULE_NAME = " MFTurretService";
        private const int COMMAND_INTERVAL_MS = 100;

        public MFTurretService()
        {
            var config = BaseDBService<TurretConfig>.Instance?.Context
                   .Queryable<TurretConfig>()
                   .ToList();

            foreach (var con in config)
            {
                try
                {
                    if (con != null)
                    {
                        var listLens = BaseDBService<LensConfig>.Instance?.Context
                            .Queryable<LensConfig>()
                            .Where(l => l.TurretId == con.TurretId)
                            .Includes( s => s.PixelSizeCaliResult)
                            .ToList();
                        con.LensList.AddRange(listLens);
                        MFTurret lightTable = new MFTurret(con);
                        var Type = lightTable.TurretConfig!.CameraType;

                        if (Type == CameraType.RedLightCamera && GlobalData.CommonConfig.RedSwitcherEnable)
                        {
                            Task.Run(() => lightTable.Connect());
                        }

                        if (Type == CameraType.WhiteLightCamera && GlobalData.CommonConfig.WhiteSwitcherEnable)
                        {
                            Task.Run(() => lightTable.Connect());
                        }

                        _turrets.TryAdd(Type, lightTable);
                    }
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"关联镜头失败");
                }
            }
        }
        /// <summary>
        /// 获取指定类型的转塔对象
        /// </summary>
        public MFTurret? GetTurret(CameraType cameraType)
        {
            _turrets.TryGetValue(cameraType, out var mfTurret);
            return mfTurret;
        }
        /// <summary>
        /// 获取所有转塔对象
        /// </summary>
        public List<MFTurret> GetAllTurrets()
        {
            return _turrets.Values.ToList();
        }

        /// <summary>
        /// 获取指定的转塔是否存在
        /// </summary>
        /// <param name="cameraType"></param>
        /// <returns></returns>
        public bool HasTurret(CameraType cameraType)
        {
            return _turrets.ContainsKey(cameraType);
        }

        /// <summary>
        /// 连接指定转塔
        /// </summary>
        /// <param name="cameraType"></param>
        /// <returns></returns>
        public bool Connect(CameraType cameraType)
        {
            var turret = GetTurret(cameraType);
            if (turret == null)
            {
                LogService.Instance.Error($"连接切换器失败: {cameraType}", MODULE_NAME);
                return false;
            }

            if (!turret.TurretConfig!.Enable)
            {
                LogService.Instance.Warn($"连接切换器未启用，跳过连接: {cameraType}", MODULE_NAME);
                return false;
            }

            if (turret.IsConnected)
            {
                LogService.Instance.Info($"切换器已连接，无需重复连接: {cameraType}", MODULE_NAME);
                return true;
            }

            LogService.Instance.Info($"正在连接切换器: {cameraType}", MODULE_NAME);
            return turret.Connect();
        }

        /// <summary>
        /// 断开指定转塔
        /// </summary>
        /// <param name="cameraType"></param>
        /// <returns></returns>
        public bool Disconnect(CameraType cameraType)
        {
            var turret = GetTurret(cameraType);
            if (turret == null)
            {
                LogService.Instance.Warn($"断开光切换器失败，切换器不存在: {cameraType}", MODULE_NAME);
                return false;
            }

            if (!turret.IsConnected)
            {
                LogService.Instance.Info($"切换器未连接，无需断开: {cameraType}", MODULE_NAME);
                return true;
            }

            LogService.Instance.Info($"正在断开光源: {cameraType}", MODULE_NAME);
            turret.Disconnect();
            return true;
        }
        /// <summary>
        /// 连接所有已启用的光源
        /// </summary>
        public void ConnectAll()
        {
            var enabledTurrets = GetAllTurrets();
            LogService.Instance.Info($"开始连接所有光源，共 {enabledTurrets.Count} 个", MODULE_NAME);

            foreach (var turret in enabledTurrets)
            {
                try
                {
                    Connect(turret.TurretConfig!.CameraType);
                    Thread.Sleep(COMMAND_INTERVAL_MS); // 间隔执行，避免同时操作
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"连接光源 {turret.TurretConfig!.CameraType} 失败: {ex.Message}", MODULE_NAME);
                }
            }
        }
        /// <summary>
        /// 断开所有光源
        /// </summary>
        public void DisconnectAll()
        {
            LogService.Instance.Info($"开始断开所有光源，共 {_turrets.Count} 个", MODULE_NAME);

            foreach (var turret in _turrets.Values)
            {
                try
                {
                    turret.Disconnect();
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"断开光源 {turret.TurretConfig!.CameraType} 失败: {ex.Message}", MODULE_NAME);
                }
            }
        }
    }
}
