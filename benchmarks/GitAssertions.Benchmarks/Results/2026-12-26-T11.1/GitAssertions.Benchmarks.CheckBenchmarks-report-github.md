```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 21.71 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method                | Job       | TrackedFiles | Mean       | Error       | StdDev      | Median     | Gen0      | Gen1     | Allocated   |
|---------------------- |---------- |------------- |-----------:|------------:|------------:|-----------:|----------:|---------:|------------:|
| **Open**                  | **FirstCall** | **200**          |  **26.533 ms** |   **7.3683 ms** |   **4.8737 ms** |  **24.967 ms** |         **-** |        **-** |      **3.5 KB** |
| NoUntrackedFiles      | FirstCall | 200          |  14.532 ms |   5.1728 ms |   3.4215 ms |  13.373 ms |         - |        - |     3.96 KB |
| NoUnstagedChanges     | FirstCall | 200          |  16.191 ms |   5.8373 ms |   3.8610 ms |  13.896 ms |         - |        - |     4.03 KB |
| NoConflicts           | FirstCall | 200          |   6.515 ms |   0.4538 ms |   0.3001 ms |   6.508 ms |         - |        - |    90.48 KB |
| NoOperationInProgress | FirstCall | 200          |   3.744 ms |   0.3896 ms |   0.2577 ms |   3.804 ms |         - |        - |     3.15 KB |
| NoTrackedIgnoredFiles | FirstCall | 200          | 184.125 ms | 779.8100 ms | 515.7961 ms |  21.079 ms |         - |        - |   127.11 KB |
| RunAll                | FirstCall | 200          |  47.386 ms |  12.8049 ms |   8.4696 ms |  42.989 ms |         - |        - |   229.08 KB |
| OpenAndRunAll         | FirstCall | 200          |  91.218 ms |  36.3087 ms |  24.0159 ms |  82.104 ms |         - |        - |   232.58 KB |
| Open                  | WarmedUp  | 200          |   3.110 ms |   0.0534 ms |   0.0446 ms |   3.099 ms |         - |        - |      3.5 KB |
| NoUntrackedFiles      | WarmedUp  | 200          |   5.494 ms |   0.0714 ms |   0.0668 ms |   5.486 ms |         - |        - |     3.96 KB |
| NoUnstagedChanges     | WarmedUp  | 200          |   5.451 ms |   0.0905 ms |   0.0847 ms |   5.420 ms |         - |        - |     4.03 KB |
| NoConflicts           | WarmedUp  | 200          |   1.970 ms |   0.0315 ms |   0.0294 ms |   1.967 ms |   27.3438 |        - |    90.44 KB |
| NoOperationInProgress | WarmedUp  | 200          |   1.619 ms |   0.0288 ms |   0.0269 ms |   1.617 ms |         - |        - |     3.15 KB |
| NoTrackedIgnoredFiles | WarmedUp  | 200          |  10.625 ms |   0.1962 ms |   0.1835 ms |  10.635 ms |   31.2500 |        - |   127.11 KB |
| RunAll                | WarmedUp  | 200          |  25.132 ms |   0.2793 ms |   0.2613 ms |  25.185 ms |   62.5000 |        - |   229.04 KB |
| OpenAndRunAll         | WarmedUp  | 200          |  28.965 ms |   0.7349 ms |   0.8168 ms |  28.727 ms |   62.5000 |        - |   232.54 KB |
| **Open**                  | **FirstCall** | **10000**        |  **24.343 ms** |   **0.9081 ms** |   **0.6007 ms** |  **24.159 ms** |         **-** |        **-** |     **3.52 KB** |
| NoUntrackedFiles      | FirstCall | 10000        | 134.325 ms |   9.0063 ms |   5.9571 ms | 132.083 ms |         - |        - |     3.96 KB |
| NoUnstagedChanges     | FirstCall | 10000        | 139.254 ms |  13.8735 ms |   9.1765 ms | 136.047 ms |         - |        - |     4.03 KB |
| NoConflicts           | FirstCall | 10000        |  30.603 ms |   3.0182 ms |   1.9964 ms |  29.949 ms |         - |        - |  4341.16 KB |
| NoOperationInProgress | FirstCall | 10000        |   3.661 ms |   0.2920 ms |   0.1932 ms |   3.603 ms |         - |        - |     3.16 KB |
| NoTrackedIgnoredFiles | FirstCall | 10000        | 467.022 ms |  84.6588 ms |  55.9965 ms | 449.906 ms | 1000.0000 |        - |  6024.46 KB |
| RunAll                | FirstCall | 10000        | 725.998 ms |  29.5156 ms |  19.5228 ms | 719.514 ms | 1000.0000 |        - | 10377.13 KB |
| OpenAndRunAll         | FirstCall | 10000        | 749.361 ms |   9.9773 ms |   6.5994 ms | 749.024 ms | 1000.0000 |        - | 10380.65 KB |
| Open                  | WarmedUp  | 10000        |   3.184 ms |   0.0927 ms |   0.1031 ms |   3.176 ms |         - |        - |     3.52 KB |
| NoUntrackedFiles      | WarmedUp  | 10000        | 124.762 ms |   2.1408 ms |   1.7877 ms | 125.605 ms |         - |        - |     3.96 KB |
| NoUnstagedChanges     | WarmedUp  | 10000        | 126.006 ms |   1.7191 ms |   1.5239 ms | 126.222 ms |         - |        - |     4.03 KB |
| NoConflicts           | WarmedUp  | 10000        |  13.161 ms |   0.2558 ms |   0.2627 ms |  13.103 ms |  734.3750 | 656.2500 |  4341.13 KB |
| NoOperationInProgress | WarmedUp  | 10000        |   1.606 ms |   0.0229 ms |   0.0214 ms |   1.610 ms |         - |        - |     3.16 KB |
| NoTrackedIgnoredFiles | WarmedUp  | 10000        | 413.972 ms |   5.0673 ms |   4.4920 ms | 413.902 ms | 1000.0000 |        - |  6024.46 KB |
| RunAll                | WarmedUp  | 10000        | 696.450 ms |  12.3782 ms |  11.5786 ms | 699.881 ms | 1000.0000 |        - | 10377.13 KB |
| OpenAndRunAll         | WarmedUp  | 10000        | 690.952 ms |  13.2664 ms |  12.4094 ms | 687.324 ms | 1000.0000 |        - | 10380.65 KB |
