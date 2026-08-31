# Android 실기기 8분 성능 테스트

이 절차는 Development APK에서만 활성화되는 진단 기록을 사용한다. 일반 Release AAB에서는 기록기가 즉시 비활성화된다.

## 테스트 절차

1. `Afterlight-Development.apk`를 설치하고 게임을 완전히 종료한 뒤 다시 실행한다.
2. 설정에서 60 FPS를 선택한다.
3. 새 게임을 시작해 승리 또는 사망까지 플레이한다. 8분 승리 테스트를 우선한다.
4. 플레이 중 한 번은 홈 화면으로 이동했다가 5초 뒤 게임으로 복귀한다.
5. 종료 화면이 나타난 뒤 USB 디버깅으로 휴대폰을 PC에 연결한다.

## 리포트 가져오기

패키지명은 `com.relayer.afterlight`이다. Development APK는 `run-as`를 사용할 수 있으므로 PowerShell에서 다음 명령으로 파일 목록과 내용을 확인한다.

```powershell
adb shell run-as com.relayer.afterlight ls files/Diagnostics
adb shell run-as com.relayer.afterlight cat files/Diagnostics/<파일명>.json
```

리포트에는 평균/P95/P99/최대 프레임 시간, 33ms·50ms 초과 프레임 수, Mono/전체 할당 메모리 최고값, 적·아군 투사체·적 투사체·경험치 구슬 최고 활성 수, 앱 일시중지·복귀 횟수가 들어간다.

## 1차 합격 기준

- 60 FPS 설정에서 P95 프레임 시간 33.34ms 이하
- P99 프레임 시간 50ms 이하
- 풀의 최고 활성 수가 각 Hard Limit에 도달하지 않음
- 8분 동안 비정상 종료나 장시간 정지 없음
- 홈 화면 이동 시 자동 일시정지, 복귀 후 정상 재개

기기 발열과 배터리 변화는 Android 및 제조사 측정값이므로 시작/종료 시 사용자가 함께 기록한다.
