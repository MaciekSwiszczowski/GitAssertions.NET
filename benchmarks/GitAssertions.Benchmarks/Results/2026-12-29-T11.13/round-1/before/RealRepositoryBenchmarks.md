```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 31.23 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  UnrollFactor=1  

```
| Method | Job       | Repository       | Mean    | Error   | StdDev   | Median  | Gen0      | Gen1      | Gen2      | Allocated |
|------- |---------- |----------------- |--------:|--------:|---------:|--------:|----------:|----------:|----------:|----------:|
| **RunAll** | **FirstCall** | **dotnet-runtime**   | **3.495 s** | **1.683 s** | **0.0922 s** | **3.470 s** | **7000.0000** | **3000.0000** |         **-** |  **46.75 MB** |
| RunAll | WarmedUp  | dotnet-runtime   | 3.898 s | 6.518 s | 0.3573 s | 3.788 s | 8000.0000 | 4000.0000 | 2000.0000 |  48.06 MB |
| **RunAll** | **FirstCall** | **microsoft-vscode** | **1.912 s** | **2.665 s** | **0.1461 s** | **1.915 s** | **2000.0000** | **1000.0000** |         **-** |  **16.64 MB** |
| RunAll | WarmedUp  | microsoft-vscode | 1.403 s | 1.183 s | 0.0648 s | 1.395 s | 2000.0000 | 1000.0000 |         - |  16.64 MB |
