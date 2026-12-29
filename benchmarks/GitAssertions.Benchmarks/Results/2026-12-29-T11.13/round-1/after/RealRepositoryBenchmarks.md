```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 29.61 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  UnrollFactor=1  

```
| Method            | Job       | Repository       | Mean       | Error       | StdDev    | Median     | Gen0       | Gen1      | Gen2      | Allocated |
|------------------ |---------- |----------------- |-----------:|------------:|----------:|-----------:|-----------:|----------:|----------:|----------:|
| **RunAll**            | **FirstCall** | **dotnet-runtime**   | **3,407.1 ms** | **1,162.02 ms** |  **63.69 ms** | **3,425.6 ms** |  **7000.0000** | **3000.0000** |         **-** |  **46.73 MB** |
| RunAllInOneFolder | FirstCall | dotnet-runtime   |   483.1 ms |    42.32 ms |   2.32 ms |   484.3 ms | 11000.0000 | 5000.0000 | 1000.0000 |  58.72 MB |
| RunAll            | WarmedUp  | dotnet-runtime   | 2,721.0 ms |   404.58 ms |  22.18 ms | 2,715.1 ms |  8000.0000 | 4000.0000 | 2000.0000 |  48.06 MB |
| RunAllInOneFolder | WarmedUp  | dotnet-runtime   |   319.1 ms |   182.97 ms |  10.03 ms |   321.5 ms | 10000.0000 | 6000.0000 | 2000.0000 |  52.54 MB |
| **RunAll**            | **FirstCall** | **microsoft-vscode** | **1,539.0 ms** | **1,217.81 ms** |  **66.75 ms** | **1,509.1 ms** |  **2000.0000** | **1000.0000** |         **-** |  **16.64 MB** |
| RunAllInOneFolder | FirstCall | microsoft-vscode |   267.4 ms |   118.10 ms |   6.47 ms |   268.2 ms |  3000.0000 | 1000.0000 |         - |  20.59 MB |
| RunAll            | WarmedUp  | microsoft-vscode | 1,491.7 ms | 1,854.38 ms | 101.65 ms | 1,518.7 ms |  2000.0000 | 1000.0000 |         - |  16.64 MB |
| RunAllInOneFolder | WarmedUp  | microsoft-vscode |   188.6 ms |   212.82 ms |  11.67 ms |   186.6 ms |  3000.0000 | 1000.0000 |         - |  19.39 MB |
