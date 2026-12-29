```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 29.91 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  UnrollFactor=1  

```
| Method                | Job       | TrackedFiles | Mean       | Error        | StdDev     | Median     | Gen0      | Allocated  |
|---------------------- |---------- |------------- |-----------:|-------------:|-----------:|-----------:|----------:|-----------:|
| **Open**                  | **FirstCall** | **200**          |  **32.542 ms** |   **188.084 ms** | **10.3095 ms** |  **28.596 ms** |         **-** |    **3.04 KB** |
| NoUntrackedFiles      | FirstCall | 200          |  33.981 ms |   213.339 ms | 11.6938 ms |  27.245 ms |         - |  112.62 KB |
| NoUnstagedChanges     | FirstCall | 200          |  25.480 ms |   125.492 ms |  6.8786 ms |  25.138 ms |         - |    6.27 KB |
| NoConflicts           | FirstCall | 200          |   8.412 ms |    59.013 ms |  3.2347 ms |   9.242 ms |         - |    2.28 KB |
| NoOperationInProgress | FirstCall | 200          |   5.153 ms |    13.371 ms |  0.7329 ms |   4.998 ms |         - |    3.15 KB |
| NoTrackedIgnoredFiles | FirstCall | 200          |  62.419 ms |   234.563 ms | 12.8572 ms |  65.973 ms |         - |  134.62 KB |
| NoNameClashes         | FirstCall | 200          |  13.438 ms |    32.261 ms |  1.7683 ms |  12.632 ms |         - |  105.35 KB |
| RunAll                | FirstCall | 200          |  99.338 ms |   140.041 ms |  7.6761 ms | 102.966 ms |         - |  141.77 KB |
| OpenAndRunAll         | FirstCall | 200          |  90.547 ms |   482.749 ms | 26.4611 ms |  75.830 ms |         - |  144.81 KB |
| Open                  | WarmedUp  | 200          |   2.216 ms |     4.342 ms |  0.2380 ms |   2.176 ms |         - |    3.04 KB |
| NoUntrackedFiles      | WarmedUp  | 200          |   7.364 ms |     3.772 ms |  0.2068 ms |   7.463 ms |         - |  112.62 KB |
| NoUnstagedChanges     | WarmedUp  | 200          |   6.940 ms |     6.327 ms |  0.3468 ms |   7.104 ms |         - |    6.27 KB |
| NoConflicts           | WarmedUp  | 200          |   4.516 ms |     3.294 ms |  0.1805 ms |   4.456 ms |         - |    2.28 KB |
| NoOperationInProgress | WarmedUp  | 200          |   2.785 ms |     7.140 ms |  0.3914 ms |   2.729 ms |         - |    3.15 KB |
| NoTrackedIgnoredFiles | WarmedUp  | 200          |   9.757 ms |     8.639 ms |  0.4735 ms |   9.568 ms |         - |  129.81 KB |
| NoNameClashes         | WarmedUp  | 200          |   2.852 ms |     2.913 ms |  0.1596 ms |   2.848 ms |         - |  105.35 KB |
| RunAll                | WarmedUp  | 200          |  10.430 ms |     6.364 ms |  0.3488 ms |  10.229 ms |         - |  161.02 KB |
| OpenAndRunAll         | WarmedUp  | 200          |  15.630 ms |    50.823 ms |  2.7858 ms |  14.120 ms |         - |  140.01 KB |
| **Open**                  | **FirstCall** | **10000**        |  **24.924 ms** |    **42.289 ms** |  **2.3180 ms** |  **24.057 ms** |         **-** |    **3.05 KB** |
| NoUntrackedFiles      | FirstCall | 10000        | 186.184 ms |   556.774 ms | 30.5186 ms | 168.968 ms |         - | 4914.36 KB |
| NoUnstagedChanges     | FirstCall | 10000        | 154.160 ms |    38.423 ms |  2.1061 ms | 154.489 ms |         - |    6.29 KB |
| NoConflicts           | FirstCall | 10000        |  16.689 ms |    91.929 ms |  5.0389 ms |  13.796 ms |         - |    2.28 KB |
| NoOperationInProgress | FirstCall | 10000        |   3.918 ms |     7.188 ms |  0.3940 ms |   3.817 ms |         - |    3.16 KB |
| NoTrackedIgnoredFiles | FirstCall | 10000        | 189.856 ms |    71.279 ms |  3.9070 ms | 191.532 ms | 1000.0000 | 5611.63 KB |
| NoNameClashes         | FirstCall | 10000        |  54.671 ms |   213.859 ms | 11.7223 ms |  52.154 ms |         - | 5428.99 KB |
| RunAll                | FirstCall | 10000        | 213.073 ms |    79.320 ms |  4.3478 ms | 212.022 ms | 1000.0000 | 6305.16 KB |
| OpenAndRunAll         | FirstCall | 10000        | 265.426 ms | 1,001.418 ms | 54.8911 ms | 235.995 ms | 1000.0000 | 6308.24 KB |
| Open                  | WarmedUp  | 10000        |   2.030 ms |     6.144 ms |  0.3368 ms |   1.855 ms |         - |    3.05 KB |
| NoUntrackedFiles      | WarmedUp  | 10000        | 145.169 ms |   158.611 ms |  8.6940 ms | 145.979 ms | 1000.0000 | 4914.36 KB |
| NoUnstagedChanges     | WarmedUp  | 10000        | 196.631 ms |   679.249 ms | 37.2319 ms | 201.444 ms |         - |    6.29 KB |
| NoConflicts           | WarmedUp  | 10000        |  11.987 ms |     1.733 ms |  0.0950 ms |  11.999 ms |         - |    2.28 KB |
| NoOperationInProgress | WarmedUp  | 10000        |   2.752 ms |     8.186 ms |  0.4487 ms |   2.504 ms |         - |    3.16 KB |
| NoTrackedIgnoredFiles | WarmedUp  | 10000        | 192.724 ms |   237.103 ms | 12.9964 ms | 198.494 ms | 1000.0000 | 5372.52 KB |
| NoNameClashes         | WarmedUp  | 10000        |  22.436 ms |    54.957 ms |  3.0124 ms |  22.062 ms | 1000.0000 | 5428.99 KB |
| RunAll                | WarmedUp  | 10000        | 162.768 ms |   288.256 ms | 15.8003 ms | 162.866 ms | 1000.0000 | 6305.16 KB |
| OpenAndRunAll         | WarmedUp  | 10000        | 164.527 ms |    71.482 ms |  3.9182 ms | 165.241 ms | 1000.0000 | 6308.22 KB |
