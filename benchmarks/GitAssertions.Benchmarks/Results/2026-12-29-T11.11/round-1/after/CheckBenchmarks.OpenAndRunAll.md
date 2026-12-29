```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 27.75 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method        | Job       | TrackedFiles | Mean      | Error     | StdDev   | Median    | Gen0      | Gen1     | Allocated  |
|-------------- |---------- |------------- |----------:|----------:|---------:|----------:|----------:|---------:|-----------:|
| **OpenAndRunAll** | **FirstCall** | **200**          |  **72.59 ms** | **11.256 ms** | **7.445 ms** |  **69.71 ms** |         **-** |        **-** |  **204.32 KB** |
| OpenAndRunAll | WarmedUp  | 200          |  15.04 ms |  1.046 ms | 1.204 ms |  14.57 ms |   62.5000 |        - |  203.97 KB |
| **OpenAndRunAll** | **FirstCall** | **10000**        | **363.36 ms** | **12.996 ms** | **8.596 ms** | **362.76 ms** | **1000.0000** |        **-** |    **9310 KB** |
| OpenAndRunAll | WarmedUp  | 10000        | 281.48 ms |  7.251 ms | 8.350 ms | 279.88 ms | 1000.0000 | 500.0000 | 9309.84 KB |
