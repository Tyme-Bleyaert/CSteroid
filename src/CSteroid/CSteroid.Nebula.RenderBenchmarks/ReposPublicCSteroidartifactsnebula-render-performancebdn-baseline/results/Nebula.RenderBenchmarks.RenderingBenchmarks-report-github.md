```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core i9-9900K CPU 3.60GHz (Coffee Lake), 1 CPU, 16 logical and 8 physical cores
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  Job-HDWBGI : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Runtime=.NET 10.0  IterationCount=15  WarmupCount=5  

```
| Method | Kind    | Mean     | Error    | StdDev   | Gen0   | Allocated |
|------- |-------- |---------:|---------:|---------:|-------:|----------:|
| **Render** | **Nebula**  | **61.79 μs** | **0.452 μs** | **0.401 μs** | **1.4648** |  **12.74 KB** |
| **Render** | **Literal** | **55.18 μs** | **0.949 μs** | **0.888 μs** | **0.7935** |   **6.49 KB** |
| **Render** | **Inline**  | **27.21 μs** | **0.420 μs** | **0.372 μs** | **1.0681** |   **8.77 KB** |
