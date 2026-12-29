```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 25.33 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method | Job       | TrackedFiles | Mean      | Error     | StdDev    | Median    | Gen0      | Gen1      | Gen2     | Allocated  |
|------- |---------- |------------- |----------:|----------:|----------:|----------:|----------:|----------:|---------:|-----------:|
| **RunAll** | **FirstCall** | **200**          |  **56.02 ms** |  **6.449 ms** |  **4.266 ms** |  **55.51 ms** |         **-** |         **-** |        **-** |  **201.28 KB** |
| RunAll | WarmedUp  | 200          |  13.79 ms |  0.233 ms |  0.206 ms |  13.79 ms |   62.5000 |   15.6250 |        - |  200.92 KB |
| **RunAll** | **FirstCall** | **10000**        | **387.10 ms** | **46.347 ms** | **30.656 ms** | **378.23 ms** | **1000.0000** |         **-** |        **-** | **9306.95 KB** |
| RunAll | WarmedUp  | 10000        | 307.08 ms |  9.423 ms | 10.851 ms | 306.43 ms | 1500.0000 | 1000.0000 | 500.0000 | 9307.42 KB |
