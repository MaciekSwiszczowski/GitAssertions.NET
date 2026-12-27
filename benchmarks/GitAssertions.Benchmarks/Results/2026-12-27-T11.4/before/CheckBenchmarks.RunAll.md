```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 19.28 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method | Job       | TrackedFiles | Mean      | Error     | StdDev    | Median    | Gen0      | Gen1      | Allocated   |
|------- |---------- |------------- |----------:|----------:|----------:|----------:|----------:|----------:|------------:|
| **RunAll** | **FirstCall** | **200**          |  **52.93 ms** |  **8.425 ms** |  **5.573 ms** |  **50.77 ms** |         **-** |         **-** |   **364.43 KB** |
| RunAll | WarmedUp  | 200          |  26.27 ms |  0.707 ms |  0.756 ms |  26.07 ms |   93.7500 |         - |    364.2 KB |
| **RunAll** | **FirstCall** | **10000**        | **788.25 ms** | **41.761 ms** | **27.622 ms** | **778.35 ms** | **2000.0000** | **1000.0000** | **16876.23 KB** |
| RunAll | WarmedUp  | 10000        | 731.54 ms | 10.750 ms | 10.056 ms | 727.57 ms | 2000.0000 | 1000.0000 |  16876.2 KB |
