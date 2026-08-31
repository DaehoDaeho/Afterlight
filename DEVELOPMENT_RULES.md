# AFTERLIGHT 개발 규칙

## 설계

- 코드는 객체지향 설계와 단일 책임 원칙을 따른다.
- 상속보다 합성을 우선하고, 외부 기능은 작은 인터페이스로 의존한다.
- 런타임 상태와 ScriptableObject 콘텐츠 정의를 분리한다.
- 씬 의존성은 Composition Root에서 명시적으로 연결한다.
- 전역 싱글턴, `FindObjectOfType`, `GameObject.Find`, 문자열 메시지를 사용하지 않는다.
- private 필드와 읽기 전용 public 속성으로 상태를 캡슐화한다.
- 클래스가 비대해지면 입력, 규칙, 표시, 생성 책임을 분리한다.

## UI

- 런타임 UI는 UGUI와 TextMeshPro만 사용한다.
- `OnGUI`, `GUI`, `GUILayout` 기반 런타임 UI를 금지한다.
- UI는 View가 Unity 참조를, Presenter가 화면 로직을 담당하도록 분리한다.
- Android Safe Area와 다양한 세로 화면 비율을 고려한다.

## 리소스

- `Resources.Load`와 `Resources.LoadAll`을 사용하지 않는다.
- 리소스는 Inspector 직렬화 참조, ScriptableObject 또는 씬 레지스트리로 연결한다.
- 반복 객체는 참조된 프리팹으로 미리 풀링한다.
- 외부 에셋은 상업적 사용 가능한 라이선스와 출처를 함께 보관한다.
- 미선정 리소스는 프로젝트 내부 placeholder로 명확히 표시한다.

## 주석과 명명

- 클래스, 인터페이스 및 public/protected API에 한국어 XML 문서 주석을 작성한다.
- 복잡한 알고리즘에는 코드가 무엇을 하는지보다 그 방식을 택한 이유를 기록한다.
- 코드 변경 시 오래된 주석도 함께 수정한다.
- 형식, 메서드, 속성은 PascalCase, private 필드는 `_camelCase`를 사용한다.

## 품질

- 전투 중 반복적인 `Instantiate`/`Destroy`와 관리 힙 할당을 피한다.
- 플레이 가능한 변경은 Unity 배치모드 컴파일과 실기기 빌드로 검증한다.
- 새로운 도메인 규칙에는 가능한 한 EditMode 단위 테스트를 추가한다.
- 경고를 방치하지 않고 임시 코드는 제거 조건을 기록한다.
