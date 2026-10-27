# 접어봐 AR (FoldAR)

책상 위에 펼친 전개도가 눈앞에서 접히는 AR 공간 지각 퀴즈.
지능형증강현실시스템 중간 프로젝트 프로토타입.

- Unity 6000.3.22f1 · AR Foundation 6.5 · ARCore · URP
- Android (ARCore 지원 기기, Android 8.0 이상)

## 기능

| 모드 | 내용 |
|---|---|
| 모양 맞히기 | 전개도를 보고 보기 4개 중 어떤 입체가 될지 고르면, 전개도가 접히면서 정답 공개 |
| O/X | 정사각형 6개 전개도가 정육면체가 될지 맞히기. 안 되면 겹치는 면이 빨갛게 표시 |

입체: 정육면체(2종), 직육면체, 삼각기둥, 사각뿔, 삼각뿔.
접힌 입체는 한 손가락 드래그로 회전, 두 손가락으로 확대·축소.

## 실행 방법

1. Unity Hub > Add > 이 폴더(`FoldAR`) 선택, 6000.3.22f1로 열기
2. `Assets/Scenes/FoldQuiz.unity` 열기
   - 씬이 없으면 메뉴 **FoldAR > Build Scene** 실행
3. 폰 연결 후 File > Build Profiles > Android > **Build And Run**
   - 또는 메뉴 **FoldAR > Build Android APK** 실행하면 `Builds/FoldAR.apk` 생성

에디터에서 테스트할 때는 XR Simulation을 켜면 마우스 클릭으로 배치, 드래그로 회전, 휠로 확대할 수 있음.

## 스크립트 구성

| 파일 | 역할 |
|---|---|
| `NetDef.cs` | 전개도 데이터 구조, 면 붙이기 도우미 (격자, 직사각형, 정삼각형) |
| `NetLibrary.cs` | 퀴즈 문제 목록 (전개도 정의) |
| `NetFolder.cs` | 면 메시 생성, 경첩 회전으로 접기·펴기, 겹침 검사 |
| `QuizManager.cs` | 문제 출제, 정답 판정, 점수 |
| `QuizUI.cs` | 퀴즈 화면 UI (코드로 생성) |
| `NetPlacer.cs` | 평면 인식, 인디케이터, 터치 배치 (수업 ObjectManager 응용) |
| `ShapeTouchController.cs` | 회전·확대 (수업 TouchController 응용) |
| `Editor/FoldARBuilder.cs` | 씬 자동 생성, APK 빌드 메뉴 |

## 접기 원리

각 면은 부모 면 모서리에 놓인 경첩(Hinge) 오브젝트의 자식이다.
경첩을 모서리 방향 축으로 회전하면 그 면과 자식 면들이 함께 접힌다.

접는 각도 = 180° − 이면각

| 입체 | 이면각 | 접는 각도 |
|---|---|---|
| 정육면체·직육면체 | 90° | 90° |
| 삼각기둥 옆면끼리 | 60° | 120° |
| 사각뿔 밑면-옆면 | 54.74° | 125.26° |
| 정사면체 | 70.53° | 109.47° |

## 문제 추가하기

`NetLibrary.cs`에 추가. 정사각형 전개도는 격자 문자열로 쉽게 만들 수 있다.

```csharp
list.Add(NetBuilder.FromGrid(Cube, null, null,
    ".X..",
    "XXXX",
    ".X.."));
```

O/X 문제는 정답을 적을 필요 없이, 앱이 직접 접어 보고 면이 겹치는지로 판정한다.
