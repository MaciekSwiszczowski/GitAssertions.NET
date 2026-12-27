```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 17.98 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method           | Job       | TrackedFiles | Mean      | Error     | StdDev    | Median    | Gen0      | Gen1     | Gen2     | Allocated  |
|----------------- |---------- |------------- |----------:|----------:|----------:|----------:|----------:|---------:|---------:|-----------:|
| **NoUntrackedFiles** | **FirstCall** | **200**          |  **32.84 ms** |  **3.555 ms** |  **2.351 ms** |  **31.98 ms** |         **-** |        **-** |        **-** |  **173.68 KB** |
| NoUntrackedFiles | WarmedUp  | 200          |  16.55 ms |  3.906 ms |  4.499 ms |  18.10 ms |   46.8750 |        - |        - |  173.68 KB |
| **NoUntrackedFiles** | **FirstCall** | **10000**        | **256.67 ms** | **42.896 ms** | **28.373 ms** | **248.84 ms** | **1000.0000** |        **-** |        **-** | **7796.95 KB** |
| NoUntrackedFiles | WarmedUp  | 10000        | 224.78 ms | 42.891 ms | 49.393 ms | 215.95 ms | 1000.0000 | 666.6667 | 333.3333 |  7797.2 KB |
