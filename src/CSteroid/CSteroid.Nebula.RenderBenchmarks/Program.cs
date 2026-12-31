using BenchmarkDotNet.Running;
using Nebula.RenderBenchmarks;

if (args.Contains("--verify-realistic"))
{
    await RealisticRenderVerification.RunAsync();
    return;
}

if (args.Contains("--verify-static"))
{
    await StaticRenderVerification.RunAsync();
    return;
}

if (args.Contains("--verify-navigation"))
{
    await NavigationRenderVerification.RunAsync();
    return;
}

BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
