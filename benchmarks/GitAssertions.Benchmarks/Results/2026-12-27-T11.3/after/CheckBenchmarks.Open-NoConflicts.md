```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 28.53 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  MaxIterationCount=20  

```
| Method      | Job       | TrackedFiles | Mean      | Error      | StdDev    | Median    | Allocated |
|------------ |---------- |------------- |----------:|-----------:|----------:|----------:|----------:|
| **Open**        | **FirstCall** | **200**          | **27.247 ms** | **13.3348 ms** | **8.8201 ms** | **23.396 ms** |   **3.04 KB** |
| NoConflicts | FirstCall | 200          |  5.358 ms |  1.2174 ms | 0.8052 ms |  5.109 ms |   2.28 KB |
| Open        | WarmedUp  | 200          |  1.714 ms |  0.0944 ms | 0.1010 ms |  1.679 ms |   3.04 KB |
| NoConflicts | WarmedUp  | 200          |  2.001 ms |  0.0605 ms | 0.0673 ms |  1.989 ms |   2.28 KB |
| **Open**        | **FirstCall** | **10000**        | **22.938 ms** |  **3.1061 ms** | **2.0545 ms** | **22.233 ms** |   **3.05 KB** |
| NoConflicts | FirstCall | 10000        | 13.910 ms |  1.6995 ms | 1.1241 ms | 13.648 ms |   2.28 KB |
| Open        | WarmedUp  | 10000        |  1.689 ms |  0.0639 ms | 0.0736 ms |  1.687 ms |   3.05 KB |
| NoConflicts | WarmedUp  | 10000        | 10.476 ms |  0.3691 ms | 0.3949 ms | 10.401 ms |   2.28 KB |
