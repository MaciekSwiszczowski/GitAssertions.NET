```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 18.65 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method                | Job       | TrackedFiles | Mean      | Error     | StdDev    | Median    | Gen0      | Gen1     | Allocated  |
|---------------------- |---------- |------------- |----------:|----------:|----------:|----------:|----------:|---------:|-----------:|
| **NoTrackedIgnoredFiles** | **FirstCall** | **200**          |  **35.02 ms** |  **4.104 ms** |  **2.714 ms** |  **33.89 ms** |         **-** |        **-** |  **163.06 KB** |
| NoTrackedIgnoredFiles | WarmedUp  | 200          |  10.59 ms |  0.909 ms |  1.046 ms |  10.53 ms |   46.8750 |        - |  162.71 KB |
| **NoTrackedIgnoredFiles** | **FirstCall** | **10000**        | **239.15 ms** | **26.332 ms** | **17.417 ms** | **236.25 ms** | **1000.0000** |        **-** | **7337.38 KB** |
| NoTrackedIgnoredFiles | WarmedUp  | 10000        | 182.70 ms |  8.560 ms |  9.858 ms | 182.61 ms | 1000.0000 | 666.6667 | 7337.23 KB |
