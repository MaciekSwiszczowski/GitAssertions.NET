```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 27.85 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method           | Job       | TrackedFiles | Mean      | Error      | StdDev    | Median    | Gen0      | Gen1      | Allocated   |
|----------------- |---------- |------------- |----------:|-----------:|----------:|----------:|----------:|----------:|------------:|
| **NoUntrackedFiles** | **FirstCall** | **200**          |  **36.31 ms** |   **3.124 ms** |  **2.067 ms** |  **35.95 ms** |         **-** |         **-** |   **182.16 KB** |
| NoUntrackedFiles | WarmedUp  | 200          |  12.25 ms |   3.152 ms |  3.630 ms |  10.56 ms |   46.8750 |         - |   181.82 KB |
| **NoUntrackedFiles** | **FirstCall** | **10000**        | **343.67 ms** | **120.618 ms** | **79.782 ms** | **380.66 ms** | **1000.0000** |         **-** |  **8176.85 KB** |
| NoUntrackedFiles | WarmedUp  | 10000        | 201.71 ms |  23.344 ms | 24.977 ms | 199.66 ms | 2000.0000 | 1000.0000 | 11885.81 KB |
