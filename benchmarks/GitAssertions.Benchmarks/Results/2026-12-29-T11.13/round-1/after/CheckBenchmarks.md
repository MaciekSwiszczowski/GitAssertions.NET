```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 29.61 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  UnrollFactor=1  

```
| Method                | Job       | TrackedFiles | Mean       | Error      | StdDev     | Median     | Gen0      | Allocated  |
|---------------------- |---------- |------------- |-----------:|-----------:|-----------:|-----------:|----------:|-----------:|
| **Open**                  | **FirstCall** | **200**          |  **24.114 ms** |  **88.258 ms** |  **4.8377 ms** |  **21.355 ms** |         **-** |    **3.04 KB** |
| NoUntrackedFiles      | FirstCall | 200          |  25.588 ms |  20.048 ms |  1.0989 ms |  25.569 ms |         - |  112.59 KB |
| NoUnstagedChanges     | FirstCall | 200          |  17.021 ms |  55.098 ms |  3.0201 ms |  15.355 ms |         - |    6.29 KB |
| NoConflicts           | FirstCall | 200          |   4.617 ms |   9.927 ms |  0.5442 ms |   4.378 ms |         - |    2.28 KB |
| NoOperationInProgress | FirstCall | 200          |   4.631 ms |  31.719 ms |  1.7386 ms |   3.730 ms |         - |    3.15 KB |
| NoTrackedIgnoredFiles | FirstCall | 200          |  41.053 ms |  24.140 ms |  1.3232 ms |  40.553 ms |         - |  134.58 KB |
| NoNameClashes         | FirstCall | 200          |  10.376 ms |  36.684 ms |  2.0108 ms |   9.270 ms |         - |  105.37 KB |
| RunAll                | FirstCall | 200          |  66.193 ms | 209.105 ms | 11.4618 ms |  71.704 ms |         - |  141.82 KB |
| RunAllInOneFolder     | FirstCall | 200          |  67.253 ms | 121.382 ms |  6.6533 ms |  66.385 ms |         - |  202.49 KB |
| OpenAndRunAll         | FirstCall | 200          |  81.799 ms | 175.473 ms |  9.6183 ms |  84.517 ms |         - |  144.86 KB |
| Open                  | WarmedUp  | 200          |   2.064 ms |   2.440 ms |  0.1337 ms |   2.014 ms |         - |    3.04 KB |
| NoUntrackedFiles      | WarmedUp  | 200          |  10.403 ms |   9.572 ms |  0.5247 ms |  10.131 ms |         - |  112.59 KB |
| NoUnstagedChanges     | WarmedUp  | 200          |   6.527 ms |   4.079 ms |  0.2236 ms |   6.542 ms |         - |    6.29 KB |
| NoConflicts           | WarmedUp  | 200          |   2.728 ms |  11.673 ms |  0.6398 ms |   2.405 ms |         - |    2.28 KB |
| NoOperationInProgress | WarmedUp  | 200          |   1.851 ms |   1.656 ms |  0.0908 ms |   1.799 ms |         - |    3.15 KB |
| NoTrackedIgnoredFiles | WarmedUp  | 200          |  10.368 ms |  19.171 ms |  1.0508 ms |  10.618 ms |         - |  129.77 KB |
| NoNameClashes         | WarmedUp  | 200          |   2.753 ms |   6.483 ms |  0.3554 ms |   2.700 ms |         - |  105.37 KB |
| RunAll                | WarmedUp  | 200          |  11.543 ms |  14.500 ms |  0.7948 ms |  11.564 ms |         - |  137.02 KB |
| RunAllInOneFolder     | WarmedUp  | 200          |  18.952 ms |  10.758 ms |  0.5897 ms |  19.157 ms |         - |  188.87 KB |
| OpenAndRunAll         | WarmedUp  | 200          |  24.896 ms |  36.744 ms |  2.0141 ms |  26.033 ms |         - |  140.05 KB |
| **Open**                  | **FirstCall** | **10000**        |  **47.579 ms** |  **35.547 ms** |  **1.9485 ms** |  **48.360 ms** |         **-** |    **3.05 KB** |
| NoUntrackedFiles      | FirstCall | 10000        | 192.240 ms | 191.082 ms | 10.4738 ms | 195.063 ms |         - | 4914.33 KB |
| NoUnstagedChanges     | FirstCall | 10000        | 186.128 ms | 433.383 ms | 23.7552 ms | 180.372 ms |         - |     6.3 KB |
| NoConflicts           | FirstCall | 10000        |  20.183 ms | 134.523 ms |  7.3737 ms |  16.039 ms |         - |    2.28 KB |
| NoOperationInProgress | FirstCall | 10000        |   4.555 ms |  22.785 ms |  1.2489 ms |   4.119 ms |         - |    3.16 KB |
| NoTrackedIgnoredFiles | FirstCall | 10000        | 198.780 ms | 135.487 ms |  7.4265 ms | 199.258 ms | 1000.0000 | 5611.62 KB |
| NoNameClashes         | FirstCall | 10000        |  44.529 ms | 111.998 ms |  6.1390 ms |  40.996 ms |         - | 5429.01 KB |
| RunAll                | FirstCall | 10000        | 218.673 ms | 142.440 ms |  7.8076 ms | 216.161 ms | 1000.0000 | 6305.21 KB |
| RunAllInOneFolder     | FirstCall | 10000        | 123.969 ms | 207.355 ms | 11.3658 ms | 122.018 ms | 1000.0000 | 8835.67 KB |
| OpenAndRunAll         | FirstCall | 10000        | 331.922 ms | 384.781 ms | 21.0911 ms | 327.778 ms | 1000.0000 | 6308.27 KB |
| Open                  | WarmedUp  | 10000        |   2.726 ms |  12.691 ms |  0.6956 ms |   2.457 ms |         - |    3.05 KB |
| NoUntrackedFiles      | WarmedUp  | 10000        | 141.094 ms |  79.052 ms |  4.3331 ms | 142.365 ms | 1000.0000 | 4914.33 KB |
| NoUnstagedChanges     | WarmedUp  | 10000        | 128.643 ms |  52.087 ms |  2.8550 ms | 127.469 ms |         - |     6.3 KB |
| NoConflicts           | WarmedUp  | 10000        |  11.898 ms |   9.750 ms |  0.5344 ms |  11.968 ms |         - |    2.28 KB |
| NoOperationInProgress | WarmedUp  | 10000        |   1.987 ms |   2.825 ms |  0.1548 ms |   1.970 ms |         - |    3.16 KB |
| NoTrackedIgnoredFiles | WarmedUp  | 10000        | 159.068 ms | 259.818 ms | 14.2415 ms | 161.113 ms | 1000.0000 | 5611.81 KB |
| NoNameClashes         | WarmedUp  | 10000        |  19.487 ms |  64.499 ms |  3.5354 ms |  20.091 ms | 1000.0000 | 5429.01 KB |
| RunAll                | WarmedUp  | 10000        | 162.132 ms | 250.412 ms | 13.7259 ms | 164.874 ms | 1000.0000 | 6305.21 KB |
| RunAllInOneFolder     | WarmedUp  | 10000        |  52.431 ms | 202.520 ms | 11.1008 ms |  53.604 ms | 1000.0000 | 8259.58 KB |
| OpenAndRunAll         | WarmedUp  | 10000        | 160.402 ms | 130.059 ms |  7.1290 ms | 160.786 ms | 1000.0000 | 6308.27 KB |
