```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 31.13 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=WarmedUp  EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  IterationCount=3  
RunStrategy=Monitoring  WarmupCount=1  

```
| Method                | Repository          | Mean        | Error        | StdDev     | Median      | Gen0      | Gen1      | Allocated   |
|---------------------- |-------------------- |------------:|-------------:|-----------:|------------:|----------:|----------:|------------:|
| **NoUntrackedFiles**      | **folder-brought-back** |   **157.35 ms** |    **67.439 ms** |   **3.697 ms** |   **157.46 ms** | **1000.0000** |         **-** |  **4953.27 KB** |
| NoTrackedIgnoredFiles | folder-brought-back |   158.59 ms |   182.192 ms |   9.987 ms |   161.18 ms | 1000.0000 |         - |  5401.77 KB |
| RunAll                | folder-brought-back |   156.12 ms |   138.897 ms |   7.613 ms |   156.11 ms | 1000.0000 |         - |  6334.51 KB |
| **NoUntrackedFiles**      | **only-named-files**    |   **141.52 ms** |     **2.815 ms** |   **0.154 ms** |   **141.56 ms** | **1000.0000** |         **-** |  **4927.57 KB** |
| NoTrackedIgnoredFiles | only-named-files    |   153.45 ms |   226.392 ms |  12.409 ms |   146.37 ms | 1000.0000 |         - |  5385.44 KB |
| RunAll                | only-named-files    |   155.60 ms |   213.760 ms |  11.717 ms |   155.79 ms | 1000.0000 |         - |  6318.08 KB |
| **NoUntrackedFiles**      | **sparse-checkout**     |    **43.60 ms** |    **83.031 ms** |   **4.551 ms** |    **41.52 ms** | **1000.0000** |         **-** |  **7973.32 KB** |
| NoTrackedIgnoredFiles | sparse-checkout     |    55.49 ms |    55.422 ms |   3.038 ms |    57.19 ms | 1000.0000 |         - |  8365.73 KB |
| RunAll                | sparse-checkout     |   129.57 ms |   451.221 ms |  24.733 ms |   115.39 ms | 2000.0000 | 1000.0000 | 14942.44 KB |
| **NoUntrackedFiles**      | **stale-index**         | **2,355.30 ms** | **3,618.713 ms** | **198.354 ms** | **2,266.43 ms** |         **-** |         **-** |   **533.53 KB** |
| NoTrackedIgnoredFiles | stale-index         | 2,581.83 ms | 4,033.826 ms | 221.108 ms | 2,455.80 ms |         - |         - |   616.99 KB |
| RunAll                | stale-index         | 2,947.06 ms | 1,674.974 ms |  91.811 ms | 2,915.71 ms |         - |         - |   745.14 KB |
