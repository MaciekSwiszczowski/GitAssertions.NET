```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 29.9 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method        | Job       | TrackedFiles | Mean      | Error     | StdDev    | Median    | Gen0      | Gen1      | Gen2     | Allocated   |
|-------------- |---------- |------------- |----------:|----------:|----------:|----------:|----------:|----------:|---------:|------------:|
| **OpenAndRunAll** | **FirstCall** | **200**          |  **97.17 ms** | **13.814 ms** |  **9.137 ms** |  **94.07 ms** |         **-** |         **-** |        **-** |   **268.39 KB** |
| OpenAndRunAll | WarmedUp  | 200          |  14.06 ms |  0.274 ms |  0.282 ms |  13.97 ms |   78.1250 |         - |        - |   268.04 KB |
| **OpenAndRunAll** | **FirstCall** | **10000**        | **427.29 ms** | **19.730 ms** | **13.050 ms** | **423.87 ms** | **1000.0000** |         **-** |        **-** | **12006.45 KB** |
| OpenAndRunAll | WarmedUp  | 10000        | 285.05 ms |  5.614 ms |  5.251 ms | 285.65 ms | 2000.0000 | 1000.0000 | 500.0000 | 12006.93 KB |
