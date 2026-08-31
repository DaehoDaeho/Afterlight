# Afterlight Android release build

Unity 메뉴 `Afterlight > Build > Validate Android Release Settings`에서 키 없이 공개 설정을 검사할 수 있다.

Google Play 업로드용 AAB를 만들 때는 Unity를 시작한 프로세스에 다음 환경변수를 제공한다.

- `AFTERLIGHT_KEYSTORE_PATH`: 프로젝트 밖에 보관한 업로드 키스토어의 절대 경로
- `AFTERLIGHT_KEYSTORE_PASSWORD`: 키스토어 비밀번호
- `AFTERLIGHT_KEY_ALIAS`: 업로드 키 별칭
- `AFTERLIGHT_KEY_ALIAS_PASSWORD`: 키 별칭 비밀번호
- `AFTERLIGHT_VERSION_NAME`: 선택 항목, 예: `1.0.0`
- `AFTERLIGHT_VERSION_CODE`: 선택 항목, 양의 정수이며 배포할 때마다 증가

설정 후 `Afterlight > Build > Android Signed Release AAB`를 실행하면
`Builds/Android/Release/Afterlight.aab`가 생성된다. 빌드 로그에는 파일 크기와 SHA-256이 기록된다.

비밀번호를 소스, PowerShell 기록, 문서, Unity 씬 또는 `ProjectSettings`에 직접 저장하지 않는다.
키스토어는 프로젝트 폴더 밖의 암호화된 저장소와 별도 백업 위치에 각각 보관한다.
