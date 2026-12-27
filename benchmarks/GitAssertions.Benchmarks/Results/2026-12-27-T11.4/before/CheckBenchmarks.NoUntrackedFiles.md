```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 18.14 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method           | Job       | TrackedFiles | Mean       | Error     | StdDev    | Median     | Gen0     | Gen1     | Allocated  |
|----------------- |---------- |------------- |-----------:|----------:|----------:|-----------:|---------:|---------:|-----------:|
| **NoUntrackedFiles** | **FirstCall** | **200**          |  **25.496 ms** | **11.606 ms** |  **7.677 ms** |  **23.352 ms** |        **-** |        **-** |  **100.63 KB** |
| NoUntrackedFiles | WarmedUp  | 200          |   9.633 ms |  2.637 ms |  3.037 ms |   9.073 ms |  31.2500 |        - |  100.42 KB |
| **NoUntrackedFiles** | **FirstCall** | **10000**        | **219.286 ms** | **80.298 ms** | **53.112 ms** | **202.481 ms** |        **-** |        **-** | **4492.08 KB** |
| NoUntrackedFiles | WarmedUp  | 10000        | 204.604 ms | 24.524 ms | 28.241 ms | 207.023 ms | 750.0000 | 250.0000 | 4491.95 KB |
