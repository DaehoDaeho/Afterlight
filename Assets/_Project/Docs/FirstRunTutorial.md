# Afterlight First-Run Tutorial

Gameplay 최초 진입 시 UGUI 튜토리얼이 게임 시간을 정지하고 네 단계를 표시한다.

1. `MOVE`: 좌측 조작 영역 드래그와 공간 확보
2. `AUTO FIRE`: 자동 조준·공격과 회피 중심 조작
3. `GROW`: 경험치 셀, 레벨업과 강화 선택
4. `SURVIVE`: 엘리트 5:30, 보스 7:00, 제한 8:30

마지막 `START RUN` 또는 `SKIP` 입력 시 완료 상태를 로컬 저장 파일에 기록하고 게임 시간을
복구한다. 이후에는 자동 표시하지 않는다.

설정 패널의 `REPLAY TUTORIAL`을 누르면 저장된 완료 상태는 유지하면서 다음 Gameplay 진입
한 번에만 다시 표시한다. 모든 화면은 UGUI이며 런타임 `Resources.Load`와 `OnGUI`를 사용하지 않는다.
