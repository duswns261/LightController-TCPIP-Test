# 출근 전 5일 현실적인 복습 계획

5일 안에 TCP, Serial, SECS/GEM, MQTT를 모두 현업 완성도로 새로 구현하는
것은 불가능합니다. 목표를 “기억 회복 + 공통 설계 기반 + 설명 가능한
동작 증거”로 잡으면 출근 후 빠르게 적응할 수 있습니다.

## Day 1 — 환경과 TCP 기본

- Windows 11 ARM, Visual Studio, .NET 10 설치
- 솔루션 빌드와 테스트 통과
- 시뮬레이터와 WPF 앱 연결
- ON/OFF/상태 조회/PING 확인
- `TcpClient`, `NetworkStream`, CRLF 프레이밍 코드 직접 읽기
- 시뮬레이터 중지, 포트 변경, 3초 지연으로 오류 재현

완료 기준:

- 정상 로그와 timeout 로그를 직접 설명할 수 있음
- “TCP packet과 application message가 왜 다른가” 설명 가능

## Day 2 — TCP 장애 대응과 WPF/MVVM

- 랜 케이블 단절에 해당하는 시뮬레이터 강제 종료 시험
- Connect/Command timeout 값 변경 시험
- 로그 파일 저장 추가
- reconnect backoff 설계 문서 작성
- XAML Binding, `INotifyPropertyChanged`, `ICommand` 흐름 추적
- ViewModel 테스트 2개 추가

완료 기준:

- UI 코드와 장비 통신 코드의 분리 이유 설명 가능
- 지연 응답을 다음 명령 응답으로 오인하는 문제 설명 가능

## Day 3 — RS-232/Serial

- `ISerialConnection`과 `ITcpConnection`의 공통점·차이 표 작성
- 가상 COM 포트 쌍 또는 USB-Serial 장치 준비
- Baud rate, Data bits, Parity, Stop bits, Flow control 설정 화면
- ASCII/CRLF echo simulator와 송수신 로그
- 포트 분리·재연결·불완전 frame 시험

완료 기준:

- RS-232는 프로토콜 이름이 아니라 물리·전기적 규격이라는 점 설명 가능
- SerialPort의 이벤트 수신과 프레임 조립을 분리

## Day 4 — MQTT

- 로컬 MQTT broker 준비
- `factory/light/01/command`, `factory/light/01/state` topic 정의
- QoS 0/1 차이, retained message, Last Will 시험
- WPF 화면에서 publish/subscribe
- TCP 직접 연결 방식과 broker 중계 방식 비교

완료 기준:

- QoS가 업무 처리 exactly-once를 자동 보장하지 않는 이유 설명 가능
- 재접속 후 subscription과 retained state 처리 설명 가능

## Day 5 — SECS/HSMS 구조와 다중 설비 부하 시험 설계

- SECS-II Stream/Function, W-bit, System Bytes 복습
- HSMS Select, Linktest, Separate 상태 흐름 정리
- T3/T5/T6/T7/T8 timeout 역할 정리
- 장비별 `EquipmentSession` 구조 설계
- 100대 fake equipment 연결 시험 계획과 측정 지표 작성
- 회사 코드에서 확인할 질문 목록 작성

완료 기준:

- SECS-II, GEM, HSMS의 관계를 구분해 설명 가능
- “100 sockets connected”와 “병목 없는 운영 수준”의 차이 설명 가능

## 출근 첫날 확인할 질문

- 대상 프레임워크가 .NET Framework인지 현대 .NET인지
- 회사 표준 IDE와 Visual Studio 버전
- WPF가 MVVM인지 코드비하인드 중심인지
- TCP/Serial/SECS 공통 라이브러리와 라이선스
- SECS/GEM을 직접 구현하는지 상용 SDK를 사용하는지
- 장비별 simulator 또는 Host simulator 존재 여부
- 로그 포맷, 저장 기간, 장애 분석 절차
- reconnect와 timeout 정책의 소유 주체
- 장비 한 대당 프로세스인지 다중 장비 단일 프로세스인지
- 자동 테스트와 부하 시험 환경

기존 코드를 보기 전부터 새 공통 프레임워크를 제안하기보다는, 실제
프로젝트의 제약과 장애 패턴을 먼저 파악한 뒤 이 학습 프로젝트의 구조와
비교하는 것이 좋습니다.

