```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 18.71 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method                | Job       | TrackedFiles | Mean      | Error      | StdDev    | Median    | Gen0      | Allocated  |
|---------------------- |---------- |------------- |----------:|-----------:|----------:|----------:|----------:|-----------:|
| **NoTrackedIgnoredFiles** | **FirstCall** | **200**          |  **21.92 ms** |   **9.204 ms** |  **6.088 ms** |  **19.60 ms** |         **-** |   **165.8 KB** |
| NoTrackedIgnoredFiles | WarmedUp  | 200          |  12.65 ms |   0.430 ms |  0.495 ms |  12.61 ms |   46.8750 |   165.8 KB |
| **NoTrackedIgnoredFiles** | **FirstCall** | **10000**        | **549.13 ms** | **101.506 ms** | **67.140 ms** | **533.29 ms** | **1000.0000** | **8035.44 KB** |
| NoTrackedIgnoredFiles | WarmedUp  | 10000        | 459.60 ms |   8.864 ms |  8.706 ms | 458.36 ms | 1000.0000 | 8035.44 KB |
