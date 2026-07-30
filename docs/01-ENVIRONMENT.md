# M2 Max Mac에서 C#·WPF 개발환경 구성

## 권장 구성

```text
macOS
└─ Parallels Desktop
   └─ Windows 11 ARM
      ├─ Visual Studio (ARM64)
      ├─ .NET 10 SDK
      ├─ Git
      └─ TCP Light Controller
```

WPF는 .NET의 Windows 데스크톱 UI 기술이므로 macOS에서 네이티브로
실행하거나 XAML 디자이너를 그대로 확인할 수 없습니다. C# 통신 코어와
시뮬레이터는 macOS에서도 실행할 수 있지만, 이번 목표가 입사 후 사용할
WPF 자체이므로 Windows VM을 기준으로 잡습니다.

## 1. Parallels와 Windows 11 ARM

1. Parallels Desktop을 설치합니다.
2. `Windows 11 설치`를 선택해 ARM 버전 VM을 생성합니다.
3. Windows 설치 후 정품 인증을 진행합니다.
4. Parallels Tools가 설치됐는지 확인합니다.

M2 Max 64GB 기준 시작 권장값:

| 항목 | 권장값 |
|---|---:|
| CPU | 8 vCPU |
| Memory | 16GB |
| Disk | 128GB 이상, 동적 할당 |
| Network | 처음에는 Shared Network |

Visual Studio와 시뮬레이터를 동시에 여러 개 띄우거나 향후 100개 연결
부하 시험을 할 때만 메모리를 24GB 정도로 늘립니다. VM에 리소스를 너무
많이 주면 macOS와 VM 양쪽 모두 느려질 수 있습니다.

## 2. Visual Studio 설치

Windows VM에서 ARM64 Visual Studio 설치 프로그램을 실행합니다.

반드시 선택할 워크로드:

- `.NET 데스크톱 개발`

향후 C++ 장비 SDK 또는 OpenGL 연동까지 준비한다면 추가:

- `C++를 사용한 데스크톱 개발`

개별 구성 요소에서 확인할 항목:

- .NET 10 SDK
- Windows 11 SDK
- Git for Windows

개인 학습에는 Visual Studio Community를 사용할 수 있지만, 회사에서의
사용 가능 여부는 조직 규모와 라이선스 조건에 따라 달라질 수 있으므로
입사 후 회사 라이선스 정책을 확인합니다.

## 3. 설치 확인

PowerShell:

```powershell
dotnet --info
git --version
```

`.NET SDKs installed` 항목에 `10.0.x`가 표시되는지 확인합니다.

## 4. 프로젝트 열기

1. 압축을 Windows VM 안의 짧은 경로에 풉니다.
   - 예: `C:\Dev\TcpLightController`
2. `LightController.sln`을 Visual Studio에서 엽니다.
3. 솔루션을 마우스 오른쪽 버튼으로 눌러 `Restore NuGet Packages`를
   실행합니다.
4. `Build Solution`을 실행합니다.
5. Test Explorer에서 전체 테스트를 실행합니다.

Mac 공유 폴더에서도 열 수 있지만, 대규모 솔루션은 Windows VM 내부
디스크가 빌드·Git·파일 감시 측면에서 더 안정적입니다.

## 5. Visual Studio에서 두 프로젝트 동시 시작

1. 솔루션을 마우스 오른쪽 버튼으로 누릅니다.
2. `Configure Startup Projects`를 선택합니다.
3. `Multiple startup projects`를 선택합니다.
4. 다음 두 프로젝트를 `Start`로 설정합니다.
   - `LightController.Simulator`
   - `LightController.Wpf`
5. 시뮬레이터가 먼저 포트를 열 수 있도록 처음에는 각각 실행해도 됩니다.

로컬 시험 시 WPF 화면의 주소는 `127.0.0.1`, 포트는 `5000`입니다.

## 6. 실제 컨트롤러 네트워크

Shared Network(NAT)에서도 VM에서 사내 LAN 장비로 나가는 연결은 대체로
가능합니다. 먼저 다음 명령을 실행합니다.

```powershell
Test-NetConnection 192.168.0.200 -Port 5000
```

접근되지 않고 Mac에서는 접근된다면 Parallels 네트워크를 Bridged로
변경한 뒤 Windows VM에도 컨트롤러와 통신 가능한 IP 대역을 설정합니다.
고정 IP, 서브넷 마스크, 게이트웨이는 회사 또는 장비 네트워크 담당자에게
확인해야 하며 임의로 정하면 안 됩니다.

## 7. 대안 평가

| 선택지 | WPF 실행·UI 확인 | 이번 5일 준비에 대한 판단 |
|---|---|---|
| Parallels + Windows 11 ARM | 가능 | 가장 권장 |
| VMware Fusion + Windows 11 ARM | 가능 | 비용을 줄일 대안, 직접 설정이 더 필요할 수 있음 |
| UTM + Windows 11 ARM | 가능 | 학습은 가능하나 설치·그래픽·통합 편의성이 낮음 |
| macOS + VS Code/Rider만 사용 | WPF 실행 불가 | 통신 코어만 가능하므로 부적합 |
| Avalonia | macOS UI 가능 | WPF를 익힌다는 입사 준비 목적과 다름 |

Avalonia는 좋은 크로스 플랫폼 UI 프레임워크지만, 회사 채용 기술이
WPF라면 지금은 WPF의 XAML, Binding, Command, Dispatcher, 리소스 체계를
Windows에서 직접 확인하는 것이 우선입니다.

