```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 29.13 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method                | Job       | TrackedFiles | Mean       | Error      | StdDev     | Median     | Gen0      | Gen1      | Gen2     | Allocated  |
|---------------------- |---------- |------------- |-----------:|-----------:|-----------:|-----------:|----------:|----------:|---------:|-----------:|
| **NoTrackedIgnoredFiles** | **FirstCall** | **200**          |  **40.799 ms** | **16.8379 ms** | **11.1372 ms** |  **35.907 ms** |         **-** |         **-** |        **-** |  **182.44 KB** |
| NoTrackedIgnoredFiles | WarmedUp  | 200          |   9.658 ms |  0.7742 ms |  0.8606 ms |   9.267 ms |   46.8750 |         - |        - |  182.15 KB |
| **NoTrackedIgnoredFiles** | **FirstCall** | **10000**        | **210.259 ms** |  **6.6491 ms** |  **4.3980 ms** | **209.791 ms** | **1000.0000** |         **-** |        **-** | **8177.13 KB** |
| NoTrackedIgnoredFiles | WarmedUp  | 10000        | 163.607 ms |  5.2048 ms |  5.7851 ms | 161.379 ms | 1250.0000 | 1000.0000 | 250.0000 | 8177.37 KB |
