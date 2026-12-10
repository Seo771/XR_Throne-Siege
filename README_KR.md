# XR 학생 실습용 프로젝트

## 열기
1. ZIP 파일 전체를 압축 해제합니다.
2. Unity Hub에서 Add / Open으로 XR_Student_Minimal 폴더를 선택합니다. Assets 폴더 자체를 선택하지 마세요.
3. Unity 2021.3.45f2로 엽니다. Android 기기 빌드 실습에는 해당 에디터의 Android Build Support가 필요합니다.
4. 최초 실행에는 인터넷 연결이 필요합니다. Unity가 Packages 설정에 따라 패키지를 내려받고 Library 캐시를 생성합니다.
5. Assets/XRI_Examples_Main_NoSetup_NoClimb.unity를 열고 Play를 누릅니다.

## 포함 내용
- Setup과 Climb 구역을 제외한 실습 씬 1개
- 씬 및 XR 시뮬레이터가 참조하는 프리팹 108개와 관련 모델·머터리얼·오디오
- 한글 안내문, 한글 폰트, XR 입력 및 이동 설정
- XR Device Simulator와 OpenXR/Oculus 설정
- 원본 에셋과 글꼴의 라이선스

## 용량 절감
- Library, Logs, Temp, UserSettings, 문서 이미지, 다른 씬, 미참조 에셋 제외
- IDE 연동, Timeline, 테스트 도구의 불필요한 직접 패키지 의존성 제외
- 소품 텍스처 14개를 최대 512px로 축소 (원본 작업 프로젝트에는 적용하지 않음)
- 환경 경량화 버전 사용
- 조명 데이터와 한글 글꼴 원본은 화면 표시 및 학생의 텍스트 수정에 필요하여 유지

압축을 해제한 프로젝트 크기와 최초 실행 이후의 크기는 다릅니다. Library 캐시와 패키지 다운로드로 디스크 사용량이 늘어나는 것은 정상입니다.

## 확인 범위
- 배포 씬 1개와 빌드 씬 설정 일치 확인
- 프로젝트 내 에셋 GUID 및 .meta 보존 확인
- 정리로 발생한 텍스트 직렬화 에셋 참조 누락 0건
- Unity 실행 검증은 실행 환경의 로컬 캐시 접근 오류로 완료하지 못했습니다. 수업 배포 전에 해당 Unity 버전에서 씬을 열고 Play 및 사용할 HMD 입력을 확인하세요.

원본 작업 프로젝트는 변경하지 않았습니다.