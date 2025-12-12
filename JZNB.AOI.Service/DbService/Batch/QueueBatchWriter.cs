using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using JZNB.AOI.Logging;
using JZNB.AOI.Service.DbService.Batch;

namespace JZNB.AOI.Service.Batch
{
    /// <summary>
    /// 队列批量写入协调器：负责入队、聚合缓冲与双触发（数量阈值/时间阈值），并并行调用多个 ILogSink 写入器。
    /// 线程模型：生产者通过 <see cref="Enqueue"/> 与 <see cref="AddRange"/> 入队；消费者在后台任务 <see cref="ConsumeLoop"/> 中轮询取出并触发写入。
    /// 不包含任何具体写入逻辑，具体写入由实现了 <see cref="ILogSink"/> 的写入器承担（例如数据库/文件）。
    /// </summary>
    public sealed class QueueBatchWriter
    {
        /// <summary>
        /// 队列多少数据写入
        /// </summary>
        private readonly int writeSize = 500;

        /// <summary>
        /// 刷新时间间隔  20 s
        /// </summary>
        private readonly TimeSpan timeDifference = TimeSpan.FromSeconds(20);

        /// <summary>
        /// 日志的并发队列（带容量限制）；生产者入队，消费者轮询取出。
        /// 使用 <see cref="BlockingCollection{T}"/> 包裹 <see cref="ConcurrentQueue{T}"/> 以便进行有界队列与取消协调。
        /// </summary>
        private readonly BlockingCollection<LogInfo> queue;

        /// <summary>
        /// 取消信号源；用于停止后台消费者循环。
        /// </summary>
        private readonly CancellationTokenSource cts = new CancellationTokenSource();

        /// <summary>
        /// 后台消费者任务；启动后在循环中轮询队列并触发刷新。
        /// </summary>
        private readonly Task worker;

        /// <summary>
        /// IReadOnlyList：只读的有序集合
        /// 写入器集合（只读视图）；协调器并行调用所有写入器以提升吞吐。
        /// </summary>
        private readonly IReadOnlyList<ILogSink> sinks;

        /// <summary>
        /// 写入失败时的回调（非终止性错误通知）；单个写入器失败不会阻断其它写入器与整体流程。
        /// </summary>
        public Action<Exception>? OnWriteFailed { get; set; }

        /// <summary>
        /// 构造函数：配置写入器集合、批次大小与刷新时间间隔，并启动后台消费者任务。
        /// </summary>
        /// <param name="sinks">实现 <see cref="ILogSink"/> 的写入器集合；例如数据库写入器、文件写入器。</param>
        /// <param name="maxQueueSize">队列最大容量，达到后 <see cref="Enqueue"/>/ <see cref="AddRange"/> 会因背压而失败。</param>
        /// <remarks>
        /// 不进行参数的运行时校验；建议调用方以合理范围传入（例如 WriteSize ≥ 1, maxQueueSize > 0）。
        /// </remarks>
        public QueueBatchWriter(IReadOnlyList<ILogSink> sinks, int maxQueueSize = 10000)
        {
            this.sinks = sinks;
            this.queue = new BlockingCollection<LogInfo>(new ConcurrentQueue<LogInfo>(), maxQueueSize);
            this.worker = Task.Run(ConsumeLoop);
        }

        /// <summary>
        /// 单条日志入队；当队列容量已满时返回 <c>false</c> 表示背压拒绝。
        /// </summary>
        /// <param name="item">待入队的日志项。</param>
        /// <returns>入队成功返回 <c>true</c>；容量不足返回 <c>false</c>。</returns>
        public bool Enqueue(LogInfo item)
        {
            return queue.TryAdd(item);
        }

        /// <summary>
        /// IEnumerable：只读可枚举序列
        /// 批量入队；顺序尝试入队，遇到容量不足时提前结束。
        /// </summary>
        /// <param name="items">日志序列。</param>
        /// <returns>成功入队的条数（可能小于 <paramref name="items"/> 的总数）。</returns>
        public int AddRange(IEnumerable<LogInfo> items)
        {
            int n = 0;
            foreach (var i in items)
            {
                // 逐条尝试；队列满则停止，避免阻塞调用方。
                if (queue.TryAdd(i)) n++;
                else break;
            }
            return n;
        }

        /// <summary>
        /// 后台消费者循环：从队列中轮询取出日志，按照数量/时间双触发进行批量刷新到各写入器。
        /// </summary>
        private async Task ConsumeLoop()
        {
            // 本地缓冲区：聚合入队数据，达到阈值或达到时间间隔。
            var buf = new List<LogInfo>(writeSize);
            // 下一次时间触发的截止点（滚动窗口）。
            var nextFlush = DateTime.UtcNow + timeDifference;
            while (!cts.IsCancellationRequested)
            {
                LogInfo item;
                // 以 50ms 超时轮询队列：降低空转，兼顾响应性与 CPU 占用。
                if (queue.TryTake(out item, 50)) buf.Add(item);
                var timeUp = DateTime.UtcNow >= nextFlush;
                // 双触发：
                // 1) 数量达到阈值立即刷新；
                // 2) 时间到达且缓冲非空时刷新（避免小流量长期堆积）。
                if (buf.Count >= writeSize || (buf.Count > 0 && timeUp))
                {
                    // 复制当前批次，避免后续生产者继续入队导致数据竞争；随后清空缓冲。
                    var batch = buf.ToList();
                    buf.Clear();
                    // 滚动更新下一次时间触发点。
                    nextFlush = DateTime.UtcNow + timeDifference;
                    // 并行刷新到所有写入器；单个写入器失败不会阻断其它写入器。
                    await FlushSinks(batch);
                }
            }
            // 取消后可能仍有尾部数据未刷新；进行一次“尾冲刷”，保证已入队数据尽量落地。
            if (buf.Count > 0)
            {
                var tail = buf.ToList();
                buf.Clear();
                await FlushSinks(tail);
            }
        }

        /// <summary>
        /// 停止后台消费者任务：发出取消信号、完成队列添加并等待任务结束。
        /// </summary>
        public void Stop()
        {
            cts.Cancel();
            queue.CompleteAdding();
            // 等待后台任务退出；异常在此吞咽，避免影响调用方的停止流程（非关键路径）。
            try { worker.Wait(); } catch { }
        }

        /// <summary>
        /// 将当前批次并行分发到所有写入器，并聚合为一个组合任务。
        /// </summary>
        /// <param name="batch">待写入的日志批次。</param>
        /// <returns>表示所有写入器完成的组合任务。</returns>
        private Task FlushSinks(List<LogInfo> batch)
        {
            // 使用只读视图，避免写入器误修改原始列表。
            var ro = (IReadOnlyList<LogInfo>)batch;
            // 并行调用每个写入器；提升吞吐。
            var tasks = sinks.Select(s => SafeWrite(s, ro));
            return Task.WhenAll(tasks);
        }

        /// <summary>
        /// 对单个写入器执行安全写入：捕获异常并通过 <see cref="OnWriteFailed"/> 上报，避免影响其它写入器与整体流程。
        /// </summary>
        /// <param name="sink">写入器。</param>
        /// <param name="batch">日志批次。</param>
        private async Task SafeWrite(ILogSink sink, IReadOnlyList<LogInfo> batch)
        {
            try
            {
                await sink.WriteBatch(batch);
            }
            catch (Exception ex)
            {
                OnWriteFailed?.Invoke(ex);
            }
        }
    }
}