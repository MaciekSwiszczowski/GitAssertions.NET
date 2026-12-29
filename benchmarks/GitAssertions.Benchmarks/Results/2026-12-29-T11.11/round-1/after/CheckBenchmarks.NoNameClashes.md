```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 29.86 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method        | Job       | TrackedFiles | Mean      | Error     | StdDev    | Median    | Gen0     | Gen1     | Gen2     | Allocated  |
|-------------- |---------- |------------- |----------:|----------:|----------:|----------:|---------:|---------:|---------:|-----------:|
| **NoNameClashes** | **FirstCall** | **200**          |  **9.633 ms** | **1.5876 ms** | **1.0501 ms** |  **9.239 ms** |        **-** |        **-** |        **-** |  **104.34 KB** |
| NoNameClashes | WarmedUp  | 200          |  2.022 ms | 0.0376 ms | 0.0352 ms |  2.036 ms |  31.2500 |   3.9063 |        - |   104.3 KB |
| **NoNameClashes** | **FirstCall** | **10000**        | **39.109 ms** | **1.2570 ms** | **0.8314 ms** | **39.219 ms** |        **-** |        **-** |        **-** | **5427.96 KB** |
| NoNameClashes | WarmedUp  | 10000        | 19.230 ms | 1.4794 ms | 1.5829 ms | 18.625 ms | 781.2500 | 562.5000 | 218.7500 | 5428.13 KB |
