```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 30.05 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method        | Job       | TrackedFiles | Mean      | Error     | StdDev    | Median    | Gen0      | Gen1      | Gen2     | Allocated   |
|-------------- |---------- |------------- |----------:|----------:|----------:|----------:|----------:|----------:|---------:|------------:|
| **OpenAndRunAll** | **FirstCall** | **200**          |  **97.88 ms** | **17.975 ms** | **11.889 ms** |  **91.56 ms** |         **-** |         **-** |        **-** |   **268.39 KB** |
| OpenAndRunAll | WarmedUp  | 200          |  14.40 ms |  0.280 ms |  0.262 ms |  14.41 ms |   78.1250 |         - |        - |   268.04 KB |
| **OpenAndRunAll** | **FirstCall** | **10000**        | **417.59 ms** | **12.021 ms** |  **7.951 ms** | **414.48 ms** | **1000.0000** |         **-** |        **-** | **12006.45 KB** |
| OpenAndRunAll | WarmedUp  | 10000        | 292.70 ms |  6.754 ms |  7.507 ms | 292.94 ms | 2000.0000 | 1000.0000 | 500.0000 | 12006.93 KB |
