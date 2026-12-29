```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 30.61 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  UnrollFactor=1  

```
| Method | Job       | Repository       | Mean     | Error     | StdDev   | Median   | Gen0       | Gen1      | Gen2      | Allocated |
|------- |---------- |----------------- |---------:|----------:|---------:|---------:|-----------:|----------:|----------:|----------:|
| **RunAll** | **FirstCall** | **dotnet-runtime**   | **15.531 s** | **23.2541 s** | **1.2746 s** | **14.798 s** | **13000.0000** | **7000.0000** | **1000.0000** |  **77.65 MB** |
| RunAll | WarmedUp  | dotnet-runtime   | 14.770 s |  0.4636 s | 0.0254 s | 14.784 s | 14000.0000 | 8000.0000 | 2000.0000 |  78.01 MB |
| **RunAll** | **FirstCall** | **microsoft-vscode** |  **5.381 s** |  **7.4362 s** | **0.4076 s** |  **5.159 s** |  **5000.0000** | **3000.0000** | **1000.0000** |  **29.64 MB** |
| RunAll | WarmedUp  | microsoft-vscode |  5.159 s |  0.8521 s | 0.0467 s |  5.173 s |  5000.0000 | 3000.0000 | 1000.0000 |  29.99 MB |
