```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 33.23 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  UnrollFactor=1  

```
| Method                | Job       | TrackedFiles | Mean       | Error       | StdDev     | Median     | Gen0      | Allocated  |
|---------------------- |---------- |------------- |-----------:|------------:|-----------:|-----------:|----------:|-----------:|
| **Open**                  | **FirstCall** | **200**          |  **25.282 ms** |  **39.9928 ms** |  **2.1921 ms** |  **24.713 ms** |         **-** |    **3.04 KB** |
| NoUntrackedFiles      | FirstCall | 200          |  26.061 ms |  18.4815 ms |  1.0130 ms |  25.513 ms |         - |  112.59 KB |
| NoUnstagedChanges     | FirstCall | 200          |  17.361 ms |  33.2647 ms |  1.8234 ms |  17.881 ms |         - |    6.29 KB |
| NoConflicts           | FirstCall | 200          |   4.753 ms |   6.6068 ms |  0.3621 ms |   4.827 ms |         - |    2.28 KB |
| NoOperationInProgress | FirstCall | 200          |   3.607 ms |   1.2922 ms |  0.0708 ms |   3.572 ms |         - |    3.15 KB |
| NoTrackedIgnoredFiles | FirstCall | 200          |  42.659 ms |  32.4555 ms |  1.7790 ms |  41.799 ms |         - |  134.58 KB |
| NoNameClashes         | FirstCall | 200          |  10.030 ms |   7.9070 ms |  0.4334 ms |  10.226 ms |         - |  105.37 KB |
| RunAll                | FirstCall | 200          |  57.161 ms | 239.8592 ms | 13.1475 ms |  49.613 ms |         - |  141.82 KB |
| RunAllInOneFolder     | FirstCall | 200          |  64.473 ms | 143.3012 ms |  7.8548 ms |  60.215 ms |         - |  202.49 KB |
| OpenAndRunAll         | FirstCall | 200          |  76.623 ms |  34.3291 ms |  1.8817 ms |  77.495 ms |         - |  144.86 KB |
| Open                  | WarmedUp  | 200          |   2.042 ms |   2.1246 ms |  0.1165 ms |   2.044 ms |         - |    3.04 KB |
| NoUntrackedFiles      | WarmedUp  | 200          |   8.495 ms |  21.9496 ms |  1.2031 ms |   8.381 ms |         - |  112.59 KB |
| NoUnstagedChanges     | WarmedUp  | 200          |   6.073 ms |   1.1557 ms |  0.0633 ms |   6.059 ms |         - |    6.29 KB |
| NoConflicts           | WarmedUp  | 200          |   2.952 ms |   1.6151 ms |  0.0885 ms |   2.981 ms |         - |    2.28 KB |
| NoOperationInProgress | WarmedUp  | 200          |   2.074 ms |   2.5753 ms |  0.1412 ms |   2.083 ms |         - |    3.15 KB |
| NoTrackedIgnoredFiles | WarmedUp  | 200          |   9.346 ms |  12.1118 ms |  0.6639 ms |   8.981 ms |         - |  129.77 KB |
| NoNameClashes         | WarmedUp  | 200          |   2.895 ms |   9.1518 ms |  0.5016 ms |   2.725 ms |         - |  105.37 KB |
| RunAll                | WarmedUp  | 200          |   9.234 ms |   4.1357 ms |  0.2267 ms |   9.159 ms |         - |  137.02 KB |
| RunAllInOneFolder     | WarmedUp  | 200          |   9.755 ms |  16.3372 ms |  0.8955 ms |   9.587 ms |         - |  188.87 KB |
| OpenAndRunAll         | WarmedUp  | 200          |  10.943 ms |   6.8050 ms |  0.3730 ms |  10.777 ms |         - |  140.05 KB |
| **Open**                  | **FirstCall** | **10000**        |  **23.264 ms** |   **8.8077 ms** |  **0.4828 ms** |  **23.083 ms** |         **-** |    **3.05 KB** |
| NoUntrackedFiles      | FirstCall | 10000        | 173.424 ms |  90.8390 ms |  4.9792 ms | 175.168 ms |         - | 4914.33 KB |
| NoUnstagedChanges     | FirstCall | 10000        | 133.746 ms |  23.8558 ms |  1.3076 ms | 133.663 ms |         - |     6.3 KB |
| NoConflicts           | FirstCall | 10000        |  13.762 ms |   6.0148 ms |  0.3297 ms |  13.849 ms |         - |    2.28 KB |
| NoOperationInProgress | FirstCall | 10000        |   3.905 ms |   4.3091 ms |  0.2362 ms |   3.777 ms |         - |    3.16 KB |
| NoTrackedIgnoredFiles | FirstCall | 10000        | 194.339 ms | 252.3977 ms | 13.8348 ms | 187.534 ms | 1000.0000 | 5611.62 KB |
| NoNameClashes         | FirstCall | 10000        |  41.641 ms |  23.3309 ms |  1.2788 ms |  41.759 ms |         - | 5429.01 KB |
| RunAll                | FirstCall | 10000        | 216.516 ms | 134.4167 ms |  7.3678 ms | 216.701 ms | 1000.0000 | 6305.21 KB |
| RunAllInOneFolder     | FirstCall | 10000        | 110.413 ms |  25.7413 ms |  1.4110 ms | 110.237 ms | 1000.0000 | 8835.67 KB |
| OpenAndRunAll         | FirstCall | 10000        | 247.617 ms | 448.4245 ms | 24.5797 ms | 235.891 ms | 1000.0000 | 6308.27 KB |
| Open                  | WarmedUp  | 10000        |   2.035 ms |   3.1125 ms |  0.1706 ms |   1.968 ms |         - |    3.05 KB |
| NoUntrackedFiles      | WarmedUp  | 10000        | 138.722 ms |  60.2806 ms |  3.3042 ms | 139.286 ms | 1000.0000 | 4914.33 KB |
| NoUnstagedChanges     | WarmedUp  | 10000        | 126.863 ms | 103.7846 ms |  5.6888 ms | 123.628 ms |         - |     6.3 KB |
| NoConflicts           | WarmedUp  | 10000        |  11.350 ms |   7.9041 ms |  0.4332 ms |  11.342 ms |         - |    2.28 KB |
| NoOperationInProgress | WarmedUp  | 10000        |   1.996 ms |   0.4754 ms |  0.0261 ms |   1.987 ms |         - |    3.16 KB |
| NoTrackedIgnoredFiles | WarmedUp  | 10000        | 151.119 ms | 176.1900 ms |  9.6576 ms | 146.510 ms | 1000.0000 | 5611.81 KB |
| NoNameClashes         | WarmedUp  | 10000        |  17.250 ms |  48.9728 ms |  2.6844 ms |  17.600 ms | 1000.0000 | 5429.01 KB |
| RunAll                | WarmedUp  | 10000        | 150.409 ms | 175.3033 ms |  9.6090 ms | 148.368 ms | 1000.0000 | 6305.21 KB |
| RunAllInOneFolder     | WarmedUp  | 10000        |  44.791 ms |  76.1253 ms |  4.1727 ms |  43.369 ms | 1000.0000 | 8259.58 KB |
| OpenAndRunAll         | WarmedUp  | 10000        | 157.186 ms |  39.5368 ms |  2.1671 ms | 156.555 ms | 1000.0000 | 6308.27 KB |
