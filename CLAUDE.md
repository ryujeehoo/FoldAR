# CLAUDE.md

## 이 저장소는 무엇인가

**입체파 키드 (FoldAR)** — 6~8세용 AR 공간감각 게임. 책상 위에서 전개도를 접고 펼친다.
지능형증강현실시스템 수업 프로젝트 (중간: 전개도 퀴즈, 기말: 큐브·칠교 놀이 추가).

- Unity 6000.3.22f1 · AR Foundation 6.5 · ARCore · URP
- Android (ARCore 지원 기기, Android 8.0+)

기능과 스크립트별 역할은 README 의 표에 있다. 스크립트를 추가·삭제하면 그 표도 함께 고친다.

## 빌드 & 테스트

에디터 메뉴 **FoldAR** 에 모여 있다 (`Assets/Editor/`).

| 메뉴 | 하는 일 |
| --- | --- |
| Build Scene | 씬 자동 생성 (`Assets/Scenes/FoldQuiz.unity` 가 없을 때) |
| Build Android APK | `Builds/FoldAR.apk` 생성 |
| Run Self Test | 폰 없이 에디터 플레이 모드에서 자동 테스트 (큐브·레슨·칠교·전개도) |
| Export UnityPackage | 패키지 내보내기 |

명령줄 자동 테스트:

```bash
Unity -batchmode -projectPath . -executeMethod FoldARSelfTestRunner.Run -testOut FoldARSelfTest.txt
```

결과 파일 마지막 줄이 `ALL PASS` 여야 한다 (실패 시 종료 코드 1).
화면 캡처는 `-executeMethod FoldARSelfTestRunner.RunScreens -testOut <폴더>` (`-nographics` 없이).

## 구조

- 모든 UI·아이콘은 **코드로 생성**한다 (`QuizUI.cs`, `Icons.cs`). 에셋 파일보다 코드 수정을 우선한다.
- 접기: 각 면은 부모 면 모서리의 경첩(Hinge) 자식. 접는 각도 = 180° − 이면각 (`NetFolder.cs`).
- 문제 추가는 `NetLibrary.cs` (`NetBuilder.FromGrid` 격자 문자열). O/X 정답은 앱이 직접 접어 겹침으로 판정한다.

### `Sim/` — 생성 데이터는 손으로 고치지 않는다

좌표 데이터는 파이썬 스크립트가 **검증한 뒤** C# 로 출력한다. 해당 `.cs` 를 직접 고치지 말고 스크립트를 고쳐 다시 생성한다.

| 스크립트 | 출력 |
| --- | --- |
| `challenge_nets.py` | `Assets/Scripts/ChallengeNets.cs` (겹침·재접기 검사 통과분) |
| `tangram_puzzles.py` | `TangramPuzzle.cs` 에 붙일 퍼즐 데이터 (겹침·실루엣 검사 후 출력) |
| `tangram_pictures.py` | 칠교 그림(집·물고기 등) 조각 배치 검사 |
| `cubesim.py`, `cube8.py` | 큐브 회전·8단계 해법 검증 (Unity 쿼터니언과 같은 회전식) |
| `make_sounds.py` | `Assets/Resources/Sounds` 효과음 WAV 합성 |

스크립트는 어느 폴더에서 실행해도 된다. 절대 경로를 넣지 말고 `os.path.dirname(os.path.abspath(__file__))` 기준으로 쓴다.

## 작업 원칙

- `Library/`, `Builds/`, `*.csproj`, `*.sln`, `*.apk` 는 커밋하지 않는다 (`.gitignore`).
- 에셋을 옮기거나 지울 때는 `.meta` 파일도 함께 처리한다.
- 대상은 6~8세. 화면 문구는 쉬운 한국어로 쓴다.
