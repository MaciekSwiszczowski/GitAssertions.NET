```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 29.32 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method | Job       | TrackedFiles | Mean      | Error     | StdDev   | Median    | Gen0      | Gen1      | Gen2     | Allocated  |
|------- |---------- |------------- |----------:|----------:|---------:|----------:|----------:|----------:|---------:|-----------:|
| **RunAll** | **FirstCall** | **200**          |  **48.49 ms** |  **3.264 ms** | **2.159 ms** |  **47.70 ms** |         **-** |         **-** |        **-** |  **201.28 KB** |
| RunAll | WarmedUp  | 200          |  12.70 ms |  0.245 ms | 0.262 ms |  12.71 ms |   62.5000 |   15.6250 |        - |  200.92 KB |
| **RunAll** | **FirstCall** | **10000**        | **350.22 ms** | **10.122 ms** | **6.695 ms** | **350.29 ms** | **1000.0000** |         **-** |        **-** | **9330.99 KB** |
| RunAll | WarmedUp  | 10000        | 283.90 ms |  7.823 ms | 8.034 ms | 284.79 ms | 1500.0000 | 1000.0000 | 500.0000 | 9307.42 KB |
