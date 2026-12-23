using Lapassay.Core.Kernels.Cpu;

namespace Lapassay.Core.Tests;

public class CpuScalingKernelTests
{
    [Theory]
    [InlineData(0)]   // Windows did not report a core count
    [InlineData(1)]
    public void WorksWithoutASecondCore(int cores)
    {
        var curve = new CpuScalingKernel(n: 32, physicalCores: cores).RunSweep();

        var point = Assert.Single(curve);
        Assert.Equal(1, point.Threads);
        Assert.Equal(100.0, CpuScalingKernel.EfficiencyAtFull(curve), precision: 6);
    }
}
