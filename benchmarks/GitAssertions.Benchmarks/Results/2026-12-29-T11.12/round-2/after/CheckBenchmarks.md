```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 32.14 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  UnrollFactor=1  

```
| Method                | Job       | TrackedFiles | Mean       | Error      | StdDev     | Median     | Gen0      | Allocated  |
|---------------------- |---------- |------------- |-----------:|-----------:|-----------:|-----------:|----------:|-----------:|
| **Open**                  | **FirstCall** | **200**          |  **26.037 ms** |  **73.093 ms** |  **4.0065 ms** |  **28.057 ms** |         **-** |    **3.04 KB** |
| NoUntrackedFiles      | FirstCall | 200          |  26.237 ms |  27.780 ms |  1.5227 ms |  26.950 ms |         - |  112.62 KB |
| NoUnstagedChanges     | FirstCall | 200          |  15.427 ms |  19.731 ms |  1.0815 ms |  15.009 ms |         - |    6.27 KB |
| NoConflicts           | FirstCall | 200          |   4.482 ms |   1.889 ms |  0.1036 ms |   4.498 ms |         - |    2.28 KB |
| NoOperationInProgress | FirstCall | 200          |   3.936 ms |   3.528 ms |  0.1934 ms |   3.890 ms |         - |    3.15 KB |
| NoTrackedIgnoredFiles | FirstCall | 200          |  40.680 ms |  31.672 ms |  1.7360 ms |  39.988 ms |         - |  134.62 KB |
| NoNameClashes         | FirstCall | 200          |   9.517 ms |  10.939 ms |  0.5996 ms |   9.314 ms |         - |  105.35 KB |
| RunAll                | FirstCall | 200          |  48.108 ms |  40.997 ms |  2.2472 ms |  46.845 ms |         - |  141.77 KB |
| OpenAndRunAll         | FirstCall | 200          |  68.659 ms |  12.826 ms |  0.7030 ms |  68.412 ms |         - |  144.81 KB |
| Open                  | WarmedUp  | 200          |   1.864 ms |   1.204 ms |  0.0660 ms |   1.857 ms |         - |    3.04 KB |
| NoUntrackedFiles      | WarmedUp  | 200          |   6.905 ms |   4.783 ms |  0.2622 ms |   6.794 ms |         - |  112.62 KB |
| NoUnstagedChanges     | WarmedUp  | 200          |   5.874 ms |   2.934 ms |  0.1608 ms |   5.834 ms |         - |    6.27 KB |
| NoConflicts           | WarmedUp  | 200          |   2.498 ms |   2.899 ms |  0.1589 ms |   2.446 ms |         - |    2.28 KB |
| NoOperationInProgress | WarmedUp  | 200          |   1.934 ms |   1.761 ms |  0.0965 ms |   1.945 ms |         - |    3.15 KB |
| NoTrackedIgnoredFiles | WarmedUp  | 200          |   8.997 ms |   6.900 ms |  0.3782 ms |   9.099 ms |         - |  129.81 KB |
| NoNameClashes         | WarmedUp  | 200          |   3.141 ms |  13.844 ms |  0.7588 ms |   2.719 ms |         - |  105.35 KB |
| RunAll                | WarmedUp  | 200          |   9.388 ms |   6.316 ms |  0.3462 ms |   9.372 ms |         - |  136.97 KB |
| OpenAndRunAll         | WarmedUp  | 200          |  11.439 ms |  27.519 ms |  1.5084 ms |  10.761 ms |         - |  140.01 KB |
| **Open**                  | **FirstCall** | **10000**        |  **23.301 ms** |  **42.650 ms** |  **2.3378 ms** |  **21.961 ms** |         **-** |    **3.05 KB** |
| NoUntrackedFiles      | FirstCall | 10000        | 173.735 ms | 338.536 ms | 18.5563 ms | 165.385 ms |         - | 4914.36 KB |
| NoUnstagedChanges     | FirstCall | 10000        | 131.882 ms |  51.915 ms |  2.8456 ms | 132.718 ms |         - |    6.29 KB |
| NoConflicts           | FirstCall | 10000        |  12.738 ms |   8.842 ms |  0.4847 ms |  12.598 ms |         - |    2.28 KB |
| NoOperationInProgress | FirstCall | 10000        |   3.715 ms |   2.730 ms |  0.1497 ms |   3.775 ms |         - |    3.16 KB |
| NoTrackedIgnoredFiles | FirstCall | 10000        | 189.408 ms |  76.306 ms |  4.1826 ms | 190.003 ms | 1000.0000 | 5611.63 KB |
| NoNameClashes         | FirstCall | 10000        |  41.148 ms |  51.288 ms |  2.8113 ms |  40.876 ms |         - | 5428.99 KB |
| RunAll                | FirstCall | 10000        | 208.851 ms | 169.446 ms |  9.2879 ms | 206.461 ms | 1000.0000 | 6305.16 KB |
| OpenAndRunAll         | FirstCall | 10000        | 225.740 ms |  64.982 ms |  3.5619 ms | 227.607 ms | 1000.0000 | 6308.22 KB |
| Open                  | WarmedUp  | 10000        |   2.417 ms |  15.161 ms |  0.8310 ms |   1.956 ms |         - |    3.05 KB |
| NoUntrackedFiles      | WarmedUp  | 10000        | 145.359 ms |  95.249 ms |  5.2209 ms | 146.897 ms | 1000.0000 | 4914.36 KB |
| NoUnstagedChanges     | WarmedUp  | 10000        | 125.577 ms |  78.053 ms |  4.2784 ms | 127.096 ms |         - |    6.29 KB |
| NoConflicts           | WarmedUp  | 10000        |  12.788 ms |  21.904 ms |  1.2006 ms |  12.858 ms |         - |    2.28 KB |
| NoOperationInProgress | WarmedUp  | 10000        |   2.066 ms |   3.742 ms |  0.2051 ms |   1.973 ms |         - |    3.16 KB |
| NoTrackedIgnoredFiles | WarmedUp  | 10000        | 149.375 ms | 130.565 ms |  7.1567 ms | 149.358 ms | 1000.0000 | 5372.52 KB |
| NoNameClashes         | WarmedUp  | 10000        |  17.568 ms |  36.001 ms |  1.9733 ms |  18.396 ms | 1000.0000 | 5428.99 KB |
| RunAll                | WarmedUp  | 10000        | 161.643 ms | 144.836 ms |  7.9389 ms | 159.628 ms | 1000.0000 | 6305.16 KB |
| OpenAndRunAll         | WarmedUp  | 10000        | 153.378 ms | 113.668 ms |  6.2305 ms | 155.288 ms | 1000.0000 | 6308.22 KB |
