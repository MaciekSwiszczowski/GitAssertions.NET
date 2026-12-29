```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 29.72 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method        | Job       | TrackedFiles | Mean      | Error     | StdDev    | Median    | Gen0      | Gen1     | Gen2     | Allocated  |
|-------------- |---------- |------------- |----------:|----------:|----------:|----------:|----------:|---------:|---------:|-----------:|
| **NoNameClashes** | **FirstCall** | **200**          | **17.878 ms** | **1.1017 ms** | **0.7287 ms** | **17.639 ms** |         **-** |        **-** |        **-** |  **167.11 KB** |
| NoNameClashes | WarmedUp  | 200          |  2.081 ms | 0.0670 ms | 0.0745 ms |  2.048 ms |   50.7813 |        - |        - |  167.07 KB |
| **NoNameClashes** | **FirstCall** | **10000**        | **54.708 ms** | **1.2553 ms** | **0.8303 ms** | **54.873 ms** | **1000.0000** |        **-** |        **-** | **8179.58 KB** |
| NoNameClashes | WarmedUp  | 10000        | 22.924 ms | 1.7930 ms | 2.0648 ms | 21.900 ms | 1250.0000 | 968.7500 | 437.5000 | 8179.95 KB |
