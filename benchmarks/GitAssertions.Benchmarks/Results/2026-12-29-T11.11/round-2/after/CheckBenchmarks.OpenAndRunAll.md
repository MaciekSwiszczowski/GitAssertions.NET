```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 30.03 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method        | Job       | TrackedFiles | Mean      | Error     | StdDev    | Median    | Gen0      | Gen1     | Allocated  |
|-------------- |---------- |------------- |----------:|----------:|----------:|----------:|----------:|---------:|-----------:|
| **OpenAndRunAll** | **FirstCall** | **200**          |  **72.71 ms** | **12.551 ms** |  **8.302 ms** |  **69.75 ms** |         **-** |        **-** |  **204.32 KB** |
| OpenAndRunAll | WarmedUp  | 200          |  14.20 ms |  0.301 ms |  0.347 ms |  14.14 ms |   62.5000 |        - |  203.96 KB |
| **OpenAndRunAll** | **FirstCall** | **10000**        | **376.17 ms** | **23.639 ms** | **15.635 ms** | **377.63 ms** | **1000.0000** |        **-** |    **9310 KB** |
| OpenAndRunAll | WarmedUp  | 10000        | 281.08 ms |  5.408 ms |  5.311 ms | 280.11 ms | 1000.0000 | 500.0000 | 9309.84 KB |
