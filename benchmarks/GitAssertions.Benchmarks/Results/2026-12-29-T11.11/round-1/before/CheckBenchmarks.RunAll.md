```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 29.27 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method | Job       | TrackedFiles | Mean      | Error     | StdDev    | Median    | Gen0      | Gen1      | Gen2     | Allocated   |
|------- |---------- |------------- |----------:|----------:|----------:|----------:|----------:|----------:|---------:|------------:|
| **RunAll** | **FirstCall** | **200**          |  **69.82 ms** |  **5.795 ms** |  **3.833 ms** |  **68.68 ms** |         **-** |         **-** |        **-** |   **265.35 KB** |
| RunAll | WarmedUp  | 200          |  13.20 ms |  0.691 ms |  0.768 ms |  12.96 ms |   78.1250 |   15.6250 |        - |      265 KB |
| **RunAll** | **FirstCall** | **10000**        | **425.44 ms** | **48.395 ms** | **32.010 ms** | **414.52 ms** | **1000.0000** |         **-** |        **-** |  **12003.4 KB** |
| RunAll | WarmedUp  | 10000        | 284.25 ms |  5.426 ms |  5.572 ms | 284.40 ms | 2000.0000 | 1000.0000 | 500.0000 | 12003.88 KB |
