```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 32.14 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=WarmedUp  EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  IterationCount=3  
RunStrategy=Monitoring  WarmupCount=1  

```
| Method                | Repository          | Mean        | Error     | StdDev    | Median      | Gen0      | Gen1      | Allocated   |
|---------------------- |-------------------- |------------:|----------:|----------:|------------:|----------:|----------:|------------:|
| **NoUntrackedFiles**      | **folder-brought-back** |   **147.32 ms** | **178.14 ms** |  **9.765 ms** |   **143.29 ms** | **1000.0000** |         **-** |  **4953.27 KB** |
| NoTrackedIgnoredFiles | folder-brought-back |   151.76 ms | 113.62 ms |  6.228 ms |   152.07 ms | 1000.0000 |         - |  5401.77 KB |
| RunAll                | folder-brought-back |   153.33 ms | 177.50 ms |  9.729 ms |   152.62 ms | 1000.0000 |         - |  6334.51 KB |
| **NoUntrackedFiles**      | **only-named-files**    |   **141.06 ms** | **107.67 ms** |  **5.902 ms** |   **140.79 ms** | **1000.0000** |         **-** |  **4927.57 KB** |
| NoTrackedIgnoredFiles | only-named-files    |   149.74 ms | 233.77 ms | 12.814 ms |   143.17 ms | 1000.0000 |         - |  5385.44 KB |
| RunAll                | only-named-files    |   159.24 ms | 140.22 ms |  7.686 ms |   161.16 ms | 1000.0000 |         - |  6318.08 KB |
| **NoUntrackedFiles**      | **sparse-checkout**     |    **42.74 ms** | **106.93 ms** |  **5.861 ms** |    **40.16 ms** | **1000.0000** |         **-** |  **7973.32 KB** |
| NoTrackedIgnoredFiles | sparse-checkout     |    51.18 ms |  74.65 ms |  4.092 ms |    51.68 ms | 1000.0000 |         - |  8365.73 KB |
| RunAll                | sparse-checkout     |    75.57 ms | 328.52 ms | 18.007 ms |    65.73 ms | 2000.0000 | 1000.0000 | 14942.44 KB |
| **NoUntrackedFiles**      | **stale-index**         | **2,220.51 ms** | **409.16 ms** | **22.428 ms** | **2,224.24 ms** |         **-** |         **-** |   **533.53 KB** |
| NoTrackedIgnoredFiles | stale-index         | 2,207.08 ms | 661.95 ms | 36.284 ms | 2,191.73 ms |         - |         - |   616.99 KB |
| RunAll                | stale-index         | 2,197.24 ms | 619.99 ms | 33.984 ms | 2,186.98 ms |         - |         - |   721.09 KB |
