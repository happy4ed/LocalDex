LocalDex 2.1.0-localdex.14 stops scrcpy and adb processes from piling up and prevents the adb error box at Windows shutdown.

- Closing DeX or a single window cleans up after itself. LocalDex now gives scrcpy up to 2.5 seconds to finish (it was 0.5), also when you close the window yourself, and then ends the adb and transfer-helper processes that scrcpy left. The shared ADB server keeps running and is reused.
- Leftovers of an earlier run are ended at startup, before ADB is used. Only scrcpy, adb and the transfer helper inside the LocalDex folder are touched.
- ADB recovery. After five failed device queries in a row LocalDex restarts the ADB server, then waits 1, 2, 5 and 10 minutes between further attempts. It never does this while a window, a transfer or a launch is active.
- Automatic wireless reconnect waits longer after each failure: 5, 10, 30, 60, then 300 seconds. A phone that returns to Wi-Fi may therefore take up to five minutes to reconnect by itself; connecting manually, saving the settings or restarting LocalDex resets the wait.
- Windows shutdown. An adb.exe started after the shutdown had begun failed with "The application was unable to start correctly (0xc0000142)" and held up the shutdown. LocalDex no longer starts adb or scrcpy while Windows is shutting down, and ends its own helpers once the shutdown is confirmed. If the shutdown is cancelled, LocalDex and DeX keep running.
- Tests: cleanup of left processes without touching other adb installations, recovery and reconnect intervals, the launch block and its release. Simulated on Windows 11 with one phone over USB: stopping and closing DeX and a single window left nothing behind, and a simulated shutdown left no LocalDex helper.

One real Windows 11 shutdown completed with no application error box in the event log; whether DeX was running then was not recorded. Not yet confirmed: several days of continuous use and wireless DeX. Other programs that start adb by themselves can still show the error box. Windows 10/11 x64, .NET Framework 4.6.2 or newer. The installer is unsigned. Choose `win-x64-setup.exe`, `win-x64.zip` or `update.zip`.

---

LocalDex 2.1.0-localdex.14 는 scrcpy·adb 프로세스가 쌓이지 않게 하고, Windows 종료 때 adb 오류창이 뜨지 않게 합니다.

- DeX·단일창을 닫으면 뒷정리까지 합니다. scrcpy 가 끝나기를 최대 2.5초(기존 0.5초) 기다리고, 창을 직접 닫은 경우에도 똑같이 기다린 뒤 scrcpy 가 남긴 adb·전송 도우미를 종료합니다. 공용 ADB 서버는 계속 두고 재사용합니다.
- 이전 실행에서 남은 프로세스는 시작할 때 ADB 를 쓰기 전에 정리합니다. LocalDex 폴더 안의 scrcpy·adb·전송 도우미만 대상입니다.
- ADB 자동 복구. 기기 조회가 5번 연속 실패하면 ADB 서버를 다시 시작하고, 그 뒤로는 1·2·5·10분 간격으로만 시도합니다. 창·전송·시작 작업이 있으면 하지 않습니다.
- 무선 자동 재연결은 실패할 때마다 5·10·30·60·300초로 간격이 늘어납니다. 그래서 Wi-Fi 로 돌아온 폰이 자동으로 다시 연결되기까지 최대 5분이 걸릴 수 있습니다. 수동 연결, 설정 저장, LocalDex 재시작을 하면 간격이 초기화됩니다.
- Windows 종료. 종료가 시작된 뒤 실행된 adb.exe 가 「응용 프로그램을 제대로 시작하지 못했습니다(0xc0000142)」 창을 띄워 종료를 막았습니다. 이제 Windows 가 종료되는 동안에는 adb·scrcpy 를 새로 실행하지 않고, 종료가 확정되면 LocalDex 의 보조 프로세스를 정리합니다. 종료가 취소되면 LocalDex 와 DeX 는 계속 실행됩니다.
- 테스트: 다른 adb 를 건드리지 않는 잔여 정리, 복구·재연결 간격, 실행 차단과 해제. Windows 11 과 USB 로 연결한 폰 한 대로 확인한 결과 DeX·단일창을 중지하거나 닫은 뒤 남은 프로세스가 없었고, 모의 종료에서도 LocalDex 의 보조 프로세스가 남지 않았습니다.

실제 Windows 11 종료 1회에서 이벤트 로그에 오류창 기록 없이 끝났습니다. 그때 DeX가 켜져 있었는지는 기록되지 않았습니다. 미확인: 며칠 연속 사용, 무선 DeX. 스스로 adb 를 실행하는 다른 프로그램은 여전히 오류창을 띄울 수 있습니다. Windows 10/11 x64, .NET Framework 4.6.2 이상. 설치 파일 미서명.
