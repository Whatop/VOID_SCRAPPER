# VOID SCRAPPER — 두 PC 작업 기준과 채팅 분담

## 로컬 환경 준비

1. 같은 원격 저장소 `https://github.com/Whatop/VOID_SCRAPPER.git`를 사용한다.
   작업 전에 현재 브랜치, 커밋, 미커밋 변경을 확인한다. 아래 검증 커밋은
   당시 기준이며, 이후 작업에서도 그 커밋으로 되돌리라는 뜻은 아니다.
2. `Assets`와 `.meta`, `Packages`, `ProjectSettings`를 함께 가져온다.
   프로젝트 루트의 `Library`와 `Temp`는 복사하지 않아도 된다.
   이 규칙은 저장소에 포함된 `ArtTools/Aseprite/Temp` 자료와 구분한다.
3. `ProjectSettings/ProjectVersion.txt`가 지정한 Unity `6000.0.69f1`을 사용한다.
   노트북 환경 준비 중 Unity 버전까지 올리지 않는다.
4. Unity에서 패키지 복원 완료, Console 컴파일 오류 여부,
   기존 `Assets/01_Scenes/Boot.unity`의 Play Mode 진입을 확인한다.
   확인 후 Play Mode를 종료하고 Console을 다시 확인한다.
5. Aseprite는 `--version`과 기존 소스의 PNG 한 장 내보내기로 확인한다.
   기존 아트 전체를 재생성하지 않는다.

### Aseprite 경로

- 이번 노트북에서 확인한 실행 파일:
  `C:\Program Files (x86)\Steam\steamapps\common\Aseprite\Aseprite.exe`
- 일부 기존 생성 스크립트는
  `D:\SteamFolder\steamapps\common\Aseprite\Aseprite.exe`를 참조한다.
- `-AsepritePath`가 있는 스크립트는 실행할 때 해당 기기의 경로를 전달한다.
- 경로가 고정된 스크립트는 실제로 사용할 때 해당 스크립트만 기기별 설정을
  읽도록 수정한다. 이번 확인에서는 생성 스크립트나 설정 방식을 바꾸지 않았다.

## 채팅 분담

| 구분 | 담당 범위 |
| --- | --- |
| 총괄·작업 프롬프트 | 이번 주 우선순위, 범위, 최종 결정. 확정 사항은 저장소 문서에 기록한다. |
| 기획·밸런스 | 규칙, 콘텐츠, 스토리. 대사·이벤트 작업이 지속될 때만 스토리·연출을 분리한다. |
| Unity 개발·통합 | 전투, UI 동작, 저장 구현. 큰 작업이 겹치면 보스 패턴 수정처럼 결과물 단위의 임시 채팅으로 나눈다. |
| 아트·UI·이펙트 | 스프라이트, UI 시안, VFX 스타일. 맵 작업이 지속적으로 별도 진행될 때만 환경·맵을 분리한다. |
| QA·검증 — 필요 시 | 빌드 점검과 요청된 범위의 검증. |
| 코드 역추적·학습 — 필요 시 | 코드를 바꾸지 않고 흐름과 책임을 이해하는 작업. |

같은 씬·프리팹은 한 채팅만 수정한다. UI 시안은 아트가, 버튼 동작과 화면
연결은 개발이 맡는다. 노트북에서 기존 역할별 채팅이 조회되지 않아, 사용자 요청으로
현재 대화를 `VOID SCRAPPER · 총괄·작업 프롬프트`로 재사용하고 나머지 역할별
채팅 5개를 같은 프로젝트에 생성했다. 상시 4개와 필요 시 사용하는 2개로 운영한다.
다른 PC에서는 `main`을 동기화해 이 문서를 확인한다.

## 2026-12-20 노트북 확인 결과

| 확인 항목 | 결과 | 근거 및 한계 |
| --- | --- | --- |
| Git 원격·커밋 | PASS | 로컬 `main`과 GitHub에서 조회한 원격 `main` 모두 `e6c6ff5116f13468ddfa8b4e29ba61b017a49d60`. |
| 시작 작업 트리 | PASS | 확인 시작 시 미커밋 변경 없음. 이 문서는 확인 후 추가했다. |
| 프로젝트 파일 추적 | PASS | `Assets`의 `.meta` 6,443개, `Packages` 파일 488개, `ProjectSettings` 파일 27개 추적 확인. Unity 참조 무결성 검증을 의미하지 않는다. |
| 재생성 폴더 제외 | PASS | 루트 `Library`와 `Temp`의 Git 추적 파일 0개. |
| Unity 지정 버전 실행 | PASS | 사용자가 연 현재 프로젝트의 Boot 창과 Editor 로그에서 `6000.0.69f1`, 리비전 `5f8607f5118b` 확인. |
| Unity 패키지 복원 | PASS | 캐시에서 상태 복원 후 69개 패키지 등록 완료. UPM 목록 요청 성공, 복원 오류 발견 없음. 전체 패키지를 새로 다운로드하는 검증은 하지 않았다. |
| Unity 스크립트 컴파일 | PASS | Editor 로그의 `Tundra build success`, 스크립트 컴파일 완료 확인. C# 컴파일 오류 발견 없음. 기존 코드의 컴파일 경고는 남아 있다. |
| 기존 씬 Play Mode | PASS — 사용자 조작 + 로그 | Boot에서 Play 진입, 메인 메뉴 실행과 Settlement 씬 로드, 종료 시 편집용 백업 씬 복원 기록 확인. 사용자가 화면 정상 표시를 확인했다. 확인 구간에서 런타임 오류·예외 발견 없음. |
| Aseprite 버전 | PASS | `--version`: `Aseprite 1.3.18.7-x64`, 종료 코드 0. |
| Aseprite PNG 내보내기 | PASS | 기존 커서 소스의 첫 프레임을 64×64 PNG 한 장으로 내보냄. 종료 코드 0, PNG 시그니처·크기와 이미지 확인, 원본 파일 변경 없음. |

셸의 `git ls-remote`는 네트워크 오류로 실패했지만, 연결된 GitHub 도구로
원격 `main` 커밋을 확인했다. 이후 사용자 권한 설정 변경 후 같은 셸에서
`git fetch origin main`이 성공했고, 문서 커밋 전 로컬·원격 커밋 일치를 확인했다.

사용자가 Unity를 열고 실행을 명시적으로 승인한 뒤, 창 목록과 현재 Editor 로그로
프로젝트·버전·Boot 씬 로드를 확인했다. 다만 UI 도구는 창 조회 단계에서 여전히
`Computer Use was not approved to use unity`로 거부되었다. 추가 거부 사유는
제공되지 않았다. Console 화면 직접 확인과 Play·Stop 버튼 조작은 수행하지 못했다.
사용자가 Play·Stop을 조작했고 화면이 정상적으로 나온다고 확인했다.
패키지·컴파일 결과는 현재 Editor 및 UPM 로그에, Play Mode 결과는 사용자 확인과
해당 실행 구간의 로그에 근거한다. Test Runner, 전체 QA, 캠페인 완료 검증은 하지 않았다.

테스트 원본:
`ArtTools/Aseprite/Output/44_CursorEquipmentUI/Sources/00_Default.aseprite`

로컬 증거는 Git에서 제외된 `Logs/LaptopSetup-20261220/`에 있다:
`aseprite-version.log`, `aseprite-export.log`, 각 stderr 로그,
`aseprite-smoke.png`. 내보내기 stdout/stderr는 비어 있었다.
Unity 확인 증거는 `Unity-Editor-before-play.log`, `Unity-upm.log`,
`Unity-play-baseline.json`이다. Editor 로그 166–242행은 패키지 복원·등록,
579행은 빌드 성공, 693행은 스크립트 컴파일 완료, 1690행은 Boot 씬 로드 기록이다.
`Unity-play-segment.log`는 이후 1,098행의 실행 구간을 보존한다.
3행은 Play Mode 진입, 82행은 메인 메뉴 음악 재생, 209행은 Settlement 씬 로드,
1088행은 종료 시 `Temp/__Backupscenes/0.backup` 복원 기록이다.

게임 코드, 씬, 프리팹, 패키지, Unity 버전, 기존 아트는 변경하지 않았다.
Unity 확인 재개 시 이미 존재한 `VOID_SCRAPPER.slnx` 삭제 상태는 건드리지 않았다.
요청한 환경 확인은 완료했다. 기존 컴파일 경고는 이번 환경 확인 범위에서 수정하지 않았다.
