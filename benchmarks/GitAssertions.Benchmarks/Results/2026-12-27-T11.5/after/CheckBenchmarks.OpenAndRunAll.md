```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 17.68 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method        | Job       | TrackedFiles | Mean      | Error     | StdDev    | Median    | Gen0      | Gen1      | Gen2     | Allocated   |
|-------------- |---------- |------------- |----------:|----------:|----------:|----------:|----------:|----------:|---------:|------------:|
| **OpenAndRunAll** | **FirstCall** | **200**          |  **73.26 ms** | **17.716 ms** | **11.718 ms** |  **67.75 ms** |         **-** |         **-** |        **-** |    **278.2 KB** |
| OpenAndRunAll | WarmedUp  | 200          |  18.59 ms |  0.744 ms |  0.796 ms |  18.59 ms |   62.5000 |         - |        - |   277.77 KB |
| **OpenAndRunAll** | **FirstCall** | **10000**        | **411.17 ms** | **63.064 ms** | **41.713 ms** | **400.16 ms** | **2000.0000** | **1000.0000** |        **-** | **12596.99 KB** |
| OpenAndRunAll | WarmedUp  | 10000        | 363.00 ms | 79.192 ms | 91.198 ms | 310.81 ms | 2000.0000 | 1000.0000 | 500.0000 | 12597.37 KB |
