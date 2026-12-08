using BenchmarkDotNet.Attributes;

namespace AetherGba.Core.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(launchCount: 3)]
[MinIterationTime(250)]
[MaxRelativeError(0.005)]
[StatisticalTestColumn("1%")]
public class MaskClear
{
    private const int StepsPerInvoke = 16_384;
    private const int ScreenWidth = 240;
    private const int ScreenHeight = 160;
    private readonly byte[] _scanlineWinMask = new byte[ScreenWidth];
    private readonly byte[] _frameWinMask = new byte[ScreenWidth * ScreenHeight];
    private readonly byte[] _winEnabledForScanLines = new byte[ScreenHeight];

    [GlobalSetup]
    public void Setup()
    {
        var numMask = 0;
        for (int i = 0; i < numMask; i++)
        {
            byte set;
            int num;
            do
            {
                num = Random.Shared.Next(0, ScreenHeight - 1);
                set = _winEnabledForScanLines[num];
            } while (set != 0);

            _winEnabledForScanLines[num] = 1;
        }

    }

    [Benchmark(Baseline = true, OperationsPerInvoke = StepsPerInvoke)]
    public int MaskArrayPerScanline_ClearEach()
    {
        var count = 0;
        for (int y = 0; y < ScreenHeight; y++)
        {
            if (_winEnabledForScanLines[y] == 1) _scanlineWinMask.AsSpan().Clear();
            count++;
        }

        return count;
    }
    [Benchmark(OperationsPerInvoke = StepsPerInvoke)]
    public int SingleFrameClear()
    {
        var count = 0;
        for (int y = 0; y < ScreenHeight; y++)
        {
            count++;
        }

        _frameWinMask.AsSpan().Clear();
        return count;
    }
}