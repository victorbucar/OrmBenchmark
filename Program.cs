using BenchmarkDotNet.Running;

namespace OrmBenchmark
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            BenchmarkRunner.Run<OrmBenchmarker>();

        }
    }
}
