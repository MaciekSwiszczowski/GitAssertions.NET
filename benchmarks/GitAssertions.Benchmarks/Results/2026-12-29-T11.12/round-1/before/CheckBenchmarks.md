```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 29.37 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  UnrollFactor=1  

```
| Method                | Job       | TrackedFiles | Mean       | Error      | StdDev     | Median     | Gen0      | Allocated  |
|---------------------- |---------- |------------- |-----------:|-----------:|-----------:|-----------:|----------:|-----------:|
| **Open**                  | **FirstCall** | **200**          |  **25.358 ms** |  **25.281 ms** |  **1.3857 ms** |  **24.612 ms** |         **-** |    **3.04 KB** |
| NoUntrackedFiles      | FirstCall | 200          |  53.440 ms | 311.073 ms | 17.0510 ms |  49.094 ms |         - |  178.74 KB |
| NoUnstagedChanges     | FirstCall | 200          |  17.942 ms |  41.223 ms |  2.2596 ms |  18.537 ms |         - |    4.03 KB |
| NoConflicts           | FirstCall | 200          |   4.697 ms |   2.888 ms |  0.1583 ms |   4.667 ms |         - |    2.28 KB |
| NoOperationInProgress | FirstCall | 200          |   3.853 ms |   2.377 ms |  0.1303 ms |   3.873 ms |         - |    3.15 KB |
| NoTrackedIgnoredFiles | FirstCall | 200          |  38.125 ms |  30.015 ms |  1.6452 ms |  37.659 ms |         - |  178.93 KB |
| NoNameClashes         | FirstCall | 200          |  12.041 ms |  47.162 ms |  2.5851 ms |  10.999 ms |         - |  104.34 KB |
| RunAll                | FirstCall | 200          |  67.940 ms | 504.242 ms | 27.6392 ms |  53.488 ms |         - |  197.88 KB |
| OpenAndRunAll         | FirstCall | 200          |  80.552 ms |  84.603 ms |  4.6374 ms |  78.245 ms |         - |  200.91 KB |
| Open                  | WarmedUp  | 200          |   2.147 ms |   5.584 ms |  0.3061 ms |   2.097 ms |         - |    3.04 KB |
| NoUntrackedFiles      | WarmedUp  | 200          |  15.592 ms |  48.287 ms |  2.6468 ms |  16.267 ms |         - |  254.02 KB |
| NoUnstagedChanges     | WarmedUp  | 200          |   6.415 ms |   6.497 ms |  0.3561 ms |   6.489 ms |         - |    4.03 KB |
| NoConflicts           | WarmedUp  | 200          |   4.251 ms |  12.444 ms |  0.6821 ms |   4.563 ms |         - |    2.28 KB |
| NoOperationInProgress | WarmedUp  | 200          |   2.272 ms |   9.068 ms |  0.4970 ms |   2.033 ms |         - |    3.15 KB |
| NoTrackedIgnoredFiles | WarmedUp  | 200          |  15.161 ms |  59.135 ms |  3.2414 ms |  14.751 ms |         - |   254.2 KB |
| NoNameClashes         | WarmedUp  | 200          |   2.708 ms |   3.811 ms |  0.2089 ms |   2.724 ms |         - |  104.34 KB |
| RunAll                | WarmedUp  | 200          |  21.806 ms |  32.283 ms |  1.7696 ms |  22.653 ms |         - |  273.15 KB |
| OpenAndRunAll         | WarmedUp  | 200          |  22.880 ms | 112.224 ms |  6.1514 ms |  19.352 ms |         - |  276.19 KB |
| **Open**                  | **FirstCall** | **10000**        |  **23.730 ms** |  **44.536 ms** |  **2.4412 ms** |  **23.208 ms** |         **-** |    **3.05 KB** |
| NoUntrackedFiles      | FirstCall | 10000        | 237.863 ms | 443.342 ms | 24.3011 ms | 227.477 ms | 1000.0000 |  8112.7 KB |
| NoUnstagedChanges     | FirstCall | 10000        | 143.683 ms | 282.170 ms | 15.4667 ms | 137.557 ms |         - |    4.03 KB |
| NoConflicts           | FirstCall | 10000        |  17.208 ms | 111.127 ms |  6.0912 ms |  14.268 ms |         - |    2.28 KB |
| NoOperationInProgress | FirstCall | 10000        |   3.863 ms |   1.656 ms |  0.0908 ms |   3.819 ms |         - |    3.16 KB |
| NoTrackedIgnoredFiles | FirstCall | 10000        | 213.907 ms |  17.059 ms |  0.9351 ms | 213.751 ms | 1000.0000 | 8112.88 KB |
| NoNameClashes         | FirstCall | 10000        |  43.630 ms | 128.780 ms |  7.0589 ms |  40.127 ms |         - | 5427.97 KB |
| RunAll                | FirstCall | 10000        | 383.068 ms | 867.829 ms | 47.5687 ms | 357.918 ms | 1000.0000 |  9242.8 KB |
| OpenAndRunAll         | FirstCall | 10000        | 407.783 ms | 294.028 ms | 16.1167 ms | 410.805 ms | 1000.0000 | 9245.85 KB |
| Open                  | WarmedUp  | 10000        |   2.111 ms |   6.741 ms |  0.3695 ms |   1.921 ms |         - |    3.05 KB |
| NoUntrackedFiles      | WarmedUp  | 10000        | 194.960 ms | 302.825 ms | 16.5989 ms | 191.362 ms | 1000.0000 | 8479.49 KB |
| NoUnstagedChanges     | WarmedUp  | 10000        | 136.021 ms | 301.886 ms | 16.5474 ms | 128.375 ms |         - |    4.03 KB |
| NoConflicts           | WarmedUp  | 10000        |  13.419 ms |  72.040 ms |  3.9487 ms |  11.183 ms |         - |    2.28 KB |
| NoOperationInProgress | WarmedUp  | 10000        |   2.051 ms |   1.005 ms |  0.0551 ms |   2.022 ms |         - |    3.16 KB |
| NoTrackedIgnoredFiles | WarmedUp  | 10000        | 184.184 ms | 311.400 ms | 17.0689 ms | 180.455 ms | 1000.0000 | 8479.68 KB |
| NoNameClashes         | WarmedUp  | 10000        |  18.589 ms |  37.533 ms |  2.0573 ms |  17.548 ms | 1000.0000 | 5427.97 KB |
| RunAll                | WarmedUp  | 10000        | 288.152 ms | 104.376 ms |  5.7212 ms | 288.899 ms | 1000.0000 | 9609.59 KB |
| OpenAndRunAll         | WarmedUp  | 10000        | 302.440 ms | 335.203 ms | 18.3736 ms | 299.000 ms | 1000.0000 | 9612.65 KB |
