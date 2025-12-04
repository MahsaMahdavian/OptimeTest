using OptimeTest.Models;

namespace OptimeTest.Services;

public class FuelProcessor:IFuelProcessor
{
    private readonly int _movingWindow = 5;
    private readonly double _spikePctThreshold = 0.3;
    
    public IEnumerable<(DateTime Timestamp, double Voltage, double FuelLiter)> Process(ImportedData data)
    {
        var raw = data.RawData.OrderBy(r => r.Timestamp).ToList();
        var cal = data.Calibration.OrderByDescending(c => c.VoltNo).ToList(); 

        // 1) حذف پرش‌ها (simple outlier removal)
        var cleaned = RemoveSpikes(raw, _spikePctThreshold);

        // 2) smoothing (moving average)
        var smoothed = MovingAverage(cleaned.Select(r => (r.Timestamp, r.Voltage)).ToList(), _movingWindow);

        // 3) تبدیل ولتاژ -> لیتر با interpolation براساس cal
        var result = smoothed.Select(item => (
            item.Timestamp,
            item.Voltage,
            VoltToLit(item.Voltage, cal)
        ));

        return result;
    }
    private List<RawPoint> RemoveSpikes(List<RawPoint> raw, double pctThreshold)
    {
        if (raw.Count < 2) return raw;
        var outList = new List<RawPoint> { raw[0] };
        for (int i = 1; i < raw.Count; i++)
        {
            var prev = outList.Last().Voltage;
            var cur = raw[i].Voltage;
            if (prev == 0)
            {
                outList.Add(raw[i]);
                continue;
            }
            var diff = Math.Abs(cur - prev) / Math.Max(Math.Abs(prev), 1.0);
            if (diff > pctThreshold)
            {
                // پرش: نادیده بگیر یا replace با prev (در این نمونه replace)
                outList.Add(new RawPoint(raw[i].Timestamp, prev));
            }
            else outList.Add(raw[i]);
        }
        return outList;
    }
    
    private List<(DateTime Timestamp, double Voltage)> MovingAverage(List<(DateTime Timestamp, double Voltage)> seq, int window)
    {
        if (window <= 1) return seq;
        var res = new List<(DateTime, double)>();
        var half = window / 2;
        for (int i = 0; i < seq.Count; i++)
        {
            int start = Math.Max(0, i - half);
            int end = Math.Min(seq.Count - 1, i + half);
            var avg = seq.Skip(start).Take(end - start + 1).Average(x => x.Voltage);
            res.Add((seq[i].Timestamp, avg));
        }
        return res;
    }
    private double VoltToLit(double v, List<CalibrationPoint> cal)
    {
        if (cal == null || cal.Count == 0) return 0;
        // مرتب شده descending by VoltNo
        if (v >= cal.First().VoltNo) return cal.First().TotalLiter;
        if (v <= cal.Last().VoltNo) return cal.Last().TotalLiter;

        // پیدا کردن بازه
        for (int i = 0; i < cal.Count - 1; i++)
        {
            var hi = cal[i];
            var lo = cal[i + 1];
            if (v <= hi.VoltNo && v >= lo.VoltNo)
            {
                // linear interpolation between hi.VoltNo->hi.TotalLiter and lo.VoltNo->lo.TotalLiter
                var t = (v - lo.VoltNo) / (hi.VoltNo - lo.VoltNo); // 0..1
                return lo.TotalLiter + t * (hi.TotalLiter - lo.TotalLiter);
            }
        }

        // fallback
        return cal.Last().TotalLiter;
    }
}