```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 31.23 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  UnrollFactor=1  

```
| Method                | Job       | TrackedFiles | Mean       | Error        | StdDev     | Median     | Gen0      | Allocated  |
|---------------------- |---------- |------------- |-----------:|-------------:|-----------:|-----------:|----------:|-----------:|
| **Open**                  | **FirstCall** | **200**          |  **77.756 ms** | **1,679.812 ms** | **92.0762 ms** |  **26.236 ms** |         **-** |    **3.04 KB** |
| NoUntrackedFiles      | FirstCall | 200          |  25.006 ms |    25.021 ms |  1.3715 ms |  24.340 ms |         - |  112.62 KB |
| NoUnstagedChanges     | FirstCall | 200          |  17.644 ms |    47.755 ms |  2.6176 ms |  17.636 ms |         - |    6.27 KB |
| NoConflicts           | FirstCall | 200          |   4.990 ms |     9.942 ms |  0.5450 ms |   4.970 ms |         - |    2.28 KB |
| NoOperationInProgress | FirstCall | 200          |   3.865 ms |     4.113 ms |  0.2255 ms |   3.947 ms |         - |    3.15 KB |
| NoTrackedIgnoredFiles | FirstCall | 200          |  44.592 ms |   107.691 ms |  5.9029 ms |  42.204 ms |         - |  134.62 KB |
| NoNameClashes         | FirstCall | 200          |   9.410 ms |     7.389 ms |  0.4050 ms |   9.421 ms |         - |  105.35 KB |
| RunAll                | FirstCall | 200          |  48.283 ms |     7.104 ms |  0.3894 ms |  48.086 ms |         - |  141.77 KB |
| OpenAndRunAll         | FirstCall | 200          |  72.953 ms |   118.883 ms |  6.5164 ms |  69.443 ms |         - |  144.81 KB |
| Open                  | WarmedUp  | 200          |   2.212 ms |     4.868 ms |  0.2668 ms |   2.345 ms |         - |    3.04 KB |
| NoUntrackedFiles      | WarmedUp  | 200          |   7.766 ms |     9.284 ms |  0.5089 ms |   7.926 ms |         - |  112.62 KB |
| NoUnstagedChanges     | WarmedUp  | 200          |   6.915 ms |    14.217 ms |  0.7793 ms |   7.040 ms |         - |    6.27 KB |
| NoConflicts           | WarmedUp  | 200          |   2.324 ms |     3.522 ms |  0.1930 ms |   2.248 ms |         - |    2.28 KB |
| NoOperationInProgress | WarmedUp  | 200          |   2.108 ms |     4.158 ms |  0.2279 ms |   1.990 ms |         - |    3.15 KB |
| NoTrackedIgnoredFiles | WarmedUp  | 200          |   9.082 ms |     7.597 ms |  0.4164 ms |   8.903 ms |         - |  129.81 KB |
| NoNameClashes         | WarmedUp  | 200          |   3.126 ms |     7.844 ms |  0.4299 ms |   3.013 ms |         - |  105.35 KB |
| RunAll                | WarmedUp  | 200          |  10.622 ms |    11.400 ms |  0.6249 ms |  10.459 ms |         - |  136.97 KB |
| OpenAndRunAll         | WarmedUp  | 200          |  10.608 ms |    12.786 ms |  0.7009 ms |  10.372 ms |         - |  140.01 KB |
| **Open**                  | **FirstCall** | **10000**        |  **22.773 ms** |    **30.652 ms** |  **1.6802 ms** |  **21.930 ms** |         **-** |    **3.05 KB** |
| NoUntrackedFiles      | FirstCall | 10000        | 169.920 ms |   224.730 ms | 12.3182 ms | 164.626 ms |         - | 4914.36 KB |
| NoUnstagedChanges     | FirstCall | 10000        | 132.267 ms |    40.010 ms |  2.1931 ms | 133.520 ms |         - |    6.29 KB |
| NoConflicts           | FirstCall | 10000        |  12.972 ms |     8.654 ms |  0.4744 ms |  12.736 ms |         - |    2.28 KB |
| NoOperationInProgress | FirstCall | 10000        |   3.677 ms |     2.319 ms |  0.1271 ms |   3.705 ms |         - |    3.16 KB |
| NoTrackedIgnoredFiles | FirstCall | 10000        | 190.403 ms |    74.636 ms |  4.0910 ms | 188.642 ms | 1000.0000 | 5611.63 KB |
| NoNameClashes         | FirstCall | 10000        |  39.441 ms |    17.035 ms |  0.9338 ms |  39.078 ms |         - | 5428.99 KB |
| RunAll                | FirstCall | 10000        | 203.582 ms |   107.688 ms |  5.9028 ms | 206.733 ms | 1000.0000 | 6305.16 KB |
| OpenAndRunAll         | FirstCall | 10000        | 220.370 ms |    40.918 ms |  2.2428 ms | 219.352 ms | 1000.0000 | 6308.22 KB |
| Open                  | WarmedUp  | 10000        |   2.054 ms |     5.260 ms |  0.2883 ms |   2.013 ms |         - |    3.05 KB |
| NoUntrackedFiles      | WarmedUp  | 10000        | 140.491 ms |   145.522 ms |  7.9766 ms | 138.952 ms | 1000.0000 | 4914.36 KB |
| NoUnstagedChanges     | WarmedUp  | 10000        | 125.979 ms |    64.808 ms |  3.5523 ms | 127.724 ms |         - |    6.29 KB |
| NoConflicts           | WarmedUp  | 10000        |  11.311 ms |    12.961 ms |  0.7105 ms |  11.147 ms |         - |    2.28 KB |
| NoOperationInProgress | WarmedUp  | 10000        |   1.988 ms |     2.116 ms |  0.1160 ms |   1.940 ms |         - |    3.16 KB |
| NoTrackedIgnoredFiles | WarmedUp  | 10000        | 147.292 ms |   167.528 ms |  9.1828 ms | 143.899 ms | 1000.0000 | 5372.52 KB |
| NoNameClashes         | WarmedUp  | 10000        |  19.052 ms |    52.599 ms |  2.8832 ms |  19.856 ms | 1000.0000 | 5428.99 KB |
| RunAll                | WarmedUp  | 10000        | 161.413 ms |   549.527 ms | 30.1214 ms | 147.671 ms | 1000.0000 | 6305.16 KB |
| OpenAndRunAll         | WarmedUp  | 10000        | 168.474 ms |   268.526 ms | 14.7188 ms | 168.212 ms | 1000.0000 | 6308.22 KB |
