```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 33.23 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=WarmedUp  EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  IterationCount=3  
RunStrategy=Monitoring  WarmupCount=1  

```
| Method                | Repository          | Mean        | Error       | StdDev    | Median      | Gen0      | Gen1      | Allocated   |
|---------------------- |-------------------- |------------:|------------:|----------:|------------:|----------:|----------:|------------:|
| **NoUntrackedFiles**      | **folder-brought-back** |   **143.61 ms** |    **71.84 ms** |  **3.938 ms** |   **144.25 ms** | **1000.0000** |         **-** |  **4953.74 KB** |
| NoTrackedIgnoredFiles | folder-brought-back |   158.55 ms |   128.68 ms |  7.054 ms |   157.69 ms | 1000.0000 |         - |  5641.59 KB |
| RunAll                | folder-brought-back |   169.40 ms |   125.31 ms |  6.869 ms |   167.74 ms | 1000.0000 |         - |  6335.06 KB |
| **NoUntrackedFiles**      | **only-named-files**    |   **148.00 ms** |    **73.27 ms** |  **4.016 ms** |   **147.93 ms** | **1000.0000** |         **-** |   **4927.7 KB** |
| NoTrackedIgnoredFiles | only-named-files    |   182.83 ms |   666.30 ms | 36.522 ms |   182.30 ms | 1000.0000 |         - |  5624.88 KB |
| RunAll                | only-named-files    |   227.69 ms |   472.72 ms | 25.911 ms |   232.90 ms | 1000.0000 |         - |  6318.28 KB |
| **NoUntrackedFiles**      | **sparse-checkout**     |    **43.39 ms** |   **111.22 ms** |  **6.097 ms** |    **40.40 ms** | **1000.0000** |         **-** |  **7973.29 KB** |
| NoTrackedIgnoredFiles | sparse-checkout     |    54.52 ms |   107.25 ms |  5.879 ms |    52.25 ms | 1000.0000 |         - |  8602.43 KB |
| RunAll                | sparse-checkout     |    76.85 ms |   341.22 ms | 18.703 ms |    69.63 ms | 2000.0000 | 1000.0000 | 14871.45 KB |
| **NoUntrackedFiles**      | **stale-index**         | **2,271.81 ms** |   **833.82 ms** | **45.705 ms** | **2,263.13 ms** |         **-** |         **-** |    **533.5 KB** |
| NoTrackedIgnoredFiles | stale-index         | 2,385.14 ms | 1,541.52 ms | 84.496 ms | 2,422.58 ms |         - |         - |      641 KB |
| RunAll                | stale-index         | 2,271.07 ms |   336.54 ms | 18.447 ms | 2,280.94 ms |         - |         - |   721.14 KB |
