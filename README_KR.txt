학생용 XR 프로젝트 통합 패치

1. Unity를 종료하고 ZIP을 별도 폴더에 풉니다.
2. 압축을 푼 Assets 폴더를 기존 프로젝트 루트(Assets, Packages, ProjectSettings가 있는 폴더)에 복사합니다. XRPushButton.cs 덮어쓰기를 허용합니다. 같은 경로에 직접 수정한 파일이 있으면 먼저 백업하세요.
3. Unity에서 File > Build Settings를 열고 Scenes In Build에 Assets/Intro.unity를 추가해 0번에 놓습니다. Assets/XRI_Examples_Main_NoSetup_NoClimb.unity도 목록에 추가하고 두 씬 모두 체크합니다.
4. 목적지를 바꾸려면 Intro 씬의 Intro Menu > Intro Scene Loader > Next Scene Name에 대상 씬 이름을 입력하고 저장합니다. 해당 씬도 빌드 목록에 추가하고 체크하세요.
5. Intro 씬에서 Play 후 컨트롤러로 실습 시작 버튼을 클릭합니다. Quest 2에 설치하려면 Android Build And Run을 실행합니다.
