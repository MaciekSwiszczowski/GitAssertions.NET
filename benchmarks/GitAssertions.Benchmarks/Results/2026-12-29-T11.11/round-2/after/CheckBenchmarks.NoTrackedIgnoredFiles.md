```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 30.34 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method                | Job       | TrackedFiles | Mean       | Error      | StdDev    | Median     | Gen0      | Gen1      | Gen2     | Allocated  |
|---------------------- |---------- |------------- |-----------:|-----------:|----------:|-----------:|----------:|----------:|---------:|-----------:|
| **NoTrackedIgnoredFiles** | **FirstCall** | **200**          |  **36.377 ms** |  **4.1845 ms** | **2.7678 ms** |  **35.556 ms** |         **-** |         **-** |        **-** |  **182.44 KB** |
| NoTrackedIgnoredFiles | WarmedUp  | 200          |   8.890 ms |  0.2220 ms | 0.2556 ms |   8.816 ms |   46.8750 |         - |        - |  182.15 KB |
| **NoTrackedIgnoredFiles** | **FirstCall** | **10000**        | **211.209 ms** | **13.0920 ms** | **8.6595 ms** | **211.554 ms** | **1000.0000** |         **-** |        **-** | **8177.13 KB** |
| NoTrackedIgnoredFiles | WarmedUp  | 10000        | 163.665 ms |  4.5150 ms | 4.6365 ms | 163.725 ms | 1250.0000 | 1000.0000 | 250.0000 | 8177.37 KB |
