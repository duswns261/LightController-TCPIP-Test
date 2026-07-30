# TCP Light Controller

C#과 WPF를 다시 익히면서 TCP/IP 장비 통신의 기본기를 검증하기 위한
학습 프로젝트입니다. 기본 접속 대상은 `192.168.0.200:5000`이며 화면에서
변경할 수 있습니다.

실제 라이트 컨트롤러가 없어도 전체 흐름을 시험할 수 있도록 다음 항목을
한 솔루션에 포함합니다.

- WPF + MVVM 기반 제어 화면
- 비동기 `TcpClient` 통신 코어
- ASCII/CRLF 요청-응답 프로토콜
- 여러 클라이언트를 받을 수 있는 콘솔 시뮬레이터
- 프로토콜·설정·TCP 통합 테스트

## 가장 먼저 알아야 할 점

WPF는 Windows 전용입니다. Apple Silicon Mac에서는 Windows 11 ARM
가상 머신 안에서 Visual Studio와 `.NET 데스크톱 개발` 워크로드를
설치해 실행해야 합니다. 상세한 설치 순서는
[docs/01-ENVIRONMENT.md](docs/01-ENVIRONMENT.md)에 정리되어 있습니다.

이 프로젝트는 현재 LTS인 `.NET 10`을 사용합니다.

## 10분 안에 첫 실행

Windows 11 ARM의 PowerShell에서 저장소 루트로 이동한 뒤 실행합니다.

### 1. 복원·빌드·테스트

```powershell
dotnet restore .\LightController.sln
dotnet build .\LightController.sln -c Debug
dotnet test .\LightController.sln -c Debug --no-build
```

### 2. 라이트 컨트롤러 시뮬레이터 실행

첫 번째 PowerShell 창:

```powershell
dotnet run --project .\src\LightController.Simulator
```

기본적으로 모든 로컬 인터페이스의 `5000` 포트에서 기다립니다.

### 3. WPF 프로그램 실행

두 번째 PowerShell 창:

```powershell
dotnet run --project .\src\LightController.Wpf
```

시뮬레이터와 WPF 앱을 같은 Windows VM에서 실행할 때는 화면의 IP를
`127.0.0.1`로 변경하고 `Connect`를 누릅니다. 이어서 `LIGHT ON`,
`LIGHT OFF`, `QUERY`, `PING`을 차례로 실행합니다.

실제 컨트롤러를 사용할 때만 IP를 `192.168.0.200`으로 되돌립니다.

## 실습용 프로토콜

TCP 자체에는 명령이나 메시지 경계가 없습니다. 이 프로젝트에서는 한
메시지의 끝을 `CRLF`(`\r\n`)로 구분합니다.

| Client 요청 | Controller 응답 | 의미 |
|---|---|---|
| `SET LIGHT ON\r\n` | `OK LIGHT ON\r\n` | 라이트 켜기 |
| `SET LIGHT OFF\r\n` | `OK LIGHT OFF\r\n` | 라이트 끄기 |
| `GET LIGHT\r\n` | `OK LIGHT ON/OFF\r\n` | 현재 상태 조회 |
| `PING\r\n` | `PONG\r\n` | 연결 응답 확인 |
| 잘못된 명령 | `ERR UNKNOWN_COMMAND\r\n` | 명령 오류 |

이 명령은 특정 제조사의 실제 표준이 아니라 학습용 애플리케이션
프로토콜입니다. 현장 적용 전에는 반드시 제조사 통신 매뉴얼에서 인코딩,
프레임 구조, 체크섬, 응답 코드, 타임아웃을 확인해야 합니다.

## 프로젝트 구조

```text
LightController.sln
├─ src
│  ├─ LightController.Core
│  │  ├─ Abstractions       통신 클라이언트 계약
│  │  ├─ Models             연결 설정과 응답 모델
│  │  ├─ Networking         TcpClient 기반 비동기 통신
│  │  └─ Protocols          명령 생성과 응답 해석
│  ├─ LightController.Wpf
│  │  ├─ Infrastructure     MVVM 기반 클래스와 Command
│  │  ├─ Models             화면 로그 모델
│  │  └─ ViewModels         화면 상태와 사용자 명령
│  └─ LightController.Simulator
│     └─ Program.cs         다중 클라이언트 테스트 서버
└─ tests
   └─ LightController.Core.Tests
```

WPF 화면은 소켓을 직접 소유하지 않습니다.

```text
XAML View
  → MainViewModel
    → ILightControllerClient
      → TcpLightControllerClient
        → ILightProtocol
```

따라서 실제 장비 프로토콜이 달라져도 UI를 다시 만들지 않고
`ILightProtocol` 구현과 필요한 전송 계층만 교체할 수 있습니다.

## 구현한 안정성 기준

- UI가 멈추지 않도록 연결·송수신을 비동기로 실행
- 연결 타임아웃 3초, 명령 응답 타임아웃 2초
- 명령별 `SemaphoreSlim` 직렬화로 응답 순서 혼선 방지
- `CRLF` 프레이밍으로 TCP 패킷 분할·병합과 메시지 경계를 분리
- `ReadLineAsync()`가 `null`을 반환하면 원격 종료로 판정
- 명령이 취소되거나 시간 초과되면 늦은 응답 혼선을 막기 위해 연결 종료
- `NoDelay`와 TCP KeepAlive 활성화
- ViewModel과 장비 통신 분리
- 실제 장비 없이 시뮬레이터와 통합 테스트 가능

## 현재 버전에서 의도적으로 제외한 것

다음 항목은 실제 프로토콜과 운영 정책을 먼저 정해야 하므로 첫 버전에는
넣지 않았습니다.

- 자동 재연결 및 지수 백오프
- Heartbeat 주기와 연결 생존 판정 정책
- STX/ETX, 길이 헤더, CRC/LRC
- 명령 ID를 이용한 다중 동시 요청 매칭
- TLS 또는 장비 인증
- 파일 기반 구조화 로그와 로그 보존 정책
- 장비별 상태 머신과 Interlock
- 100대 이상 연결 부하 시험

연결이 끊겼다고 무조건 즉시 재접속하면 장비나 네트워크 장애 때
재접속 폭주가 생길 수 있습니다. 자동 재연결은 최대 재시도, backoff,
jitter, 수동 중지, 알람 정책을 함께 정한 뒤 추가해야 합니다.

## 실제 장비 연결 전 체크

Windows VM 안에서 다음 명령으로 TCP 포트 도달 여부부터 확인합니다.

```powershell
Test-NetConnection 192.168.0.200 -Port 5000
```

결과의 `TcpTestSucceeded`가 `True`여야 합니다. 실패하면 다음을
순서대로 확인합니다.

1. Mac과 컨트롤러가 같은 네트워크 대역인지
2. `192.168.0.200`을 다른 장치가 이미 사용 중인지
3. 컨트롤러의 실제 포트가 `5000`인지
4. Windows 방화벽 또는 회사 보안 프로그램이 차단하는지
5. Parallels의 Shared Network에서 접근되지 않으면 Bridged Network가
   필요한지
6. 컨트롤러가 한 번에 한 클라이언트만 허용하는지

처음부터 PC에 `192.168.0.200`을 강제로 할당하지 마십시오. 이 주소는
컨트롤러 주소이며 중복 IP가 생기면 통신이 불안정해집니다.

## 시뮬레이터 장애 조건 만들기

3초 늦게 응답시켜 클라이언트의 2초 명령 타임아웃을 확인할 수 있습니다.

```powershell
dotnet run --project .\src\LightController.Simulator -- --delay-ms 3000
```

포트를 바꾸려면 다음과 같이 실행합니다.

```powershell
dotnet run --project .\src\LightController.Simulator -- --port 6000
```

## 배포

회사 Windows PC가 일반적인 x64라면:

```powershell
dotnet publish .\src\LightController.Wpf -c Release -r win-x64 --self-contained false
```

Windows ARM용이라면:

```powershell
dotnet publish .\src\LightController.Wpf -c Release -r win-arm64 --self-contained false
```

첫 회사 프로젝트에 합치기 전에는 반드시 회사의 대상 프레임워크,
배포 아키텍처, NuGet 정책, 로깅 규칙, 기존 공통 통신 모듈을 먼저
확인해야 합니다.

