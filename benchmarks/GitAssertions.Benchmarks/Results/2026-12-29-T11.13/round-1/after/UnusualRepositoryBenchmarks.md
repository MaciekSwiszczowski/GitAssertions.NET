```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 29.61 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=WarmedUp  EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  IterationCount=3  
RunStrategy=Monitoring  WarmupCount=1  

```
| Method                | Repository          | Mean        | Error       | StdDev     | Median      | Gen0      | Gen1      | Allocated   |
|---------------------- |-------------------- |------------:|------------:|-----------:|------------:|----------:|----------:|------------:|
| **NoUntrackedFiles**      | **folder-brought-back** |   **145.95 ms** |   **134.48 ms** |   **7.371 ms** |   **143.37 ms** | **1000.0000** |         **-** |  **4953.74 KB** |
| NoTrackedIgnoredFiles | folder-brought-back |   153.51 ms |   155.88 ms |   8.544 ms |   150.59 ms | 1000.0000 |         - |  5641.59 KB |
| RunAll                | folder-brought-back |   155.39 ms |    91.33 ms |   5.006 ms |   155.90 ms | 1000.0000 |         - |  6335.06 KB |
| **NoUntrackedFiles**      | **only-named-files**    |   **194.95 ms** |   **778.69 ms** |  **42.682 ms** |   **218.75 ms** | **1000.0000** |         **-** |   **4927.7 KB** |
| NoTrackedIgnoredFiles | only-named-files    |   150.66 ms |   122.16 ms |   6.696 ms |   149.16 ms | 1000.0000 |         - |  5624.88 KB |
| RunAll                | only-named-files    |   154.88 ms |   144.70 ms |   7.932 ms |   153.19 ms | 1000.0000 |         - |  6318.28 KB |
| **NoUntrackedFiles**      | **sparse-checkout**     |    **49.91 ms** |   **140.17 ms** |   **7.683 ms** |    **47.45 ms** | **1000.0000** |         **-** |  **7973.29 KB** |
| NoTrackedIgnoredFiles | sparse-checkout     |    53.41 ms |   143.08 ms |   7.843 ms |    52.83 ms | 1000.0000 |         - |  8602.43 KB |
| RunAll                | sparse-checkout     |    75.64 ms |   362.72 ms |  19.882 ms |    66.22 ms | 2000.0000 | 1000.0000 | 14871.45 KB |
| **NoUntrackedFiles**      | **stale-index**         | **2,215.81 ms** |   **985.50 ms** |  **54.019 ms** | **2,195.29 ms** |         **-** |         **-** |    **533.5 KB** |
| NoTrackedIgnoredFiles | stale-index         | 2,283.11 ms | 2,119.19 ms | 116.160 ms | 2,253.61 ms |         - |         - |      641 KB |
| RunAll                | stale-index         | 2,194.12 ms |   636.52 ms |  34.890 ms | 2,186.09 ms |         - |         - |   721.14 KB |
