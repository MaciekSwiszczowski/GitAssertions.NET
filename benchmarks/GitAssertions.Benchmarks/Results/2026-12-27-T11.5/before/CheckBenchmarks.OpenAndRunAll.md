```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 12.95 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method        | Job       | TrackedFiles | Mean      | Error     | StdDev    | Median    | Gen0      | Gen1      | Gen2      | Allocated   |
|-------------- |---------- |------------- |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------------:|
| **OpenAndRunAll** | **FirstCall** | **200**          |  **85.38 ms** | **11.407 ms** |  **7.545 ms** |  **82.92 ms** |         **-** |         **-** |         **-** |   **441.43 KB** |
| OpenAndRunAll | WarmedUp  | 200          |  30.04 ms |  0.822 ms |  0.947 ms |  29.96 ms |  125.0000 |         - |         - |   440.89 KB |
| **OpenAndRunAll** | **FirstCall** | **10000**        | **560.32 ms** | **24.575 ms** | **16.255 ms** | **561.66 ms** | **3000.0000** | **2000.0000** | **1000.0000** | **19688.05 KB** |
| OpenAndRunAll | WarmedUp  | 10000        | 482.13 ms | 17.029 ms | 18.928 ms | 477.60 ms | 3000.0000 | 1000.0000 |         - | 19644.58 KB |
