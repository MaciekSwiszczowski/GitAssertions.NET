```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 30.02 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method           | Job       | TrackedFiles | Mean       | Error     | StdDev    | Median     | Gen0      | Gen1     | Gen2     | Allocated  |
|----------------- |---------- |------------- |-----------:|----------:|----------:|-----------:|----------:|---------:|---------:|-----------:|
| **NoUntrackedFiles** | **FirstCall** | **200**          |  **40.381 ms** | **4.7499 ms** | **3.1418 ms** |  **39.122 ms** |         **-** |        **-** |        **-** |  **182.16 KB** |
| NoUntrackedFiles | WarmedUp  | 200          |   8.988 ms | 0.2146 ms | 0.2386 ms |   9.001 ms |   46.8750 |        - |        - |  181.82 KB |
| **NoUntrackedFiles** | **FirstCall** | **10000**        | **208.901 ms** | **7.1791 ms** | **4.7485 ms** | **209.296 ms** | **1000.0000** |        **-** |        **-** | **8176.85 KB** |
| NoUntrackedFiles | WarmedUp  | 10000        | 164.712 ms | 3.6653 ms | 4.2210 ms | 164.989 ms | 1333.3333 | 666.6667 | 333.3333 | 8177.14 KB |
