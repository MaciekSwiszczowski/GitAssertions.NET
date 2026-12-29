```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 33.23 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  UnrollFactor=1  

```
| Method            | Job       | Repository       | Mean       | Error      | StdDev    | Median     | Gen0       | Gen1      | Gen2      | Allocated |
|------------------ |---------- |----------------- |-----------:|-----------:|----------:|-----------:|-----------:|----------:|----------:|----------:|
| **RunAll**            | **FirstCall** | **dotnet-runtime**   | **3,660.9 ms** | **5,916.8 ms** | **324.32 ms** | **3,573.1 ms** |  **7000.0000** | **3000.0000** |         **-** |  **46.73 MB** |
| RunAllInOneFolder | FirstCall | dotnet-runtime   |   524.4 ms |   355.1 ms |  19.47 ms |   519.1 ms | 11000.0000 | 5000.0000 | 1000.0000 |  58.72 MB |
| RunAll            | WarmedUp  | dotnet-runtime   | 2,881.9 ms | 3,269.3 ms | 179.20 ms | 2,809.0 ms |  8000.0000 | 4000.0000 | 2000.0000 |  48.06 MB |
| RunAllInOneFolder | WarmedUp  | dotnet-runtime   |   347.9 ms |   314.8 ms |  17.26 ms |   347.8 ms | 10000.0000 | 6000.0000 | 2000.0000 |  52.54 MB |
| **RunAll**            | **FirstCall** | **microsoft-vscode** | **1,673.7 ms** | **2,226.4 ms** | **122.04 ms** | **1,672.9 ms** |  **2000.0000** | **1000.0000** |         **-** |  **16.64 MB** |
| RunAllInOneFolder | FirstCall | microsoft-vscode |   274.4 ms |   118.4 ms |   6.49 ms |   276.7 ms |  3000.0000 | 1000.0000 |         - |  20.59 MB |
| RunAll            | WarmedUp  | microsoft-vscode | 1,427.4 ms | 1,905.6 ms | 104.45 ms | 1,380.9 ms |  2000.0000 | 1000.0000 |         - |  16.64 MB |
| RunAllInOneFolder | WarmedUp  | microsoft-vscode |   201.0 ms |   330.8 ms |  18.13 ms |   209.5 ms |  3000.0000 | 1000.0000 |         - |  19.39 MB |
