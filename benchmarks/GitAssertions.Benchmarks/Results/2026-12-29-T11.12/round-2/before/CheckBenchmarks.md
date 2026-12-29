```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 30.61 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  UnrollFactor=1  

```
| Method                | Job       | TrackedFiles | Mean       | Error      | StdDev     | Median     | Gen0      | Allocated  |
|---------------------- |---------- |------------- |-----------:|-----------:|-----------:|-----------:|----------:|-----------:|
| **Open**                  | **FirstCall** | **200**          |  **22.665 ms** |  **30.435 ms** |  **1.6682 ms** |  **21.915 ms** |         **-** |    **3.04 KB** |
| NoUntrackedFiles      | FirstCall | 200          |  36.663 ms |   4.601 ms |  0.2522 ms |  36.601 ms |         - |  178.74 KB |
| NoUnstagedChanges     | FirstCall | 200          |  12.796 ms |   2.513 ms |  0.1377 ms |  12.861 ms |         - |    4.03 KB |
| NoConflicts           | FirstCall | 200          |   4.359 ms |   1.495 ms |  0.0819 ms |   4.398 ms |         - |    2.28 KB |
| NoOperationInProgress | FirstCall | 200          |   4.047 ms |   7.613 ms |  0.4173 ms |   4.057 ms |         - |    3.15 KB |
| NoTrackedIgnoredFiles | FirstCall | 200          |  36.852 ms |  16.994 ms |  0.9315 ms |  36.402 ms |         - |  178.93 KB |
| NoNameClashes         | FirstCall | 200          |   9.062 ms |   6.568 ms |  0.3600 ms |   9.144 ms |         - |  104.34 KB |
| RunAll                | FirstCall | 200          |  48.435 ms |   7.001 ms |  0.3837 ms |  48.347 ms |         - |  197.88 KB |
| OpenAndRunAll         | FirstCall | 200          |  79.585 ms |  74.686 ms |  4.0938 ms |  79.178 ms |         - |  200.91 KB |
| Open                  | WarmedUp  | 200          |   2.454 ms |  10.050 ms |  0.5509 ms |   2.276 ms |         - |    3.04 KB |
| NoUntrackedFiles      | WarmedUp  | 200          |  10.874 ms |   9.745 ms |  0.5342 ms |  10.884 ms |         - |  254.02 KB |
| NoUnstagedChanges     | WarmedUp  | 200          |   6.303 ms |   5.911 ms |  0.3240 ms |   6.429 ms |         - |    4.03 KB |
| NoConflicts           | WarmedUp  | 200          |   2.301 ms |   2.850 ms |  0.1562 ms |   2.286 ms |         - |    2.28 KB |
| NoOperationInProgress | WarmedUp  | 200          |   1.926 ms |   1.950 ms |  0.1069 ms |   1.905 ms |         - |    3.15 KB |
| NoTrackedIgnoredFiles | WarmedUp  | 200          |  11.661 ms |   9.001 ms |  0.4934 ms |  11.490 ms |         - |   254.2 KB |
| NoNameClashes         | WarmedUp  | 200          |   3.199 ms |  15.377 ms |  0.8429 ms |   2.845 ms |         - |  104.34 KB |
| RunAll                | WarmedUp  | 200          |  16.379 ms |  13.651 ms |  0.7482 ms |  16.612 ms |         - |  273.15 KB |
| OpenAndRunAll         | WarmedUp  | 200          |  17.626 ms |   8.474 ms |  0.4645 ms |  17.536 ms |         - |  276.19 KB |
| **Open**                  | **FirstCall** | **10000**        |  **22.967 ms** |  **29.056 ms** |  **1.5927 ms** |  **22.226 ms** |         **-** |    **3.05 KB** |
| NoUntrackedFiles      | FirstCall | 10000        | 223.584 ms | 200.717 ms | 11.0020 ms | 218.341 ms | 1000.0000 | 8112.67 KB |
| NoUnstagedChanges     | FirstCall | 10000        | 161.963 ms | 434.104 ms | 23.7947 ms | 168.510 ms |         - |    4.03 KB |
| NoConflicts           | FirstCall | 10000        |  14.912 ms |  30.076 ms |  1.6486 ms |  14.947 ms |         - |    2.28 KB |
| NoOperationInProgress | FirstCall | 10000        |   3.951 ms |   8.480 ms |  0.4648 ms |   3.842 ms |         - |    3.16 KB |
| NoTrackedIgnoredFiles | FirstCall | 10000        | 214.050 ms |  70.610 ms |  3.8704 ms | 215.954 ms | 1000.0000 | 8112.86 KB |
| NoNameClashes         | FirstCall | 10000        |  39.598 ms |  36.537 ms |  2.0027 ms |  38.871 ms |         - | 5427.97 KB |
| RunAll                | FirstCall | 10000        | 357.438 ms | 132.025 ms |  7.2368 ms | 356.386 ms | 1000.0000 |  9242.8 KB |
| OpenAndRunAll         | FirstCall | 10000        | 374.777 ms | 248.973 ms | 13.6470 ms | 368.029 ms | 1000.0000 | 9245.85 KB |
| Open                  | WarmedUp  | 10000        |   2.144 ms |   3.559 ms |  0.1951 ms |   2.032 ms |         - |    3.05 KB |
| NoUntrackedFiles      | WarmedUp  | 10000        | 189.210 ms | 121.634 ms |  6.6672 ms | 192.974 ms | 1000.0000 | 8479.49 KB |
| NoUnstagedChanges     | WarmedUp  | 10000        | 143.306 ms | 176.201 ms |  9.6581 ms | 142.427 ms |         - |    4.03 KB |
| NoConflicts           | WarmedUp  | 10000        |  17.273 ms |  63.387 ms |  3.4744 ms |  17.137 ms |         - |    2.28 KB |
| NoOperationInProgress | WarmedUp  | 10000        |   2.379 ms |   4.890 ms |  0.2680 ms |   2.372 ms |         - |    3.16 KB |
| NoTrackedIgnoredFiles | WarmedUp  | 10000        | 274.319 ms | 497.946 ms | 27.2941 ms | 289.228 ms | 1000.0000 | 8479.68 KB |
| NoNameClashes         | WarmedUp  | 10000        |  28.073 ms | 135.949 ms |  7.4518 ms |  31.064 ms | 1000.0000 | 5427.97 KB |
| RunAll                | WarmedUp  | 10000        | 329.416 ms | 135.429 ms |  7.4233 ms | 325.868 ms | 1000.0000 | 9609.59 KB |
| OpenAndRunAll         | WarmedUp  | 10000        | 323.368 ms | 553.044 ms | 30.3142 ms | 329.920 ms | 1000.0000 | 9612.65 KB |
