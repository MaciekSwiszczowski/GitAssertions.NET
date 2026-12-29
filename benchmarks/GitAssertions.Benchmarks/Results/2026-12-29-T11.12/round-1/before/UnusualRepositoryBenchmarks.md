```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 29.37 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=WarmedUp  EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  IterationCount=3  
RunStrategy=Monitoring  WarmupCount=1  

```
| Method                | Repository          | Mean        | Error        | StdDev     | Median      | Gen0      | Gen1      | Allocated |
|---------------------- |-------------------- |------------:|-------------:|-----------:|------------:|----------:|----------:|----------:|
| **NoUntrackedFiles**      | **folder-brought-back** |   **460.81 ms** |  **1,453.80 ms** |  **79.688 ms** |   **471.61 ms** | **2000.0000** | **1000.0000** |  **11.09 MB** |
| NoTrackedIgnoredFiles | folder-brought-back |   675.72 ms |  1,526.64 ms |  83.680 ms |   628.88 ms | 2000.0000 | 1000.0000 |  11.09 MB |
| RunAll                | folder-brought-back |   531.16 ms |    301.67 ms |  16.536 ms |   526.61 ms | 2000.0000 | 1000.0000 |   12.2 MB |
| **NoUntrackedFiles**      | **only-named-files**    |   **234.99 ms** |  **1,090.15 ms** |  **59.755 ms** |   **236.37 ms** | **1000.0000** |         **-** |    **8.3 MB** |
| NoTrackedIgnoredFiles | only-named-files    |   176.75 ms |    227.07 ms |  12.446 ms |   173.68 ms | 1000.0000 |         - |    8.3 MB |
| RunAll                | only-named-files    |   307.66 ms |     58.71 ms |   3.218 ms |   306.86 ms | 1000.0000 |         - |   9.41 MB |
| **NoUntrackedFiles**      | **sparse-checkout**     |    **67.90 ms** |    **212.09 ms** |  **11.626 ms** |    **65.90 ms** | **1000.0000** |         **-** |   **5.82 MB** |
| NoTrackedIgnoredFiles | sparse-checkout     |   564.64 ms |  1,505.68 ms |  82.531 ms |   586.47 ms | 1000.0000 |         - |   8.15 MB |
| RunAll                | sparse-checkout     |   528.02 ms |    257.50 ms |  14.115 ms |   525.53 ms | 2000.0000 | 1000.0000 |  17.31 MB |
| **NoUntrackedFiles**      | **stale-index**         |    **31.17 ms** |     **29.61 ms** |   **1.623 ms** |    **31.13 ms** |         **-** |         **-** |   **1.22 MB** |
| NoTrackedIgnoredFiles | stale-index         |    40.35 ms |    173.83 ms |   9.528 ms |    35.08 ms |         - |         - |   1.22 MB |
| RunAll                | stale-index         | 3,399.72 ms | 15,987.31 ms | 876.318 ms | 3,059.14 ms |         - |         - |   1.34 MB |
