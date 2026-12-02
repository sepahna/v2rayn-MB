namespace ServiceLib.Manager;

// One record per local calendar day. Existing per-server statistics are not imported.
public sealed class DailyTrafficManager
{
    public static DailyTrafficManager Instance { get; } = new();
    private readonly object _sync = new();
    private readonly SemaphoreSlim _write = new(1,1);
    private readonly Dictionary<long, DailyTrafficItem> _days = new();
    private readonly HashSet<long> _dirty = new();
    private DateTime _lastFlush = DateTime.UtcNow;
    private bool _ready;
    public async Task Init()
    {
        try
        {
            var rows = await SQLiteHelper.Instance.TableAsync<DailyTrafficItem>().ToListAsync();
            lock (_sync)
            {
                foreach (var row in rows) _days[row.Day] = row;
                _ready = true;
            }
        }
        catch (Exception ex) { Logging.SaveLog("DailyTraffic", ex); }
    }

    public async Task Record(long down, long up)
    {
        bool flush;
        lock (_sync)
        {
            if (!_ready) return;
            if (down > 0 || up > 0)
            {
                var day = DateTime.Today.Ticks;
                if (!_days.TryGetValue(day, out var item)) _days[day] = item = new DailyTrafficItem { Day = day };
                item.Down += Math.Max(0, down);
                item.Up += Math.Max(0, up);
                _dirty.Add(day);
            }
            flush = DateTime.UtcNow - _lastFlush >= TimeSpan.FromSeconds(30);
            if (flush) _lastFlush = DateTime.UtcNow;
        }
        if (flush) await Flush();
    }

    public (long Down, long Up, long[] Bars, bool Ready) Snapshot(int period) => SnapshotAt(period, DateTime.Today);

    public (long Down, long Up, long[] Bars, bool Ready) SnapshotAt(int period, DateTime today)
    {
        today = today.Date;
        var start = period == 1 ? today.AddDays(-((int)today.DayOfWeek + 6)%7) : period == 2 ? new DateTime(today.Year,today.Month,1) : today;
        int count = period == 1 ? 7 : period == 2 ? DateTime.DaysInMonth(today.Year,today.Month) : 1;
        var bars = new long[count];
        long down = 0, up = 0;
        lock (_sync)
        {
            for (int i=0;i<count;i++)
            {
                if (start.AddDays(i)>today || !_days.TryGetValue(start.AddDays(i).Ticks, out var row)) continue;
                down += row.Down; up += row.Up; bars[i] = row.Down + row.Up;
            }
            return (down,up,bars,_ready);
        }
    }

    public async Task Flush()
    {
        await _write.WaitAsync();
        try
        {
            DailyTrafficItem[] rows;
            lock (_sync)
            {
                rows = _dirty.Select(k => new DailyTrafficItem { Day=k, Down=_days[k].Down, Up=_days[k].Up }).ToArray();
                _dirty.Clear();
            }
            foreach (var row in rows)
            {
                try { await SQLiteHelper.Instance.ReplaceAsync(row); }
                catch (Exception ex) { lock (_sync) _dirty.Add(row.Day); Logging.SaveLog("DailyTraffic",ex); }
            }
        }
        finally { _write.Release(); }
    }

    public async Task Clear()
    {
        await _write.WaitAsync();
        try
        {
            lock (_sync) { _ready = false; }
            await SQLiteHelper.Instance.ExecuteAsync("delete from DailyTrafficItem");
            lock (_sync) { _days.Clear(); _dirty.Clear(); _ready = true; }
        }
        finally { lock (_sync) _ready = true; _write.Release(); }
    }
}
