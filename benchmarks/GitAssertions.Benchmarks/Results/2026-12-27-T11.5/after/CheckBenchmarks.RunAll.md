```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 12.71 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method | Job       | TrackedFiles | Mean      | Error     | StdDev    | Median    | Gen0      | Gen1      | Gen2     | Allocated   |
|------- |---------- |------------- |----------:|----------:|----------:|----------:|----------:|----------:|---------:|------------:|
| **RunAll** | **FirstCall** | **200**          |  **45.01 ms** |  **2.771 ms** |  **1.833 ms** |  **44.59 ms** |         **-** |         **-** |        **-** |    **274.7 KB** |
| RunAll | WarmedUp  | 200          |  12.97 ms |  0.371 ms |  0.427 ms |  12.97 ms |   78.1250 |   15.6250 |        - |   274.27 KB |
| **RunAll** | **FirstCall** | **10000**        | **364.47 ms** | **18.172 ms** | **12.020 ms** | **364.17 ms** | **2000.0000** | **1000.0000** |        **-** | **12593.45 KB** |
| RunAll | WarmedUp  | 10000        | 293.41 ms | 10.212 ms | 11.760 ms | 291.40 ms | 2000.0000 | 1000.0000 | 500.0000 | 12593.85 KB |
