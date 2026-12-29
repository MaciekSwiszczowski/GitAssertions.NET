```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 29.91 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=WarmedUp  EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  IterationCount=3  
RunStrategy=Monitoring  WarmupCount=1  

```
| Method                | Repository          | Mean        | Error        | StdDev     | Median      | Gen0      | Gen1      | Allocated   |
|---------------------- |-------------------- |------------:|-------------:|-----------:|------------:|----------:|----------:|------------:|
| **NoUntrackedFiles**      | **folder-brought-back** |   **144.31 ms** |     **10.15 ms** |   **0.556 ms** |   **144.32 ms** | **1000.0000** |         **-** |  **4953.27 KB** |
| NoTrackedIgnoredFiles | folder-brought-back |   166.66 ms |    454.24 ms |  24.898 ms |   165.08 ms | 1000.0000 |         - |  5401.77 KB |
| RunAll                | folder-brought-back |   171.31 ms |    298.60 ms |  16.367 ms |   174.50 ms | 1000.0000 |         - |  6334.51 KB |
| **NoUntrackedFiles**      | **only-named-files**    |   **173.98 ms** |    **534.56 ms** |  **29.301 ms** |   **173.61 ms** | **1000.0000** |         **-** |  **4927.57 KB** |
| NoTrackedIgnoredFiles | only-named-files    |   252.72 ms |    300.60 ms |  16.477 ms |   261.87 ms | 1000.0000 |         - |  5385.44 KB |
| RunAll                | only-named-files    |   176.31 ms |    332.29 ms |  18.214 ms |   182.70 ms | 1000.0000 |         - |  6318.08 KB |
| **NoUntrackedFiles**      | **sparse-checkout**     |    **51.09 ms** |    **143.71 ms** |   **7.877 ms** |    **47.72 ms** | **1000.0000** |         **-** |  **7973.32 KB** |
| NoTrackedIgnoredFiles | sparse-checkout     |    55.30 ms |    138.97 ms |   7.617 ms |    54.18 ms | 1000.0000 |         - |  8365.73 KB |
| RunAll                | sparse-checkout     |   145.51 ms |    704.57 ms |  38.620 ms |   131.43 ms | 2000.0000 | 1000.0000 | 14942.44 KB |
| **NoUntrackedFiles**      | **stale-index**         | **2,398.52 ms** |  **2,255.52 ms** | **123.633 ms** | **2,436.58 ms** |         **-** |         **-** |   **533.53 KB** |
| NoTrackedIgnoredFiles | stale-index         | 2,868.80 ms | 10,949.87 ms | 600.199 ms | 2,958.85 ms |         - |         - |   616.99 KB |
| RunAll                | stale-index         | 2,931.51 ms |  4,258.44 ms | 233.419 ms | 2,963.82 ms |         - |         - |   721.09 KB |
