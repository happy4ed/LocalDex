# Changelog

## Process cleanup and Windows shutdown — 2.1.0-localdex.14 (2026-12-31)

No more scrcpy/adb processes left behind, and no adb error box at Windows shutdown. Stopping DeX or a single window, or closing its window, waits for scrcpy to finish and then ends the adb and transfer-helper processes it left. At startup, leftovers of an earlier run inside the LocalDex folder are ended. After five failed device queries in a row the ADB server is restarted, but never while a window, transfer or launch is active. Automatic wireless reconnect waits 5, 10, 30, 60, then 300 seconds after repeated failures. While Windows shuts down no adb or scrcpy is started; a confirmed shutdown ends LocalDex's own helpers, and a cancelled one leaves LocalDex running. One real Windows 11 shutdown completed with no application error box in the event log; whether DeX was running then was not recorded. Not confirmed: several days of continuous use, wireless DeX.

scrcpy·adb 프로세스가 남아 쌓이지 않고, Windows 종료 때 adb 오류창이 뜨지 않게 했습니다. DeX·단일창을 중지하거나 창을 닫으면 scrcpy가 끝나기를 기다린 뒤 남은 adb·전송 도우미를 정리합니다. 시작할 때 LocalDex 폴더 안의 이전 실행 잔여 프로세스를 정리합니다. 기기 조회가 5번 연속 실패하면 ADB 서버를 다시 시작하되, 창·전송·시작 작업이 있으면 하지 않습니다. 무선 자동 재연결은 실패가 이어지면 5·10·30·60·300초를 기다립니다. Windows가 종료되는 동안에는 adb·scrcpy를 새로 실행하지 않습니다. 종료가 확정되면 LocalDex의 보조 프로세스를 정리하고, 취소되면 LocalDex는 계속 실행됩니다. 실제 Windows 11 종료 1회에서 이벤트 로그에 오류창 기록 없이 끝났습니다. 그때 DeX가 켜져 있었는지는 기록되지 않았습니다. 미확인: 며칠 연속 사용, 무선 DeX.


## USB file transfer on plug-in — 2.1.0-localdex.13 (2026-10-27)

A phone that already trusts this PC for USB debugging is switched from "charging only" to file transfer (svc usb setFunctions mtp) when plugged in, once per plug-in: the reconnection the switch causes does not switch again, and if the phone falls back to charging (locked) LocalDex stops until the phone is replugged. Settings -> Connection toggle, on by default. LocalDex itself still uses adb for everything.

이 PC 를 USB 디버깅으로 신뢰한 폰을 꽂으면 「충전만」에서 파일 전송(svc usb setFunctions mtp)으로 바꿉니다. 꽂을 때 한 번만: 전환으로 생기는 재연결에서는 다시 바꾸지 않고, 폰이 충전으로 돌아가면(잠김) 다시 꽂을 때까지 멈춥니다. 설정 → 연결에서 켜고 끔(기본 켬). LocalDex 자체는 계속 adb 로 동작합니다.


## Version placement, no on-phone toast, watchdog-return fix, NO_COMPANION — 2.1.0-localdex.11 (2026-10-21)

Three fixes from on-device feedback. The version string moved to the bottom-left of the main window so it no longer crowds and truncates the Settings button. The persistent "on phone" toast is gone -- only the brief arming progress shows before handing over. And the root of "returning away from the edge" is fixed: while on the phone the cursor/foreground watchdog that caused false mid-screen returns (release with returnDist>0, push=0 in the logs) was removed; a return now only happens from a real edge reach + dwell + push, the return shortcut, or a genuine safety event (the scrcpy process ending). Each release records its reason (edge / shortcut / scrcpy-exit / target-missing...) in the diagnostic log, and a low-frequency phone-pointer probe logs whether the real cursor position is readable. DX Companion is kept in the repo but excluded from the app build behind a NO_COMPANION flag.

실기 피드백 3건 반영. 버전 문자열을 메인 창 좌측 하단으로 옮겨 설정 버튼을 가리거나 자르지 않게 했습니다. 「휴대폰 사용 중」 상주 토스트를 제거했고, 넘어가기 직전 대기 진행 표시만 남겼습니다. 「엣지 아닌데 빠져나옴」 뿌리 수정: 폰에 있는 동안 중간 복귀를 일으키던 커서/포커스 감시(로그의 returnDist>0·push=0 release)를 제거했습니다. 이제 복귀는 실제 엣지 도달+유지+밀기, 돌아오기 단축키, 진짜 안전 이벤트(scrcpy 프로세스 종료)로만 일어납니다. 복귀 줄에 사유(edge / shortcut / scrcpy-exit / target-missing…)를 남기고, 저빈도 폰 포인터 프로브로 실제 커서 위치를 읽을 수 있는지 로그에 남깁니다. DX Companion 은 저장소에 두되 NO_COMPANION 플래그로 앱 빌드에서 제외했습니다.


## Visual monitor layout for the handoff — 2.1.0-localdex.10 (2026-10-21)

Replaces the handoff monitor dropdown with a visual layout canvas. Settings -> Connection now draws your real Windows monitors (Screen.AllScreens) to scale, with number, resolution and a primary badge, and a phone rectangle you drag onto a monitor edge. Snapping the phone to an edge attaches the handoff to that monitor and edge (shown in accent), dropping it away detaches it (grey = manual, shortcut only, no edge auto-handoff). The attached monitor and edge are saved as the handoff's monitor and edge; detection, overlay and return use that edge from the layout. A "Reset layout" button re-docks the phone to the primary monitor's right. Works with one or several monitors and re-reads the monitor configuration.

넘기기 모니터 드롭다운을 시각 배치 캔버스로 바꿨습니다. 설정 → 연결에 실제 Windows 모니터(Screen.AllScreens)를 비율대로 그리고(번호·해상도·주 모니터 배지), 폰 사각형을 끌어 모니터 변에 붙입니다. 변에 스냅하면 그 모니터·변에 넘기기가 붙고(강조색), 떨어뜨리면 분리(회색=수동, 단축키만, 엣지 자동 넘김 없음)됩니다. 붙인 모니터·변이 넘기기 모니터·변으로 저장되고, 판정·overlay·돌아오기가 그 변을 씁니다. 「배치 초기화」로 폰을 주 모니터 오른쪽에 다시 붙입니다. 모니터 1개·여러 개 모두 동작하고 구성 변경을 다시 읽습니다.


## Monitor picker and real-resolution return — 2.1.0-localdex.9 (2026-10-21)

Adds a monitor picker for the handoff and fixes returning from the phone. Settings -> Connection now has "Monitor for the handoff edge": "Monitor the cursor is on" (default) or a specific monitor by number, position and resolution (Screen.AllScreens). With a specific monitor pinned, only that monitor's chosen edge hands over. Returning from the phone was fixed at the root: the virtual phone pointer's extent is now the phone's real resolution per axis (adb wm size), not a square of the long side, so the estimate covers the whole phone screen and a return needs the pointer pushed to the phone's actual facing edge -- no more returning from the middle, and the whole phone screen is usable. Returning is symmetric with entering: hold on the real edge for the dwell (default 0.33 s, configurable) while pushing outward; the early mid-screen arm was removed. The return shortcut still returns immediately. Re-anchoring is counted only when the pointer first reaches an edge, so the inflated re-anchor count is gone. Diagnostics add the phone's real resolution and the selected monitor index.

넘기기용 모니터 선택을 더하고 폰에서 돌아오기를 고쳤습니다. 설정 → 연결에 「넘기기 변을 쓸 모니터」가 생겼습니다: 「커서가 있는 모니터」(기본) 또는 번호·위치·해상도로 특정 모니터(Screen.AllScreens). 특정 모니터를 고르면 그 모니터의 설정된 변에서만 넘어갑니다. 폰에서 돌아오기 뿌리 고침: 가상 폰 포인터 extent 를 긴 변 정사각이 아니라 폰 실제 해상도(adb wm size)로 축별로 맞춰, 추정이 폰 화면 전체를 덮고 실제 변까지 밀어야 돌아옵니다 — 중간에서 돌아오던 문제 해결, 폰 전체 조작 가능. 돌아오기는 진입과 대칭입니다: 실제 변에서 유지 시간(기본 0.33초·설정값) 동안 바깥으로 밀기. 중간에서 arm 되던 것 제거. 단축키 즉시 복귀는 그대로. 재앵커는 변에 처음 닿을 때만 세어 과다 카운트가 사라졌습니다. 진단에 폰 실제 해상도·선택 모니터 번호 추가.


## Multi-monitor, return and Korean-key diagnostics — 2.1.0-localdex.8 (2026-10-20)

Multi-monitor and return fixes. The overlay and edge detection now use the monitor the cursor is on (Screen.FromPoint), not the whole virtual desktop, so the toast appears at the bottom of the monitor in use and each monitor's own edge triggers the handoff -- no more toast in the gap between two monitors. Returning from the phone is reworked: the virtual phone pointer starts on the edge facing the PC, must first move into the phone (arm), then a short push back to that edge returns (shorter dwell and smaller push than entering), with edge clamping re-anchoring the estimate so pushing fully to the edge always lands on it. The overlay shows a "push now to return" cue when the pointer is near that edge. The Korean/English key detection is widened (VK_HANGUL/VK_HANJA, extended right Alt, common scan codes, plus an optional exact code), only injected when the scrcpy window is focused; the diagnostic log records every key's code so an unusual Korean/English key can be identified from one press, and the phone return estimate (virtual position, distance, push, re-anchors) for troubleshooting.

다중 모니터·돌아오기 고침. overlay 와 엣지 판정이 가상 화면 전체가 아니라 커서가 있는 모니터(Screen.FromPoint) 기준으로 바뀌어, 토스트가 사용 중인 모니터 아래에 뜨고 각 모니터의 자기 변에서 넘어갑니다 — 두 모니터 사이에 토스트가 뜨던 문제 해결. 폰에서 돌아오기 재작업: 가상 폰 포인터가 PC 쪽 변에서 시작해 먼저 폰 안으로 들어가야(arm) 하고, 그 변으로 짧게 밀면 돌아옵니다(진입보다 짧은 유지·작은 밀기). 변 클램프가 추정을 재앵커해 끝까지 밀면 반드시 변에 닿습니다. 포인터가 그 변 근처면 overlay 가 "지금 밀면 돌아옴"을 표시합니다. 한/영 키 감지를 넓혔고(VK_HANGUL/VK_HANJA·확장 오른Alt·흔한 스캔코드·선택 지정 코드), scrcpy 창이 포커스일 때만 주입합니다. 진단 로그가 모든 키의 코드와 폰 돌아오기 추정(가상 위치·거리·밀기·재앵커)을 남겨 문제를 숫자로 분석합니다.


## Handoff accuracy, overlay, Korean key, diagnostics — 2.1.0-localdex.7 (2026-10-20)

Fixes the keyboard and mouse handoff that misfired on scaled displays. Edge detection now uses logical cursor coordinates (GetCursorPos) consistent with the screen bounds, so the pointer only hands over inside a 2 px band of the chosen edge after resting there for the hold time (default 330 ms) while pushing outward -- no more handing over partway down a scaled screen, and no snap to the edge. Returning to the PC is now atomic: input to the phone stops, scrcpy loses its mouse grab and the PC pointer is restored in one transition, so the two cursors no longer move together for a moment. The handoff works whenever the target phone is connected over USB debugging, with or without a DeX or single-app window. The Korean/English key is sent to the phone as Shift+Space (toggle, on by default). A small click-through overlay near the edge shows the hold progress and a "can return" hint. An optional diagnostic log (no serial or IP) records each decision for troubleshooting.

배율이 적용된 화면에서 잘못 넘어가던 키보드·마우스 넘기기를 고쳤습니다. 엣지 판정이 화면 경계와 같은 논리 좌표(GetCursorPos)를 쓰도록 바꿔, 고른 변의 2px 띠 안에서 유지 시간(기본 330ms) 동안 바깥으로 밀 때만 넘어갑니다 — 배율 화면 중간에서 넘어가거나 변에 툭 붙던 문제가 없어집니다. PC로 돌아오기를 원자적으로 바꿔(폰 입력 중단 → scrcpy 포인터 잡기 해제 → PC 포인터 복귀를 한 전이로) 두 커서가 잠깐 같이 움직이던 문제를 없앴습니다. 대상 휴대폰이 USB 디버깅으로 붙어 있으면 DeX·단일 앱 창이 없어도 동작합니다. 한/영 키는 Shift+Space로 폰에 보냅니다(기본 켬). 변 근처에 작은 클릭 통과 표시로 유지 진행과 "돌아올 수 있음"을 보여줍니다. 선택 진단 로그(serial·IP 없음)로 결정을 기록해 문제 분석에 씁니다.


## Handoff shortcuts — 2.1.0-localdex.6 (2026-10-20)

All handoff shortcuts are configurable in Settings → Connection, and each can be set to none (Delete/Backspace): return (default Ctrl+Alt+Home), go to phone without pushing the edge (default Ctrl+Alt+PageDown), next phone (default Ctrl+Alt+PageUp) and one shortcut per phone. Phone and next-phone shortcuts change the target for this run only and go to it; the saved default phone does not change. Conflicts with each other or with the capture/exit shortcuts are rejected on save. DeX and single-app windows on the same phone no longer pause the handoff.

넘기기 단축키를 모두 설정 → 연결에서 바꿀 수 있고 각각 「없음」(Delete·Backspace)으로 둘 수 있습니다: 돌아오기(기본 Ctrl+Alt+Home), 화면 끝으로 밀지 않고 휴대폰으로 가기(기본 Ctrl+Alt+PageDown), 다음 휴대폰(기본 Ctrl+Alt+PageUp), 휴대폰별 단축키. 휴대폰별·다음 휴대폰 단축키는 이번 실행 동안만 대상을 바꾸고 바로 넘어가며 저장된 기본 휴대폰은 바뀌지 않습니다. 서로 겹치거나 캡처·종료 단축키와 겹치면 저장할 때 막습니다. 같은 휴대폰의 DeX·단일 앱 창이 켜져 있어도 넘기기를 쉬지 않습니다.


## Keyboard and mouse handoff — 2.1.0-localdex.5 (2026-10-20)

Settings → Connection → "PC keyboard and mouse to phone" hands the PC keyboard and mouse to the default phone over USB debugging, without mirroring (scrcpy control-only session: no video, no audio, UHID keyboard and mouse). Rest the pointer on the chosen screen edge and keep pushing to move to the phone; push against the phone edge facing the PC, or press the return shortcut (default Ctrl+Alt+Home), to come back at the same height. The pointer returns to the PC immediately if the session ends, the cable is unplugged or the target changes. Paused while the same phone runs DeX or a single-app window. Clipboard is shared; files are not.

설정 → 연결 → 「PC 키보드·마우스 넘기기」로 화면 미러링 없이 PC 키보드·마우스를 USB 디버깅으로 기본 휴대폰에 넘깁니다(scrcpy 조종 전용 세션: 영상·소리 없음, UHID 키보드·마우스). 고른 쪽 화면 끝에 포인터를 댄 채 더 밀면 휴대폰으로 넘어가고, 휴대폰 화면의 PC 쪽 끝으로 더 밀거나 돌아오기 단축키(기본 Ctrl+Alt+Home)를 누르면 떠난 자리 높이로 돌아옵니다. 세션이 끝나거나 케이블이 빠지거나 대상이 바뀌면 포인터를 즉시 PC로 돌려놓습니다. 같은 휴대폰에서 DeX·단일 앱 창이 켜져 있는 동안은 쉽니다. 클립보드는 공유하고 파일 넘기기는 없습니다.


## Default phone fix — 2.1.0-localdex.4 (2026-10-20)

Settings → Connection → target phone is now saved as the default phone. Startup selection, connection attempts, automatic connection and reconnection use that phone whenever it is connected. When it is not connected, the previous rule (first phone in the list) is used and one log line is written; the fallback never replaces the saved default, and the default phone is selected again as soon as it reconnects. Clicking a phone tab still selects that phone for the current run. Existing settings files load unchanged; choose the target phone once in Settings and save.

설정 → 연결의 「대상 휴대폰」을 기본 휴대폰으로 저장합니다. 시작 시 고르기, 연결 시도, 자동 연결, 재연결은 그 휴대폰이 연결돼 있으면 항상 그 휴대폰을 씁니다. 연결돼 있지 않을 때만 이전 규칙(목록 첫 휴대폰)을 쓰고 로그를 한 줄 남깁니다. 이 대체 선택은 저장된 기본 휴대폰을 덮어쓰지 않으며, 기본 휴대폰이 다시 연결되면 다시 그 휴대폰을 고릅니다. 휴대폰 탭을 직접 누르면 이번 실행에서는 그 휴대폰을 씁니다. 기존 설정 파일은 그대로 읽으며, 설정에서 대상 휴대폰을 한 번 골라 저장하면 됩니다.


## Windows installer and release — 2026-10-13

Added an Inno Setup per-user installer and a Windows build/release workflow. Install/upgrade/uninstall smoke tests preserve runtime settings, phone recovery records and captures. Source commits exclude downloaded scrcpy binaries; the pinned runtime is verified and included in release assets. CI publication is gated on build, regression and installer checks.

Inno Setup 설치판과 Windows 빌드·릴리스 작업을 추가했습니다. 설치·재설치·제거 시 설정·복원 기록·캡처 보존을 검증합니다. scrcpy 바이너리는 해시 검증 후 릴리스에 포함하며 소스에서는 다운로드 스크립트로 관리합니다.


## QHD preset — 2.1.0-localdex.3 (2026-10-13)

Added `2560 x 1440 (QHD)` to the Windows resolution selection list between Full HD and 4K. Saved 2560×1440 settings now select the QHD preset automatically. Existing device settings are preserved; the startup fixes from localdex.2 remain included.

Windows 해상도 선택 목록에 `2560 x 1440 (QHD)`를 추가했습니다. 저장된 2560×1440 설정은 QHD 항목으로 표시되며 기기별 설정은 유지됩니다. localdex.2의 연결 지연 개선도 포함합니다.


## Startup update — 2.1.0-localdex.2 (2026-10-12)

Windows startup now avoids the UI's duplicate authorization query and the separate recovery identity query immediately before journal acquisition. Acquisition still restores any pending journal before saving a new original value. Freeform write/readback and display-mode write/readback each use one remote shell with `&&`; write-ahead persistence, physical-device checks, error detection and exact restoration remain required. Managed-transfer artifact cleanup is skipped while managed file transfer is disabled; destination directory preparation remains enabled for native scrcpy drops.

The new-display wait uses at least 45 seconds (or a longer configured process timeout), independently of the ordinary ADB command timeout. It finishes as soon as the display ID arrives. Startup logs now include transfer preparation time, the display-ID wait budget and the measured wait. No ADB proxy changes are included. Keep managed file transfer disabled for the reported environment until its separate overhead is addressed.

The supplied Windows logs showed ~29 seconds total before disabling managed transfer and ~18 seconds after. The failed attempt delivered its display-ID log after ~18.76 seconds, beyond the previous 15-second limit. These are measurements of the previous build, not performance claims for this update. Revised Windows/Galaxy timing requires device validation.

### 한국어

DeX 시작 시 UI의 중복 연결 확인과 프리폼 준비 직전의 중복 복원 조회를 제거했습니다. 프리폼 준비 자체는 미복원 기록을 먼저 복구한 뒤 원래 값을 저장합니다. 설정 적용과 재조회는 `&&`로 연결한 한 번의 원격 셸에서 처리하며, 원본 기록의 디스크 저장·물리 기기 확인·오류 검사·정확한 원복을 유지합니다. 파일 전송 OFF 상태에서는 관리형 전송 임시 파일 정리를 생략하고, scrcpy 기본 파일 드롭용 폴더 준비는 유지합니다.

새 화면 ID 대기는 일반 ADB 명령 제한과 분리해 최소 45초로 늘렸습니다. 기존 프로세스 제한이 더 길면 그 값을 따르며 ID 수신 즉시 진행합니다. 폴더 준비 시간과 ID 대기 시간을 로그에 기록합니다. ADB 중계 프로그램은 이번 수정 범위에서 제외했습니다. 해당 환경에서는 파일 전송 OFF 설정을 유지하세요.

기존 설정을 유지하려면 LocalDex의 DeX/단일창을 종료하고 앱을 완전히 닫은 뒤 업데이트 ZIP을 기존 `LocalDex.exe`가 있는 폴더에 덮어씁니다. `config/settings.json`과 프리폼 복원 기록은 교체하지 않습니다. 새 빌드의 실제 연결 시간은 Windows와 휴대폰에서 확인해야 합니다.


세부 변경은 Git 이력을 사용하고 여기에는 큰 이정표만 적는다.

## 2026-08 - macOS Cross-Platform / Portable Integration

- Apple Silicon arm64와 Intel x64용 self-contained 포터블 ZIP 패키징 추가
- GitHub Actions가 각 Mac 아키텍처에서 단위·통합 테스트와 다중 기기 테스트를
  실행한 뒤 미리 빌드된 ZIP과 SHA-256 파일을 artifact로 업로드하고, 버전
  태그에서는 정확한 파일명과 체크섬을 확인해 Release 초안을 만들도록 구성
- 공식 scrcpy 4.1 macOS 정적 아카이브의 SHA-256, Mach-O 아키텍처, 실행 권한,
  외부 Homebrew 경로 의존성과 배포 제외 파일을 자동 검증
- `Start DX Manager.command` 더블클릭 실행기와 macOS 패키지 전용 영어·한국어
  README 및 .NET Runtime 제3자 고지 추가
- `Q` 종료가 실행 중인 DeX·단일창·전송 서비스를 실제로 중지하고 연결된 기기의
  overlay 정리를 기다리도록 종료 경로 수정
- DeX 시작과 overlay 제거 직전에 물리 기기 identity를 다시 조회하고, 보류된
  정리를 identity별 독립 항목으로 보존해 같은 Wi-Fi endpoint를 다른 휴대폰이
  재사용해도 이전 기기의 정리 기록을 덮어쓰거나 잘못 제거하지 않도록 보강
- CLI 시작·자연 종료 대기 중 `Ctrl+C`를 실제 시작 취소와 원자적 종료 확인 경로에
  연결하고 Scrcpy 종료 이벤트마다 누락 없는 overlay 정리 작업을 예약
- USB로 시작한 세션에서 USB가 사라져도 같은 물리 identity로 검증된 Wi-Fi ADB
  transport가 남아 있으면 해당 경로로 overlay를 정리하도록 전환 복구 추가
- **macOS 크로스플랫폼 포팅 완료 (.NET 8 Native)**:
  - 플랫폼 독립적인 비즈니스 로직, 세션 레지스트리, ADB/Scrcpy 오케스트레이션을 `DexManager.Core` (.NET 8)로 분리
  - macOS 네이티브 인터랙티브 호스트 및 TUI 대시보드 `DexManager.Mac` 구현 (ANSI 컬러 콘솔, 실시간 기기 감시, 키보드 인터랙션)
  - macOS 플랫폼 서비스 구현 (`MacPlatformService`, `MacPathProvider`, `MacCaptureService` [screencapture 연동], `MacAutoStartService` [LaunchAgents plist])
  - Scrcpy 파일 드롭 가로채기 및 관리형 전송 중계를 위한 `DexManager.AdbProxy` (.NET 8) 크로스플랫폼 이식
  - C# 12 최신 문법(파일 범위 네임스페이스, 패턴 매칭, 레코드, 식 본문 멤버, 컬렉션 식) 적용 및 코드베이스 리팩터링
  - 95개 xUnit 단위/통합 테스트 (`DexManager.Tests`) 및 39개 다중 기기 독립 회귀 테스트 (`DexManager.MultiDeviceTests`) 100% 통과
  - macOS 사용자 및 개발자 가이드 문서(`docs/MACOS_GUIDE.md`) 작성

## 2026-08 - v2.0.1

- 프로그램 시작 시 첫 물리 휴대폰 identity가 초기 UI 컨텍스트에 결속된 뒤
  기기별 DeX 해상도·DPI·비트레이트·FPS·실행 옵션을 다시 표시하도록 수정
- 시작부터 여러 휴대폰이 연결된 경우에도 identity 확정 전 표시한 공통 기본값을
  어느 휴대폰의 DeX 설정에도 저장하지 않도록 최초 선택 경로를 분리
- DX Companion은 변경 없이 검증된 2.0.0(versionCode 6) APK를 유지

## 2026-08 - v2.0.0

- 구조 감사에서 더 이상 구독되지 않던 v1 단일 기기 연결·분리 이벤트 처리기를
  제거해 다중 기기 레지스트리와 중복되던 정리·자동 시작 경로를 없앰
- `MainForm`의 기기 탭 UI, 연결 수명주기, 연결 상태 보조 로직을 별도 partial로
  분리하고 설정 루트와 설정 DTO·열거형도 별도 파일로 분리
- 한 파일에 모여 있던 선택·텍스트·숫자·단축키·드롭다운 사용자 컨트롤을
  기본 입력, 값 입력, 드롭다운 팝업 파일로 분리
- 물리 휴대폰 identity와 USB·무선 ADB transport를 분리한 모델 추가
- 동일 휴대폰의 여러 transport 병합, 서로 다른 휴대폰 분리 및 transport 선택 규칙 추가
- 상태 스냅샷·변경 이벤트와 알려진 serial의 identity·표시 이름 보존 레지스트리 추가
- `AdbService.TargetSerial`과 프로세스 전역 `ANDROID_SERIAL`을 제거하고 모든
  기기별 ADB·Scrcpy 명령을 명시적 transport serial 방식으로 전환
- DeX·단일창 시작과 종료 정리, 화면 전원, 캡처, Companion, 앱 목록 등에서
  작업 시작 시 캡처한 serial 또는 세션 serial만 사용
- 파일 전송 취소와 Companion detach가 요청한 기기에서만 수행되도록 범위 고정
- 물리 기기별 DeX·단일창·Companion·파일 전송·화면 전원 상태를 보존하는
  런타임 세션 레지스트리 추가
- Scrcpy·DeX·단일창·화면 OFF·양방향 전송 서비스를 물리 기기별 독립 묶음으로
  생성하고 한 런타임에 1:1로 결속
- 같은 휴대폰의 USB·무선 전환은 런타임과 서비스 결속을 유지하고, 다른 휴대폰의
  상태·전송 큐·정리 작업이 섞이지 않도록 분리
- 연결 해제 뒤 정리 증거를 보존하며 의미 없는 감시 주기 갱신은 상태 이벤트에서 제외
- 기존 v1 런타임에 연결하기 전 핵심 규칙을 고정하는 독립 회귀 테스트 추가
- 메인 화면에 물리 기기 선택 UI를 추가하고 기기별 독립 DeX·단일창·Companion·양방향
  파일 전송 서비스를 선택하면서 비선택 기기의 실행 세션은 유지
- 실제 휴대폰 두 대에서 DeX와 단일창 동시 실행, 탭별 상태 복원, PC→휴대폰 전송,
  각 기기의 개별 연결 해제 시 다른 기기 세션 유지 확인
- 런타임 등록과 탭 선택에는 기기 이름·serial·연결 방식을 기록하고 기기별
  Scrcpy·화면 전원·파일 전송 로그에는 serial 접두사를 추가
- Scrcpy 서버 전송 성공 stderr를 INFO로 분류하고 정상 설정 상태의 반복 경고를
  최초 1회 INFO로 줄여 다중 기기 로그의 대상을 명확하게 구분
- 물리 기기 identity별로 DeX·단일창 3개·앱 프로필·마지막 성공 설정을 분리해
  한 기기 탭의 해상도·DPI·실행 옵션이 다른 기기로 따라가지 않도록 변경
- 느린 기기의 DX Companion 설치를 최대 20초 동안 재확인하고, 실제 공식 앱이
  설치됐으면 ADB 설치 명령의 시간 초과만으로 실패 처리하지 않도록 보강
- 실제 휴대폰 두 대에서 양방향 파일 전송, Companion 진단, 연결 해제 격리와
  전체 정상 종료 후 overlay·ADB reverse·소유 프로세스 정리를 확인
- 무선 ADB 설정을 물리 기기 identity별 프로필로 분리하고 설정의 연결 페이지에
  대상 휴대폰 선택기를 추가
- USB로 무선 준비할 때 선택한 휴대폰의 USB serial만 사용하고, 해당 휴대폰에서
  감지한 IP 또는 그 휴대폰에 저장된 주소로만 연결하도록 변경
- 무선 주소 연결 뒤 실제 기기 identity를 다시 확인해 다른 휴대폰의 IP면 저장과
  전환을 거부
- 휴대폰마다 USB·무선 모드, IP, 포트와 자동 재연결을 독립 저장하고 여러 무선
  프로필의 자동 재연결을 함께 처리
- 한 휴대폰은 무선, 다른 휴대폰은 USB인 구성과 두 휴대폰 모두 무선인 구성을
  지원하도록 실행 transport 선택을 기기별 저장값과 연결
- 기기별 USB·무선 선택을 강제 정책으로 변경해 반대 transport로 자동 전환하지
  않고, 설정 라디오와 실제 감지 연결 상태를 분리해 표시
- 선택한 transport가 사라지면 해당 기기의 Scrcpy 세션·전송·ADB reverse를
  정리하고, 다시 나타날 때까지 USB 또는 무선 대기 상태를 표시
- 연결 시 DeX 자동 시작을 현재 선택 탭에 한정하지 않고, 시작 전에 연결돼 있던
  기기와 실행 중 새로 연결된 기기 모두 각자의 런타임과 저장 설정으로 독립 실행
- 기기 탭은 현재 연결 기기가 한 대뿐이면 숨기고, 실행 중 두 번째 기기가
  확인되면 표시한 뒤 한 기기가 분리돼도 해당 실행 동안 유지
- 기기 선택 UI를 왼쪽 사이드바의 별도 영역으로 이동하고, 프로그램 시작 시 이미
  연결된 기기는 최신 Galaxy 모델을 위에 배치하며 실행 중 순차 연결은 최초 연결 순서를 유지
- 연결이 끊긴 기기 항목도 마지막으로 확인한 휴대폰 이름을 유지해 serial 번호로
  바뀌지 않도록 표시 이름을 기기 컨텍스트에 보존
- Windows 세션 종료에서는 `WM_QUERYENDSESSION` 단계부터 새 ADB·보조 프로세스
  실행을 즉시 차단하고, 이미 연결된 DX Companion 세션에만 overlay·절전모드
  복원 요청을 전송
- Companion이 없거나 서명·권한 검증을 통과하지 못한 기기는 Windows 종료 중
  새 `adb.exe`를 실행하지 않고 기기 정리를 건너뛰어 네이티브 ADB 오류창을 방지
- DX Companion 2.0.0에 인증된 loopback 감시 세션과 물리 연결 손실 유예 정리를
  추가; guardian 소켓만 끊어지면 유지하고 설정된 USB/Wi-Fi까지 사라진 경우에만
  기본 5분 뒤 정리, 즉시·1분·5분·10분·30분 또는 자동 정리 안 함 선택 가능
- 사용자가 DX Manager를 정상 종료할 때는 기기 설정 복원과 overlay 정리를 먼저
  완료하고 `adb kill-server` 뒤 새 프로세스 실행을 차단하도록 종료 경로 분리
- 정상 종료와 Windows 종료의 메시지 루프가 끝난 뒤 선택 ADB·번들 scrcpy와 ADB·
  전송 프록시의 절대 경로만 최종 검사해, 분리된 ADB 서버를 포함한 잔존 프로세스가
  설치 폴더 삭제를 막지 않도록 정리
- 이름이 같은 다른 경로의 프로세스는 종료하지 않는 경로 격리 회귀 테스트를 추가하고
  .NET Framework 4.6.2 x64 Release 빌드와 총 36개 다중 기기 테스트 통과
- 메인 기기 탭을 바꿔도 설정 창을 유지한 채 대상 정보를 새로 고침
- 휴대폰→PC 수신 파일을 공통 경로 아래 휴대폰 표시 이름별 하위 폴더로 분리
- DeX·단일창 scrcpy 창 제목에 휴대폰 표시 이름을 추가해 동시 실행 창을 구분
- .NET Framework 4.6.2 x64 Release 빌드와 35개 다중 기기 회귀 테스트 통과
- DX Companion 2.0.0(versionCode 6)의 단위 테스트 7개·Release lint·v2 서명·번들 해시와
  Windows x64 Release 빌드·다중 기기 회귀 테스트 39개를 최종 재검증
- 여러 설정 저장 요청이 같은 `settings.json.tmp`를 먼저 이동할 수 있던 경합을
  제거하고, 저장별 고유 임시 파일·프로세스 간 파일 잠금·동시 저장 회귀 테스트 추가
- 진단 페이지에 현재 선택된 기기의 Android·SDK·One UI·보안 패치·연결 방식과
  참고용 호환성 판정을 표시하고 수동 새로 고침 제공
- 환경, 선택 기기 런타임, 연결 기기 요약과 최근 경고·오류에서 기기 이름·serial·
  IP·토큰·로컬 경로를 가린 진단 보고서 저장 추가
- 진단 보고서의 PC→휴대폰 상태를 실제 의미에 맞게 활성 전송 세션 수와 대기
  항목 수로 구분하고, ADB 버전 출력에서는 설치 경로를 제외
- 일반 Debug·Release 빌드도 최신 서명 Companion APK를 출력 폴더에 동기화하고,
  원본 APK가 없으면 오래된 출력 APK를 제거해 잘못된 번들 해시 경고를 방지
- RC 검증용 Windows 종료 모의 테스트를 최종 사용자 UI에서 제거
- 공개 후보 ZIP에서 PDB·로그·스크린샷·사용자 설정·서명키를 제외하고 필수
  Scrcpy·ADB·ADB 프록시·DX Companion·라이선스 파일이 모두 포함됐는지 검사
- .NET 4.6.2 targeting pack이 설치되지 않은 개발 PC에서도 검증된 참조
  어셈블리 경로를 명시해 동일한 Release 패키지를 만들 수 있도록 스크립트 보강

## 2026-08 - v1.3.0

- 전용 `SC1F2`뿐 아니라 `VK_HANGUL + extended scan 0x38`로 보고되는 일부
  한국어 노트북 한영키를 지원하고, 브라질·유럽 키보드의 AltGr는 보정 대상에서
  제외
- DX Companion에서 갤러리·내 파일 공유 또는 앱의 폴더 선택을 통해 휴대폰
  파일·폴더를 현재 ADB 연결로 PC에 전송
- 휴대폰별 ADB reverse와 세션 토큰으로 수신 대상을 고정하고, 같은 이름은
  `이름 (1)` 형식으로 안전하게 저장
- DX Companion UI, 좌우 스와이프 탭 전환, 2 × 1 위젯과 안내 문구 개선
- 서명된 DX Companion 1.3.0 APK를 포터블 ZIP의 `tools\companion`에 포함
  - 자동 설치하지 않고 진단 페이지에서 사용자가 현재 선택된 기기에만
    설치·업데이트·재설치 또는 삭제
  - 설치 전 번들 APK SHA-256과 v2 서명 인증서, 설치 후 package·버전·서명과
    권한을 다시 검증
  - 삭제 전 해당 기기의 파일 수신 세션과 ADB reverse를 먼저 정리

## 2026-07 - v1.2.0

- 다음 기능 확장에 대비해 `MainForm`을 장치·세션, 화면 전원, 실행 설정,
  앱 목록, 모드 전환, 레이아웃, 종료 처리 등의 feature partial로 분리
- `SettingsForm`을 페이지 구성, 설정값 처리, 연결, 휴대폰 폴더 탐색,
  DX Companion, 테마와 공통 UI 처리로 분리
- 파일 전송 코디네이터를 IPC, 큐 처리, ADB 실행, 원격 파일 조작,
  진행 상태와 내부 세션 상태로 분리
- 폴더 탐색, 경로 검증, 전송 항목 정렬과 크기 계산을 부작용 없는
  `FileTransferPlanner`로 분리하고 실행 결과 모델을 별도 파일로 이동
- 각 DeX·단일창 scrcpy 창을 따라다니는 선택형 미니 컨트롤바 추가
  - 휴대폰 화면 끄기/켜기, 전원 버튼, 전체 화면, 1:1 창 크기, 캡처,
    DX Manager 열기를 마우스로 실행
  - 각 버튼의 기능과 scrcpy 단축키를 툴팁으로 표시하고 접기/펴기 지원
  - 연결된 scrcpy 창의 활성화·최소화·앞뒤 순서를 따라 다른 세션 위로
    잘못 떠오르지 않도록 HWND/PID 단위로 관리
- 단일창 앱별 프로필 추가
  - 선택 앱의 해상도, DPI, 비트레이트, FPS, 실행 옵션과 추가 인자를 저장
  - 어느 단일창 슬롯에서 앱을 선택해도 같은 앱 프로필을 자동 적용
  - 현재 설정으로 덮어쓰기와 프로필 삭제 지원
- 휴대폰 저장 폴더 탐색창에서 목록 위 마우스 휠이 뒤의 설정창이 아닌
  폴더 목록을 스크롤하도록 수정
- 사용자 지정 해상도 입력을 Android overlay 한계에 맞는 네 자리 값으로
  제한하고 한국어·영어 화면의 정렬을 보완
- 선택형 Android 복구 도구 **DX Companion** 기능 확장
  - 남은 가상화면 제거와 개발자 옵션의 **절전모드 해제** 끄기를 각각 지원
  - 빠른 설정 타일과 2 × 1 위젯은 기본적으로 두 항목을 함께 정리하며,
    앱 설정에서 실행할 항목을 선택 가능
  - 실제 Galaxy 기기에서 앱 본체, 타일, 위젯과 DX Manager의 서명 검증
    권한 부여 흐름을 확인
- 이 버전의 DX Companion APK는 DX Manager 공개 ZIP에 포함하지 않고 별도로 제공

## 2026-07 - v1.1.0

- 번들 scrcpy를 4.1로 갱신하고 SDL 3.4.12, FFmpeg 62.28.102/62.12.102/
  60.26.102, libusb 1.0.30 구성과 제3자 고지를 동기화
- DeX·단일창 scrcpy 창에 놓은 파일과 폴더 전체를 설정한 휴대폰 폴더로 보내는
  DX Manager 관리형 파일 전송 추가(기본 `/sdcard/Download/`)
- Windows 7과 Windows 11에서 한글을 포함한 Unicode 파일명을 보존하도록
  ASCII 임시 이름 push 후 휴대폰에서 최종 이름을 복원
- 독립적으로 이동할 수 있는 전송 상태창에 현재 항목과 다음 4개, 파일 크기,
  경과 시간, 완료·실패·대기 수와 취소 기능을 제공하고 오해를 줄 수 있는
  퍼센트와 남은 시간은 제거
- 폴더 구조와 빈 폴더를 staging에 완성한 뒤 한 번에 공개하고 재분석 지점은
  건너뛰며, 같은 파일·폴더 이름은 `(1)`, `(2)` 접미사로 충돌 회피
- 최종 이름 반영 중 취소·ADB 응답 중단과 큐 등록 경합을 방어하고 기기 측
  P/C 커밋 표식으로 이동 완료 여부를 재확인하며, 다음 유휴 세션에서 중단된
  대용량 전송의 `.part` 잔여물을 정리
- 모든 non-terminal 요청 registry, 비동기 ADB script 입력과 세션 시작 시 대상
  폴더 snapshot으로 dequeue 취소·stdin 정지·설정 저장 경합을 방어
- 관리형 전송은 기본값으로 켜고 설정에서 끄면 새로 여는 DeX·단일창부터
  scrcpy 순정 파일 드롭 동작을 사용하도록 구성
- scrcpy 전용 ADB proxy는 세션 대상 폴더의 파일·폴더 push만 관리 큐로
  전달하고 그 밖의 shell, 서버 push, 단독 APK 설치와 DX Manager 내부 ADB
  명령은 실제 ADB로 유지
- 설정, 환경 점검과 로그의 ADB 버전을 공통 `1.0.41` 문구 대신 실제
  `Version ...` platform-tools 빌드 값으로 표시
- Android 16 / One UI 8.x를 현재 확인 기준으로 명시하고 One UI 7.x 이하의
  검은 DeX 창 가능성을 사용자 문서에 안내
- overlay 정리는 문자열 `none` 저장 대신 `settings delete global
  overlay_display_devices`로 설정 항목 자체를 삭제하도록 변경
- 파일 전송 중 기기 연결이 해제되면 중단 대상 수와 기기를 명시적으로 기록
- 진단 페이지에서 별도 DX Companion의 package와 공식 v2 서명 인증서를
  확인한 뒤 `WRITE_SECURE_SETTINGS` 권한을 부여하고 결과를 재검증
- DX Companion Android 앱에 가상화면 상태 조회·삭제 후 재검증, 빠른
  설정 타일, 홈 화면 위젯과 한국어/영어 UI 제공
- 캡처와 드롭 파일의 휴대폰 저장 폴더에 Unicode ADB 폴더 찾아보기 추가
- 보안·DRM 앱 제한, 다중 디스플레이를 지원하지 않는 앱의 휴대폰 화면 실행과
  HID 마우스 캡처 해제 방법을 한영 FAQ에 추가

## 2026-07 - v1 배포 안정화

- 한 번 실행할 때 처음 선택한 휴대폰 한 대만 관리하도록 고정하고, 같은
  휴대폰의 USB/무선 ADB 전환만 허용
- 고정 휴대폰 분리 후 감시 주기마다 ADB target serial이 해제·재등록되던
  상태 반복 제거
- 연결 감지와 기기 이름 확인 후 실제 Scrcpy 시작 전에 적용되는 0~60초
  시작 대기 옵션 추가(기본 1초)
- DeX overlay의 실제 너비, 높이, DPI가 설정과 모두 같을 때만 재사용하고,
  하나라도 다르면 `none`으로 제거 후 재생성
- 정상 종료 시 overlay 생성 주체와 관계없이 대상 기기의 overlay를 정리
- 연결 해제와 재연결 중 DeX/단일창, 화면 OFF, stay-awake 정리 강화
- SC1F2 KeyUp이 없는 키보드에서도 한영 보정이 반복되도록 상태 해제 보강
- DPI 최솟값 120 강제와 입력 확정 시점 안내, 숫자 화살표 커서 개선
- DPI 최솟값과 사용자 지정 해상도 4096 상한 위반 시 편집 전 값 복원
- 전체 설정 초기화 시 현재 선택한 DeX/단일창 프로필만 이전 실행 옵션으로
  되돌아가던 UI 덮어쓰기 수정
- 자동 실행·자동 숨김·트레이 시작과 선택 키 보정을 끈 상태를 v1 기본값으로
  정리하고 DeX/단일창 공통 기본 화질 값을 통일
- 개발용 `bin\Release`와 분리된 `dist\DX Manager` 포터블 폴더 및 버전별
  x64 ZIP 패키징 자동화 추가
- 패키징 전에 실행 중인 앱과 번들 ADB 서버를 확인하고 Debug/Release의
  로그·스크린샷 테스트 파일을 자동 정리
- 무선/USB 전환과 Scrcpy 종료가 자동 숨김 감시와 겹칠 때의 프로세스 경합 방어
- 설정 항목을 기본/고급으로 재정리하고 환경 점검 표 간격과 스크롤 수정
- MIT 라이선스, 제작자/GitHub 링크, 파일 속성과 번들 구성요소별 제3자
  라이선스 원문/고지를 배포 형태로 정리
- README, 사용 설명서와 FAQ에 한국어/영어 스크린샷 배치
- 한국어/영어 자주 묻는 질문을 독립 문서로 분리하고 README와 설명서에서 연결
- GitHub 저장소 public 전환과 `DX Manager v1.0.0` 첫 공개 Release 게시
- 배포 ZIP에는 영어 다음 한국어 순서의 별도 HTML 없는 포터블 README 사용

## 2026-07 - 입력 및 사용성 안정화

- DX Manager 자체 소스 라이선스를 MIT로 확정
- Windows 10 이상에서는 선택한 Scrcpy 폴더의 ADB를 사용하고, 실행할 수
  없을 때 레거시 ADB로 대체하도록 선택 구조를 단순화
- 중복으로 동봉하던 별도 modern ADB 제거
- 출력 리디렉션 없이 실행하는 Scrcpy Wake-up의 인코딩 설정 오류 수정
- 연결이 끊긴 기기의 overlay 정리는 오류로 처리하지 않고 재연결까지 보류
- Scrcpy 4.0/SDL3의 오른쪽 Shift 입력 회귀를 왼쪽 Shift 치환으로 우회
- Scrcpy 버전을 감지해 3.3.4에는 `-w`, 4.0에는 `--keep-active` 적용
- 미지원 버전에서는 단일창 `--flex-display`를 자동 제외
- 경로와 일반 텍스트 필드에 네이티브 편집 엔진을 적용해 드래그 선택,
  가로 스크롤과 `Ctrl+Z` 복원
- 구형 ADB/Scrcpy의 한국어 경로 출력 인코딩 보정
- Windows 7 설정창의 마우스 휠 스크롤 보정
- 성공적으로 자동 실행한 앱을 최근 20개까지 공통 저장
- 제3자 라이선스 고지를 `licenses` 폴더로 이동

## 2026-07 - 라이트/다크 카드 UI

- `dx_manager_light_dark_design.html` 기반 메인 화면 재설계
- 보라색 강조색, 알약형 사이드바, 카드형 화면 설정/실행 옵션
- 체크박스를 토글 스위치로 변경
- 화면 설정 필드를 기본 WinForms 입력기 없는 완전 커스텀 컨트롤로 교체
- 커스텀 드롭다운, 숫자 입력, 선택·커서·키보드 동작 구현
- 원형 상태 링과 라이트/다크 색상 팔레트
- Windows 테마 자동 감지 및 라이트/다크 수동 선택
- 스크롤 없는 고정 레이아웃과 사이드바/실행 옵션 하단선 정렬
- Scrcpy 축약 옵션 표기 `-w`, `-x`

## 2026-07 - 무선 ADB

- USB TCP/IP 준비와 Wi-Fi IP 자동 감지
- 무선 연결/해제, 자동 재연결
- Android 11 페어링
- 모든 ADB/Scrcpy에 target serial 적용

## 2026-07 - DX Manager와 다국어 UI

- 제품명과 실행 파일을 DX Manager로 변경
- Windows 언어 자동 감지, 한국어/영어 수동 선택
- `.resx` 기반 UI 리소스
- 메인 실행 버튼 단순화와 변경사항 적용 링크
- 사이드바 설정 및 설정창 진단 탭
- 키보드 포커스 표시와 입력값 전체 선택
- 캡처 저장 토스트와 설정 저장 인라인 알림

## 2026-06 - Scrcpy 4.0

- 번들 Scrcpy 4.0
- 단일창 동적 크기 변경
- Windows 7 SP1~11 기본 실행 확인

## 2026-06 - 단일창

- `--new-display` 기반 슬롯 3개
- 슬롯별 화면, 앱, 제목과 옵션 저장
- DeX/단일창 동시 실행과 다중 화면 전원 안정화

## 2026-06 - DeX 안정화와 UI

- 생성 전후 비교 display ID 선택
- 사용자 지정 해상도와 앱 이름 저장
- scan code 한영/Enter 보정
- F8 캡처, 트레이 자동 숨김, 세션 로그
- .NET Framework 4.6.2와 Windows 7 지원
