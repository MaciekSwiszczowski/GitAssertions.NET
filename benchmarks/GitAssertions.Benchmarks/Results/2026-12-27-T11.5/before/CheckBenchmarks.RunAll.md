```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 12.78 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method | Job       | TrackedFiles | Mean      | Error     | StdDev    | Median    | Gen0      | Gen1      | Allocated   |
|------- |---------- |------------- |----------:|----------:|----------:|----------:|----------:|----------:|------------:|
| **RunAll** | **FirstCall** | **200**          |  **70.50 ms** | **10.081 ms** |  **6.668 ms** |  **69.21 ms** |         **-** |         **-** |   **442.39 KB** |
| RunAll | WarmedUp  | 200          |  29.30 ms |  0.527 ms |  0.493 ms |  29.26 ms |  125.0000 |         - |   437.53 KB |
| **RunAll** | **FirstCall** | **10000**        | **575.38 ms** | **19.732 ms** | **13.051 ms** | **578.59 ms** | **3000.0000** | **1000.0000** | **20306.84 KB** |
| RunAll | WarmedUp  | 10000        | 576.40 ms | 42.282 ms | 46.996 ms | 599.01 ms | 3000.0000 | 1000.0000 | 19641.06 KB |
