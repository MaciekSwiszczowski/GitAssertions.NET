```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 19.33 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method | Job       | TrackedFiles | Mean      | Error     | StdDev    | Median    | Gen0      | Gen1      | Gen2      | Allocated   |
|------- |---------- |------------- |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------------:|
| **RunAll** | **FirstCall** | **200**          |  **58.08 ms** |  **2.933 ms** |  **1.940 ms** |  **56.99 ms** |         **-** |         **-** |         **-** |   **434.53 KB** |
| RunAll | WarmedUp  | 200          |  27.81 ms |  0.893 ms |  0.992 ms |  27.49 ms |  125.0000 |         - |         - |   433.99 KB |
| **RunAll** | **FirstCall** | **10000**        | **539.78 ms** | **41.267 ms** | **27.295 ms** | **529.52 ms** | **3000.0000** | **2000.0000** | **1000.0000** | **19526.52 KB** |
| RunAll | WarmedUp  | 10000        | 473.36 ms |  9.130 ms |  8.540 ms | 470.07 ms | 3000.0000 | 1000.0000 |         - | 19483.26 KB |
