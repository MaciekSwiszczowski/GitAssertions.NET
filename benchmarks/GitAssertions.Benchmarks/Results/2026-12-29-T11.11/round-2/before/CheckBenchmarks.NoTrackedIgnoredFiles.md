```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 30.5 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method                | Job       | TrackedFiles | Mean       | Error     | StdDev    | Median     | Gen0      | Gen1     | Gen2     | Allocated  |
|---------------------- |---------- |------------- |-----------:|----------:|----------:|-----------:|----------:|---------:|---------:|-----------:|
| **NoTrackedIgnoredFiles** | **FirstCall** | **200**          |  **50.756 ms** | **4.2292 ms** | **2.7973 ms** |  **50.395 ms** |         **-** |        **-** |        **-** |  **170.55 KB** |
| NoTrackedIgnoredFiles | WarmedUp  | 200          |   8.939 ms | 0.2165 ms | 0.2493 ms |   8.981 ms |   46.8750 |        - |        - |  170.27 KB |
| **NoTrackedIgnoredFiles** | **FirstCall** | **10000**        | **237.295 ms** | **8.9410 ms** | **5.9139 ms** | **239.194 ms** | **1000.0000** |        **-** |        **-** | **7642.02 KB** |
| NoTrackedIgnoredFiles | WarmedUp  | 10000        | 162.980 ms | 3.7534 ms | 4.3224 ms | 163.525 ms | 1000.0000 | 750.0000 | 250.0000 | 7642.25 KB |
