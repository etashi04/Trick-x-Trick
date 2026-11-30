# 트릭 × 트릭 한국어 패치

Steam판 **Trick × Trick** 비공식 한국어 패치 저장소입니다.

현재 정식 배포 버전은 `v1.0.0`이며 Steam 앱 ID `4322230`, 게임 빌드 `24745098`, Windows 64비트 환경에서 확인했습니다.

[Steam 공식 상점](https://store.steampowered.com/app/4322230/)

<img width="850" height="478" alt="타이틀 화면" src="assets/screenshots/01-title.jpg" />
<img width="850" height="478" alt="게임 연출 화면" src="assets/screenshots/02-cutin.jpg" />
<img width="850" height="478" alt="한국어 재판 화면" src="assets/screenshots/03-trial.jpg" />

## 배포본

[최신 릴리스](https://github.com/etashi04/Trick-x-Trick/releases/latest)에서 다운로드할 수 있습니다.

- [TrickTrick_Korean_Patch_v1.0.0.zip](https://github.com/etashi04/Trick-x-Trick/releases/download/v1.0.0/TrickTrick_Korean_Patch_v1.0.0.zip): GUI 설치기를 통한 자동 설치·원본 복구
- [TrickTrick_Korean_Patch_Manual_v1.0.0.zip](https://github.com/etashi04/Trick-x-Trick/releases/download/v1.0.0/TrickTrick_Korean_Patch_Manual_v1.0.0.zip): 게임 설치 폴더에 직접 복사
- `SHA256SUMS.txt`: 배포 ZIP 무결성 확인용 체크섬

게임을 종료한 상태에서 둘 중 하나만 설치하세요. GitHub의 `Source code` ZIP에는 설치 파일이 없습니다.

## 자동 설치

1. 자동 설치 ZIP을 게임 폴더 밖에 모두 압축 해제합니다.
2. `트릭 × 트릭 한국어 패치 v1.0.0.exe`를 실행합니다.
3. `TrickTrick.exe`가 있는 게임 폴더를 선택하거나 입력하고 **검사 → 한국어 패치 설치**를 누릅니다.
4. 완료 후 Steam에서 게임을 실행합니다.

게임 폴더는 Steam 라이브러리 → 게임 속성 → 설치된 파일 → 찾아보기에서 열 수 있습니다. 다른 패치나 모드를 사용 중이라면 해당 파일을 보관하고 Steam 파일 무결성 검사로 원본을 복구한 뒤 설치하세요.

## 수동 설치

게임을 종료하고, 기존 자동 패치가 있다면 먼저 해당 설치기로 원본을 복구하세요.

1. 수동 설치 ZIP을 모두 압축 해제하고 `패치파일` 폴더를 엽니다.
2. 덮어쓸 원본 파일을 게임 폴더 밖에 경로 구조 그대로 백업합니다.
3. 안의 `TrickTrick_Data` 폴더를 `TrickTrick.exe`가 있는 경로에 복사하여 병합·덮어씁니다. `패치파일` 폴더 자체를 넣거나 `TrickTrick_Data` 안에 한 번 더 넣지 않습니다.
4. Steam에서 게임을 실행합니다.

수동판은 원본을 자동으로 백업하지 않습니다.

## 복구

- 자동판: 게임 종료 후 같은 설치기에서 게임 폴더를 선택하고 **원본으로 돌아가기**를 누릅니다. `_TrickTrick_KR_Backup_v1.0.0`의 백업은 보존하세요.
- 수동판: 게임 종료 후 설치 전에 백업한 원본 파일을 같은 위치에 덮어씁니다. 수동 설치만 한 경우 자동 설치기의 복구에 필요한 백업이 없습니다.
- 원본 백업이 없거나 손상되었을 때, 또는 게임 업데이트 후에는 Steam의 **속성 → 설치된 파일 → 게임 파일 무결성 검사**로 원본을 복구합니다.

패치는 저장 데이터와 게임 설정을 변경하지 않습니다.

## 주의

- 원작자·개발사·배급사와 무관한 비공식 한국어 팬 패치입니다.
- 게임 업데이트 후 호환되지 않을 수 있습니다.
- 배포 파일은 `SHA256SUMS.txt`로 무결성을 확인할 수 있습니다.
- 게임 본편은 별도로 구매해야 합니다. 사용한 글꼴의 라이선스는 [THIRD_PARTY_NOTICES.txt](THIRD_PARTY_NOTICES.txt)에 있습니다.
- 본편 전체와 후일담, 프로필·증거품·용어집·인물관계도, 주요 UI·이미지, 작가 후기를 포함합니다. 일부 배경 속 문자와 엔딩 크레딧은 원문을 유지합니다.
- 직접 플레이 확인은 1·2장까지입니다. 5·6장은 구간을 나눈 자동 진행으로 확인했으며, 전 장의 번역·더빙·연출을 사람이 직접 확인한 완주 검수는 아닙니다.
- 미서명 설치 EXE와 패치 DLL이 포함되어 Windows 스마트 앱 컨트롤에서 실행을 차단할 수 있습니다. 차단 원인과 대상 파일을 먼저 확인하고 동봉 README의 안내를 참고하세요. 설치 EXE만 차단되면 수동판을 사용할 수 있지만, 패치 DLL이 차단되는 경우에는 수동판으로 해결되지 않습니다. 설치기는 보안 설정을 변경하지 않습니다.
- 문제는 [Issues](https://github.com/etashi04/Trick-x-Trick/issues)에 패치 버전, 게임 빌드, 발생 상황과 재현 방법을 함께 남겨 주세요. 제목에 스포일러를 쓰지 말고 본문에 스포일러 여부를 표시해 주세요.
