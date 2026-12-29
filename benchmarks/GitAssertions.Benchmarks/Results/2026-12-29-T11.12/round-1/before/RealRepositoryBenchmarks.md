```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 29.37 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  UnrollFactor=1  

```
| Method | Job       | Repository       | Mean     | Error     | StdDev   | Median   | Gen0       | Gen1      | Gen2      | Allocated |
|------- |---------- |----------------- |---------:|----------:|---------:|---------:|-----------:|----------:|----------:|----------:|
| **RunAll** | **FirstCall** | **dotnet-runtime**   | **17.241 s** | **25.9109 s** | **1.4203 s** | **17.618 s** | **13000.0000** | **7000.0000** | **1000.0000** |  **77.65 MB** |
| RunAll | WarmedUp  | dotnet-runtime   | 16.483 s | 17.4658 s | 0.9574 s | 16.483 s | 14000.0000 | 8000.0000 | 2000.0000 |  78.01 MB |
| **RunAll** | **FirstCall** | **microsoft-vscode** |  **5.336 s** |  **1.5661 s** | **0.0858 s** |  **5.375 s** |  **5000.0000** | **3000.0000** | **1000.0000** |  **29.63 MB** |
| RunAll | WarmedUp  | microsoft-vscode |  5.475 s |  0.7732 s | 0.0424 s |  5.467 s |  5000.0000 | 3000.0000 | 1000.0000 |  29.99 MB |
