```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
Intel Core i5-10210U CPU 1.60GHz (Max: 2.11GHz), 1 CPU, 8 logical and 4 physical cores
Memory: 63.76 GB Total, 32.14 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  FirstCall : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  WarmedUp  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

EnvironmentVariables=HOME=/no-user-git-config,XDG_CONFIG_HOME=/no-user-git-config,USERPROFILE=/no-user-git-config,HOMEDRIVE=/no-user-git-config,HOMEPATH=/no-user-git-config,APPDATA=/no-user-git-config,LOCALAPPDATA=/no-user-git-config  UnrollFactor=1  

```
| Method | Job       | Repository       | Mean    | Error    | StdDev   | Median  | Gen0      | Gen1      | Gen2      | Allocated |
|------- |---------- |----------------- |--------:|---------:|---------:|--------:|----------:|----------:|----------:|----------:|
| **RunAll** | **FirstCall** | **dotnet-runtime**   | **3.586 s** | **1.4909 s** | **0.0817 s** | **3.573 s** | **7000.0000** | **3000.0000** |         **-** |  **46.75 MB** |
| RunAll | WarmedUp  | dotnet-runtime   | 2.738 s | 0.3910 s | 0.0214 s | 2.734 s | 8000.0000 | 4000.0000 | 2000.0000 |  48.06 MB |
| **RunAll** | **FirstCall** | **microsoft-vscode** | **1.531 s** | **0.3082 s** | **0.0169 s** | **1.527 s** | **2000.0000** | **1000.0000** |         **-** |  **16.64 MB** |
| RunAll | WarmedUp  | microsoft-vscode | 1.377 s | 1.1503 s | 0.0631 s | 1.358 s | 2000.0000 | 1000.0000 |         - |  16.64 MB |
