# 프로토콜과 설계 해설

## TCP 연결과 애플리케이션 프로토콜은 다르다

`192.168.0.200:5000`은 상대 프로세스를 찾기 위한 Endpoint일 뿐입니다.
연결 후 어떤 바이트를 보내고 어디까지를 한 명령으로 판단할지는 별도로
정해야 합니다.

TCP에서는 다음 현상이 정상입니다.

- 한 번 보낸 데이터가 여러 번의 Read로 나뉘어 도착
- 여러 번 보낸 데이터가 한 번의 Read에 합쳐져 도착
- 상대가 응답 없이 연결만 유지
- 케이블 단선 후에도 즉시 오류가 보이지 않음

이 프로젝트는 `StreamReader.ReadLineAsync()`와 `CRLF` 종결자를 사용해
패킷 단위가 아니라 메시지 단위로 읽습니다.

## 요청-응답 직렬화

현재 프로토콜에는 Transaction ID가 없습니다. 다음처럼 두 요청을 동시에
보내면 어느 응답이 어느 요청의 것인지 확정할 수 없습니다.

```text
TX SET LIGHT ON
TX GET LIGHT
RX OK LIGHT ON
RX OK LIGHT ON
```

따라서 `SemaphoreSlim`으로 한 명령의 전송과 응답 수신이 끝날 때까지
다음 명령을 기다리게 합니다. 향후 여러 명령을 병렬 처리해야 한다면
프레임에 `RequestId`를 추가하고 수신 루프에서 ID별 `TaskCompletionSource`
를 완료하는 구조가 필요합니다.

## 타임아웃 때 연결을 닫는 이유

명령 A가 2초 안에 응답하지 않아 실패한 뒤 연결을 그대로 두면, 3초에
도착한 A의 응답을 다음 명령 B의 응답으로 오인할 수 있습니다.

```text
0s  TX A
2s  A timeout
2s  TX B
3s  RX A response  ← B의 응답으로 오인할 위험
```

현재 버전은 명령 취소 또는 타임아웃 시 스트림을 닫아 프로토콜 동기화를
보호합니다. 자동 재연결은 별도 정책으로 추가해야 합니다.

## 실제 제조사 프로토콜로 바꾸기

제조사 매뉴얼에서 아래 항목을 표로 먼저 정리합니다.

| 확인 항목 | 예 |
|---|---|
| Transport | TCP Client, TCP Server, UDP |
| Encoding | ASCII, UTF-8, Binary |
| Framing | CRLF, STX/ETX, 고정 길이, 길이 헤더 |
| Command | `L1ON`, `SET:1,255`, Binary function code |
| Response | ACK/NAK, Echo, 상태 값 |
| Integrity | Checksum, LRC, CRC16 |
| Timeout | 연결·명령·Heartbeat 각각 |
| Retry | 재전송 허용 여부와 횟수 |
| State | 채널, 밝기, 점등 모드, Interlock |

그 다음 `ILightProtocol`을 구현합니다. Binary 프로토콜이면 현재의
`StreamReader/Writer` 대신 `NetworkStream`에서 byte buffer를 읽고,
별도의 Frame Decoder가 완전한 프레임을 조립하도록 변경합니다.

## 100대 설비 통신으로 확장할 때

100개의 연결을 한 전역 Lock과 한 수신 스레드에 몰아넣으면 한 장비의
지연이 전체 병목으로 전파될 수 있습니다. 기본 단위는 장비별 독립
Session이어야 합니다.

```text
EquipmentConnectionManager
├─ EquipmentSession #001 → Send Queue → Socket/Protocol/State
├─ EquipmentSession #002 → Send Queue → Socket/Protocol/State
└─ EquipmentSession #100 → Send Queue → Socket/Protocol/State
```

확장 단계에서 필요한 기준:

- 장비별 독립 연결 수명과 CancellationToken
- `Channel<T>` 기반 bounded send queue와 backpressure
- 연결·통신·프로토콜·업무 상태의 분리
- heartbeat, reconnect backoff, jitter
- 장비별 timeout과 circuit breaker
- 중앙 수집 로그 대신 비동기 구조화 로그
- 연결 수, 지연 p50/p95/p99, timeout, reconnect 지표
- 100/200/500 fake equipment 부하 시험
- 정상 종료와 재기동 후 상태 복구
- 메시지 중복·순서 역전·지연·유실에 대한 업무 정책

SECS/HSMS는 TCP 연결 위에 선택·링크 테스트·메시지 헤더·System Bytes와
Primary/Secondary 응답 규칙이 추가됩니다. 따라서 이 프로젝트에서
익히는 연결 수명, 프레이밍, 타임아웃, 직렬화, 시뮬레이터가 그 기반이
되지만, 단순 문자열 TCP 모듈을 SECS/HSMS라고 부르면 안 됩니다.

