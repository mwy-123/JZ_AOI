using System.Collections.Generic;
using System.Threading.Tasks;
using JZNB.AOI.Logging;

namespace JZNB.AOI.Service.DbService.Batch
{
    public interface ILogSink
    {
        Task WriteBatch(IReadOnlyList<LogInfo> batch);
    }
}