using JZNB.AOI.Camera.Models;
using JZNB.AOI.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Camera.Cameras.FrameGrabber
{
    /// <summary>
    /// Bopixel SDK 资源管理器（单例）
    /// 负责：SDK初始化/释放、采集卡句柄管理、引用计数
    /// </summary>
    public class BopixelSdkManager : IDisposable
    {
        #region 单例

        private static readonly Lazy<BopixelSdkManager> _instance =
            new(() => new BopixelSdkManager(), LazyThreadSafetyMode.ExecutionAndPublication);

        public static BopixelSdkManager Instance => _instance.Value;

        private BopixelSdkManager() { }

        #endregion

        #region 内部类

        /// <summary>
        /// 采集卡句柄封装
        /// </summary>
        private class CardHandle
        {
            public nint Handle { get; set; }
            public int RefCount { get; set; }
            public readonly object Lock = new();
        }

        #endregion

        #region 字段

        private bool _sdkInitialized;
        private readonly object _sdkLock = new();
        private readonly ConcurrentDictionary<uint, CardHandle> _cards = new();
        private bool _disposed;

        public const uint MaxCardCount = 4;
        public const uint MaxCameraPerCard = 4;

        #endregion

        #region 属性

        public bool IsInitialized => _sdkInitialized;
        public int OpenedCardCount => _cards.Count;

        #endregion

        #region SDK 管理

        public bool EnsureInitialized()
        {
            if (_sdkInitialized) return true;

            lock (_sdkLock)
            {
                if (_sdkInitialized) return true;

                try
                {
                    _sdkInitialized = Bopixel.scap_init();
                    if (_sdkInitialized)
                    {
                        LogService.Instance.Info("[BopixelSdk] SDK 初始化成功", "Bopixel");
                    }
                    else
                    {
                        LogService.Instance.Error("[BopixelSdk] SDK 初始化失败", "Bopixel");
                    }
                    return _sdkInitialized;
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[BopixelSdk] SDK 初始化异常: {ex.Message}", "Bopixel");
                    return false;
                }
            }
        }

        public bool InitializeLog(string logFolder, Bopixel.scap_log_level level = Bopixel.scap_log_level.scap_info)
        {
            if (!EnsureInitialized()) return false;
            return Bopixel.scap_init_log(logFolder, level);
        }

        #endregion

        #region 采集卡句柄管理

        /// <summary>
        /// 获取采集卡句柄（自动创建或复用，引用计数+1）
        /// </summary>
        /// <param name="cardIndex">采集卡索引</param>
        /// <param name="firmwareMode">固件模式，如 "AAAA"（一卡一相机）、"AABB"等</param>
        /// <param name="linkConfig">链路配置，如 "Auto"、"Default"等</param>
        public nint AcquireCard(uint cardIndex, string firmwareMode = "AAAA", string linkConfig = "Auto")
        {
            if (!EnsureInitialized())
                throw new InvalidOperationException("SDK 未初始化");

            var cardHandle = _cards.GetOrAdd(cardIndex, _ => new CardHandle());

            lock (cardHandle.Lock)
            {
                if (cardHandle.Handle == nint.Zero)
                {
                    // 首次创建采集卡句柄
                    cardHandle.Handle = Bopixel.scap_create_card(cardIndex);
                    if (cardHandle.Handle == nint.Zero)
                    {
                        _cards.TryRemove(cardIndex, out _);
                        throw new InvalidOperationException($"创建采集卡 {cardIndex} 失败: {GetLastError()}");
                    }

                    // 配置采集卡固件模式（参考 BoPixelSSW5M6X1）
                    if (!string.IsNullOrEmpty(firmwareMode))
                    {
                        Bopixel.scap_set_string(cardHandle.Handle,
                            Bopixel.scap_level.scap_interface, "FirmwareMode", firmwareMode);
                    }

                    // 设置设备选择器
                    Bopixel.scap_set_integer(cardHandle.Handle,
                        Bopixel.scap_level.scap_interface, "DeviceSelector", cardIndex);

                    // 配置链路模式
                    Bopixel.scap_set_string(cardHandle.Handle,
                        Bopixel.scap_level.scap_interface, "CxpLinkConfiguration", linkConfig);

                    LogService.Instance.Info($"[BopixelSdk] 创建采集卡 {cardIndex} 句柄成功 (FirmwareMode={firmwareMode}, LinkConfig={linkConfig})", "Bopixel");
                }

                cardHandle.RefCount++;
                LogService.Instance.Debug($"[BopixelSdk] 采集卡 {cardIndex} 引用计数: {cardHandle.RefCount}", "Bopixel");

                return cardHandle.Handle;
            }
        }

        /// <summary>
        /// 释放采集卡引用（引用计数-1，归零时关闭）
        /// </summary>
        public void ReleaseCard(uint cardIndex)
        {
            if (!_cards.TryGetValue(cardIndex, out var cardHandle))
                return;

            lock (cardHandle.Lock)
            {
                cardHandle.RefCount--;
                LogService.Instance.Debug($"[BopixelSdk] 采集卡 {cardIndex} 引用计数: {cardHandle.RefCount}", "Bopixel");

                if (cardHandle.RefCount <= 0 && cardHandle.Handle != nint.Zero)
                {
                    Bopixel.scap_close_card(cardHandle.Handle);
                    cardHandle.Handle = nint.Zero;
                    _cards.TryRemove(cardIndex, out _);
                    LogService.Instance.Info($"[BopixelSdk] 关闭采集卡 {cardIndex}", "Bopixel");
                }
            }
        }

        public int GetCardRefCount(uint cardIndex)
        {
            if (_cards.TryGetValue(cardIndex, out var card))
                return card.RefCount;
            return 0;
        }

        public bool IsCardOpened(uint cardIndex)
        {
            return _cards.TryGetValue(cardIndex, out var card) && card.Handle != nint.Zero;
        }

        /// <summary>
        /// 获取已打开的采集卡句柄（不增加引用计数）
        /// </summary>
        public nint GetCardHandle(uint cardIndex)
        {
            if (_cards.TryGetValue(cardIndex, out var card))
                return card.Handle;
            return nint.Zero;
        }

        #endregion

        #region 设备枚举

        public int GetAvailableCardCount()
        {
            if (!EnsureInitialized()) return 0;

            int count = 0;
            for (uint i = 0; i < MaxCardCount; i++)
            {
                var info = new Bopixel.gentl_if_info();
                if (Bopixel.scap_preread_card_info(i, ref info) && info.IsAvailable != 0)
                {
                    count++;
                }
            }
            return count;
        }

        public bool GetCardInfo(uint cardIndex, out Bopixel.gentl_if_info info)
        {
            info = new Bopixel.gentl_if_info();
            if (!EnsureInitialized()) return false;
            return Bopixel.scap_preread_card_info(cardIndex, ref info);
        }

        public bool GetDeviceInfo(uint cardIndex, uint deviceIndex, out Bopixel.gentl_dev_info info)
        {
            info = new Bopixel.gentl_dev_info();
            if (!EnsureInitialized()) return false;

            nint hCard;
            bool needRelease = false;

            if (_cards.TryGetValue(cardIndex, out var cardHandle) && cardHandle.Handle != nint.Zero)
            {
                hCard = cardHandle.Handle;
            }
            else
            {
                hCard = AcquireCard(cardIndex);
                needRelease = true;
            }

            try
            {
                return Bopixel.scap_preread_device_info(hCard, deviceIndex, ref info);
            }
            finally
            {
                if (needRelease)
                    ReleaseCard(cardIndex);
            }
        }

        #endregion

        #region 错误处理

        public string GetLastError()
        {
            ulong size = 1024;
            var sb = new StringBuilder(1024);
            int code = Bopixel.scap_get_last_error_info(sb, ref size);
            return $"[{code}] {sb}";
        }

        #endregion

        #region Dispose

        public void Dispose()
        {
            if (_disposed) return;

            lock (_sdkLock)
            {
                foreach (var kv in _cards)
                {
                    if (kv.Value.Handle != nint.Zero)
                    {
                        Bopixel.scap_close_card(kv.Value.Handle);
                        LogService.Instance.Info($"[BopixelSdk] 强制关闭采集卡 {kv.Key}", "Bopixel");
                    }
                }
                _cards.Clear();

                if (_sdkInitialized)
                {
                    Bopixel.scap_done();
                    _sdkInitialized = false;
                    LogService.Instance.Info("[BopixelSdk] SDK 已关闭", "Bopixel");
                }
            }

            _disposed = true;
        }

        #endregion
    }
}