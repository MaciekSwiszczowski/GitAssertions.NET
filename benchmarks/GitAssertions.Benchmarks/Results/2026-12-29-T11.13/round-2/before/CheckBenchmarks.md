```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 31.13 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  UnrollFactor=1  

```
| Method                | Job       | TrackedFiles | Mean       | Error      | StdDev     | Median     | Gen0      | Allocated  |
|---------------------- |---------- |------------- |-----------:|-----------:|-----------:|-----------:|----------:|-----------:|
| **Open**                  | **FirstCall** | **200**          |  **24.417 ms** |  **11.808 ms** |  **0.6473 ms** |  **24.415 ms** |         **-** |    **3.04 KB** |
| NoUntrackedFiles      | FirstCall | 200          |  26.211 ms |   7.491 ms |  0.4106 ms |  26.329 ms |         - |  112.62 KB |
| NoUnstagedChanges     | FirstCall | 200          |  15.457 ms |   5.988 ms |  0.3282 ms |  15.274 ms |         - |    6.27 KB |
| NoConflicts           | FirstCall | 200          |   4.903 ms |   3.156 ms |  0.1730 ms |   4.934 ms |         - |    2.28 KB |
| NoOperationInProgress | FirstCall | 200          |   3.831 ms |   4.359 ms |  0.2389 ms |   3.789 ms |         - |    3.15 KB |
| NoTrackedIgnoredFiles | FirstCall | 200          |  43.078 ms |  66.372 ms |  3.6380 ms |  41.106 ms |         - |  134.62 KB |
| NoNameClashes         | FirstCall | 200          |   9.731 ms |   4.342 ms |  0.2380 ms |   9.612 ms |         - |  105.35 KB |
| RunAll                | FirstCall | 200          |  50.392 ms |  42.672 ms |  2.3390 ms |  49.888 ms |         - |  141.77 KB |
| OpenAndRunAll         | FirstCall | 200          |  80.737 ms | 119.761 ms |  6.5645 ms |  83.947 ms |         - |  144.81 KB |
| Open                  | WarmedUp  | 200          |   1.966 ms |   1.905 ms |  0.1044 ms |   1.950 ms |         - |    3.04 KB |
| NoUntrackedFiles      | WarmedUp  | 200          |   7.436 ms |   8.711 ms |  0.4775 ms |   7.497 ms |         - |  112.62 KB |
| NoUnstagedChanges     | WarmedUp  | 200          |   6.269 ms |   5.257 ms |  0.2882 ms |   6.431 ms |         - |    6.27 KB |
| NoConflicts           | WarmedUp  | 200          |   2.631 ms |   6.105 ms |  0.3346 ms |   2.799 ms |         - |    2.28 KB |
| NoOperationInProgress | WarmedUp  | 200          |   2.189 ms |   3.989 ms |  0.2186 ms |   2.283 ms |         - |    3.15 KB |
| NoTrackedIgnoredFiles | WarmedUp  | 200          |   8.976 ms |   2.555 ms |  0.1401 ms |   8.899 ms |         - |  129.81 KB |
| NoNameClashes         | WarmedUp  | 200          |   2.784 ms |   3.729 ms |  0.2044 ms |   2.836 ms |         - |  105.35 KB |
| RunAll                | WarmedUp  | 200          |   9.463 ms |   6.595 ms |  0.3615 ms |   9.484 ms |         - |  136.97 KB |
| OpenAndRunAll         | WarmedUp  | 200          |  11.039 ms |   4.917 ms |  0.2695 ms |  11.024 ms |         - |  140.01 KB |
| **Open**                  | **FirstCall** | **10000**        |  **29.205 ms** | **139.426 ms** |  **7.6424 ms** |  **25.921 ms** |         **-** |    **3.05 KB** |
| NoUntrackedFiles      | FirstCall | 10000        | 185.014 ms | 162.001 ms |  8.8798 ms | 183.643 ms |         - | 4914.36 KB |
| NoUnstagedChanges     | FirstCall | 10000        | 137.527 ms |  79.320 ms |  4.3478 ms | 135.128 ms |         - |    6.29 KB |
| NoConflicts           | FirstCall | 10000        |  13.127 ms |   9.867 ms |  0.5408 ms |  13.058 ms |         - |    2.28 KB |
| NoOperationInProgress | FirstCall | 10000        |   3.768 ms |   3.043 ms |  0.1668 ms |   3.825 ms |         - |    3.16 KB |
| NoTrackedIgnoredFiles | FirstCall | 10000        | 193.059 ms |  81.077 ms |  4.4441 ms | 194.464 ms | 1000.0000 | 5611.63 KB |
| NoNameClashes         | FirstCall | 10000        |  39.994 ms |   6.967 ms |  0.3819 ms |  39.978 ms |         - | 5428.99 KB |
| RunAll                | FirstCall | 10000        | 206.843 ms |  19.446 ms |  1.0659 ms | 206.488 ms | 1000.0000 | 6305.16 KB |
| OpenAndRunAll         | FirstCall | 10000        | 228.053 ms |  42.884 ms |  2.3506 ms | 229.347 ms | 1000.0000 | 6308.22 KB |
| Open                  | WarmedUp  | 10000        |   1.978 ms |   3.015 ms |  0.1653 ms |   1.992 ms |         - |    3.05 KB |
| NoUntrackedFiles      | WarmedUp  | 10000        | 137.382 ms |  36.463 ms |  1.9987 ms | 138.481 ms | 1000.0000 | 4914.36 KB |
| NoUnstagedChanges     | WarmedUp  | 10000        | 123.560 ms |  22.634 ms |  1.2407 ms | 122.980 ms |         - |    6.29 KB |
| NoConflicts           | WarmedUp  | 10000        |  11.096 ms |   8.899 ms |  0.4878 ms |  11.181 ms |         - |    2.28 KB |
| NoOperationInProgress | WarmedUp  | 10000        |   2.097 ms |   3.953 ms |  0.2167 ms |   2.057 ms |         - |    3.16 KB |
| NoTrackedIgnoredFiles | WarmedUp  | 10000        | 146.976 ms | 172.507 ms |  9.4557 ms | 144.189 ms | 1000.0000 | 5372.52 KB |
| NoNameClashes         | WarmedUp  | 10000        |  17.217 ms |  38.815 ms |  2.1276 ms |  17.810 ms | 1000.0000 | 5428.99 KB |
| RunAll                | WarmedUp  | 10000        | 160.672 ms | 239.884 ms | 13.1489 ms | 161.823 ms | 1000.0000 | 6305.16 KB |
| OpenAndRunAll         | WarmedUp  | 10000        | 152.824 ms | 129.260 ms |  7.0852 ms | 153.576 ms | 1000.0000 | 6308.22 KB |
