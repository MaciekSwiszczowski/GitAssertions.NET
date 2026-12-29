```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 30.61 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=WarmedUp  EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  IterationCount=3  
RunStrategy=Monitoring  WarmupCount=1  

```
| Method                | Repository          | Mean        | Error       | StdDev     | Median      | Gen0      | Gen1      | Allocated |
|---------------------- |-------------------- |------------:|------------:|-----------:|------------:|----------:|----------:|----------:|
| **NoUntrackedFiles**      | **folder-brought-back** |   **385.38 ms** |   **152.75 ms** |   **8.373 ms** |   **380.85 ms** | **2000.0000** | **1000.0000** |  **11.09 MB** |
| NoTrackedIgnoredFiles | folder-brought-back |   398.21 ms |   413.24 ms |  22.651 ms |   397.51 ms | 2000.0000 | 1000.0000 |  11.09 MB |
| RunAll                | folder-brought-back |   492.98 ms |   143.82 ms |   7.883 ms |   494.43 ms | 2000.0000 | 1000.0000 |   12.2 MB |
| **NoUntrackedFiles**      | **only-named-files**    |   **173.79 ms** |    **66.89 ms** |   **3.667 ms** |   **175.29 ms** | **1000.0000** |         **-** |    **8.3 MB** |
| NoTrackedIgnoredFiles | only-named-files    |   168.91 ms |   237.61 ms |  13.024 ms |   165.75 ms | 1000.0000 |         - |    8.3 MB |
| RunAll                | only-named-files    |   280.40 ms |   102.72 ms |   5.631 ms |   279.54 ms | 1000.0000 |         - |   9.41 MB |
| **NoUntrackedFiles**      | **sparse-checkout**     |    **42.91 ms** |    **98.25 ms** |   **5.385 ms** |    **39.82 ms** | **1000.0000** |         **-** |   **5.82 MB** |
| NoTrackedIgnoredFiles | sparse-checkout     |   629.05 ms | 3,066.06 ms | 168.061 ms |   590.95 ms | 1000.0000 |         - |   8.15 MB |
| RunAll                | sparse-checkout     |   680.10 ms | 1,015.94 ms |  55.687 ms |   693.49 ms | 2000.0000 | 1000.0000 |  17.31 MB |
| **NoUntrackedFiles**      | **stale-index**         |    **37.21 ms** |    **25.72 ms** |   **1.410 ms** |    **37.66 ms** |         **-** |         **-** |   **1.22 MB** |
| NoTrackedIgnoredFiles | stale-index         |    29.86 ms |    15.38 ms |   0.843 ms |    29.62 ms |         - |         - |   1.22 MB |
| RunAll                | stale-index         | 2,822.87 ms | 4,129.20 ms | 226.335 ms | 2,932.70 ms |         - |         - |   1.34 MB |
