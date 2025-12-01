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
    public class BopixelSdkManager :IDisposable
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
            /// <summary>
            /// 采集卡句柄
            /// </summary>
            public nint Handle { get; set; }

            /// <summary>
            /// 采集卡引用计数
            /// </summary>
            public int RefCount { get; set; }

            /// <summary>
            /// 采集卡句柄锁
            /// </summary>
            public readonly object Lock = new();
        }

        #endregion

        #region 字段

        /// <summary>
        /// SDK是否已初始化
        /// </summary>
        private bool _sdkInitialized;

        /// <summary>
        /// SDK初始化锁
        /// </summary>
        private readonly object _sdkLock = new();

        /// <summary>
        /// 采集卡句柄字典（卡ID -> 句柄封装）
        /// </summary>
        private readonly ConcurrentDictionary<uint, CardHandle> _cards = new();
        private bool _disposed;

        /// <summary>
        /// 最大采集卡数量
        /// </summary>
        public const uint MaxCardCount = 4;

        /// <summary>
        /// 每张卡最大相机数量
        /// </summary>
        public const uint MaxCameraPerCard = 4;

        #endregion

        #region 属性

        /// <summary>
        /// SDK是否已初始化
        /// </summary>
        public bool IsInitialized => _sdkInitialized;

        /// <summary>
        /// 已打开的采集卡数量
        /// </summary>
        public int OpenedCardCount => _cards.Count;

        #endregion

        #region SDK 管理

        /// <summary>
        /// 确保SDK已初始化
        /// </summary>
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

        /// <summary>
        /// 初始化SDK日志
        /// </summary>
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
        public nint AcquireCard(uint cardIndex)
        {
            if (!EnsureInitialized())
                throw new InvalidOperationException("SDK 未初始化");

            var cardHandle = _cards.GetOrAdd(cardIndex, _ => new CardHandle());

            lock (cardHandle.Lock)
            {
                if (cardHandle.Handle == nint.Zero)
                {
                    // 首次创建
                    cardHandle.Handle = Bopixel.scap_create_card(cardIndex);
                    if (cardHandle.Handle == nint.Zero)
                    {
                        _cards.TryRemove(cardIndex, out _);
                        throw new InvalidOperationException($"创建采集卡 {cardIndex} 失败: {GetLastError()}");
                    }

                    // 配置默认参数
                    Bopixel.scap_set_string(cardHandle.Handle,
                        Bopixel.scap_level.scap_interface, "CxpLinkConfiguration", "Auto");

                    LogService.Instance.Info($"[BopixelSdk] 创建采集卡 {cardIndex} 句柄成功", "Bopixel");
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

        /// <summary>
        /// 获取采集卡当前引用计数
        /// </summary>
        public int GetCardRefCount(uint cardIndex)
        {
            if (_cards.TryGetValue(cardIndex, out var card))
                return card.RefCount;
            return 0;
        }

        /// <summary>
        /// 检查采集卡是否已打开
        /// </summary>
        public bool IsCardOpened(uint cardIndex)
        {
            return _cards.TryGetValue(cardIndex, out var card) && card.Handle != nint.Zero;
        }

        #endregion

        #region 设备枚举

        /// <summary>
        /// 获取可用采集卡数量
        /// </summary>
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

        /// <summary>
        /// 预读取采集卡信息
        /// </summary>
        public bool GetCardInfo(uint cardIndex, out Bopixel.gentl_if_info info)
        {
            info = new Bopixel.gentl_if_info();
            if (!EnsureInitialized()) return false;
            return Bopixel.scap_preread_card_info(cardIndex, ref info);
        }

        /// <summary>
        /// 预读取设备信息（需要临时打开卡）
        /// </summary>
        public bool GetDeviceInfo(uint cardIndex, uint deviceIndex, out Bopixel.gentl_dev_info info)
        {
            info = new Bopixel.gentl_dev_info();
            if (!EnsureInitialized()) return false;

            nint hCard;
            bool needRelease = false;

            // 尝试获取已存在的卡句柄
            if (_cards.TryGetValue(cardIndex, out var cardHandle) && cardHandle.Handle != nint.Zero)
            {
                hCard = cardHandle.Handle;
            }
            else
            {
                // 临时创建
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

        /// <summary>
        /// 获取最后错误信息
        /// </summary>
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
                // 关闭所有采集卡
                foreach (var kv in _cards)
                {
                    if (kv.Value.Handle != nint.Zero)
                    {
                        Bopixel.scap_close_card(kv.Value.Handle);
                        LogService.Instance.Info($"[BopixelSdk] 强制关闭采集卡 {kv.Key}", "Bopixel");
                    }
                }
                _cards.Clear();

                // 关闭SDK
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
