using System.Collections.Generic;
using System.Threading.Tasks;
using JZNB.AOI.Logging;

namespace PHAI.SEMI.AOI.DAL.Batch
{
    public interface ILogSink
    {
        Task WriteBatch(IReadOnlyList<LogInfo> batch);
    }
}