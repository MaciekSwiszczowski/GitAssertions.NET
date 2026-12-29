```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 29.22 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method           | Job       | TrackedFiles | Mean       | Error     | StdDev    | Median     | Gen0      | Gen1     | Gen2     | Allocated  |
|----------------- |---------- |------------- |-----------:|----------:|----------:|-----------:|----------:|---------:|---------:|-----------:|
| **NoUntrackedFiles** | **FirstCall** | **200**          |  **50.448 ms** | **4.5835 ms** | **3.0317 ms** |  **49.607 ms** |         **-** |        **-** |        **-** |  **181.16 KB** |
| NoUntrackedFiles | WarmedUp  | 200          |   9.059 ms | 0.2079 ms | 0.2311 ms |   9.049 ms |   46.8750 |        - |        - |  180.83 KB |
| **NoUntrackedFiles** | **FirstCall** | **10000**        | **238.408 ms** | **7.1082 ms** | **4.7016 ms** | **237.932 ms** | **1000.0000** |        **-** |        **-** | **8101.57 KB** |
| NoUntrackedFiles | WarmedUp  | 10000        | 160.648 ms | 3.1380 ms | 3.0820 ms | 160.476 ms | 1000.0000 | 500.0000 | 250.0000 | 8101.75 KB |
