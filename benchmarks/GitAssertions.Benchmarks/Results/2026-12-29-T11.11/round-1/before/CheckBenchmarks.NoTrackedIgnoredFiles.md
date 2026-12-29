```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 29.9 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method                | Job       | TrackedFiles | Mean       | Error     | StdDev    | Median     | Gen0      | Gen1     | Gen2     | Allocated  |
|---------------------- |---------- |------------- |-----------:|----------:|----------:|-----------:|----------:|---------:|---------:|-----------:|
| **NoTrackedIgnoredFiles** | **FirstCall** | **200**          |  **50.109 ms** | **2.8140 ms** | **1.8613 ms** |  **49.623 ms** |         **-** |        **-** |        **-** |  **170.55 KB** |
| NoTrackedIgnoredFiles | WarmedUp  | 200          |   8.986 ms | 0.2196 ms | 0.2529 ms |   9.046 ms |   46.8750 |        - |        - |  170.27 KB |
| **NoTrackedIgnoredFiles** | **FirstCall** | **10000**        | **237.199 ms** | **8.0182 ms** | **5.3035 ms** | **236.841 ms** | **1000.0000** |        **-** |        **-** | **7642.02 KB** |
| NoTrackedIgnoredFiles | WarmedUp  | 10000        | 160.874 ms | 3.1618 ms | 3.3831 ms | 161.939 ms | 1000.0000 | 666.6667 | 333.3333 | 7642.36 KB |
