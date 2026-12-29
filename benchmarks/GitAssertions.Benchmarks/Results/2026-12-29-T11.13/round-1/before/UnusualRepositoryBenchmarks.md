```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 31.23 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=WarmedUp  EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  IterationCount=3  
RunStrategy=Monitoring  WarmupCount=1  

```
| Method                | Repository          | Mean        | Error       | StdDev     | Median      | Gen0      | Gen1      | Allocated   |
|---------------------- |-------------------- |------------:|------------:|-----------:|------------:|----------:|----------:|------------:|
| **NoUntrackedFiles**      | **folder-brought-back** |   **140.68 ms** |    **31.51 ms** |   **1.727 ms** |   **140.47 ms** | **1000.0000** |         **-** |  **4953.27 KB** |
| NoTrackedIgnoredFiles | folder-brought-back |   152.16 ms |   106.16 ms |   5.819 ms |   151.49 ms | 1000.0000 |         - |  5401.99 KB |
| RunAll                | folder-brought-back |   154.30 ms |   150.28 ms |   8.238 ms |   149.75 ms | 1000.0000 |         - |  6334.51 KB |
| **NoUntrackedFiles**      | **only-named-files**    |   **150.29 ms** |   **339.47 ms** |  **18.607 ms** |   **146.10 ms** | **1000.0000** |         **-** |  **4927.57 KB** |
| NoTrackedIgnoredFiles | only-named-files    |   151.04 ms |   203.49 ms |  11.154 ms |   146.00 ms | 1000.0000 |         - |  5385.44 KB |
| RunAll                | only-named-files    |   156.16 ms |   265.12 ms |  14.532 ms |   152.72 ms | 1000.0000 |         - |  6318.08 KB |
| **NoUntrackedFiles**      | **sparse-checkout**     |    **41.81 ms** |    **64.33 ms** |   **3.526 ms** |    **40.77 ms** | **1000.0000** |         **-** |  **7973.32 KB** |
| NoTrackedIgnoredFiles | sparse-checkout     |    53.86 ms |    87.34 ms |   4.787 ms |    51.48 ms | 1000.0000 |         - |  8365.73 KB |
| RunAll                | sparse-checkout     |    80.18 ms |   466.57 ms |  25.574 ms |    69.02 ms | 2000.0000 | 1000.0000 | 14942.44 KB |
| **NoUntrackedFiles**      | **stale-index**         | **2,541.79 ms** | **6,380.03 ms** | **349.711 ms** | **2,404.41 ms** |         **-** |         **-** |   **533.53 KB** |
| NoTrackedIgnoredFiles | stale-index         | 2,233.23 ms | 1,335.68 ms |  73.213 ms | 2,205.75 ms |         - |         - |   616.99 KB |
| RunAll                | stale-index         | 2,256.61 ms | 1,330.06 ms |  72.905 ms | 2,221.60 ms |         - |         - |   721.09 KB |
