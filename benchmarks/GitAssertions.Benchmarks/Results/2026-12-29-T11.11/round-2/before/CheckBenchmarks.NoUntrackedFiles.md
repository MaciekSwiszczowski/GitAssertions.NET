```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 30.22 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method           | Job       | TrackedFiles | Mean       | Error      | StdDev     | Median     | Gen0      | Gen1     | Gen2     | Allocated  |
|----------------- |---------- |------------- |-----------:|-----------:|-----------:|-----------:|----------:|---------:|---------:|-----------:|
| **NoUntrackedFiles** | **FirstCall** | **200**          |  **52.907 ms** |  **7.4712 ms** |  **4.9417 ms** |  **51.778 ms** |         **-** |        **-** |        **-** |  **181.16 KB** |
| NoUntrackedFiles | WarmedUp  | 200          |   9.043 ms |  0.2911 ms |  0.3353 ms |   9.039 ms |   46.8750 |        - |        - |  180.83 KB |
| **NoUntrackedFiles** | **FirstCall** | **10000**        | **240.448 ms** | **12.9817 ms** |  **8.5866 ms** | **238.569 ms** | **1000.0000** |        **-** |        **-** | **8101.57 KB** |
| NoUntrackedFiles | WarmedUp  | 10000        | 166.067 ms | 10.8835 ms | 11.6453 ms | 161.096 ms | 1000.0000 | 500.0000 | 250.0000 | 8101.75 KB |
