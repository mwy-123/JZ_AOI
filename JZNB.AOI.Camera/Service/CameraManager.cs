using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Camera.Services
{
    using JZNB.AOI.Camera.Abstractions;
    using JZNB.AOI.Camera.Enums;
    using JZNB.AOI.Camera.Models;
    using System.Collections.Concurrent;
    using System.Threading;

    public class CameraManager
    {
        private static readonly Lazy<CameraManager> _instance = new(() => new CameraManager(), LazyThreadSafetyMode.ExecutionAndPublication);
        public static CameraManager Instance => _instance.Value;

        private readonly ConcurrentDictionary<string, ICamera> _cameras = new();

        private CameraManager() { }

        //------------------- 提供  Init方法    获取单个相机实例   所有相机实例  删除相机实例等方法-------------------//
    }
}
