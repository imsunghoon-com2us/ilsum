# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 프로젝트 개요

- Unity 6 프로젝트 (에디터 버전 `6000.6.11f1`, `ProjectSettings/ProjectVersion.txt` 참고), 제품명 `ilsum`
- **최종 목표는 H5 게임(Unity WebGL 빌드)**. 원본 웹게임을 모바일 브라우저(세로 화면)에서 동작하도록 이식 중
- GitHub: `imsunghoon-com2us/ilsum` (public, `main`)

## 빌드 및 실행

- 메인 씬은 `Assets/Scenes/Game.unity` 하나뿐이며, 씬에는 카메라와 `GameBootstrap` 오브젝트만 있다. 나머지(HUD, 메시, 텍스트)는 전부 런타임에 코드로 생성한다
- 씬/머티리얼/폰트 에셋은 에디터 메뉴 **Ilsum/Setup All**(`Assets/Editor/IlsumSetup.cs`)로 재생성할 수 있다. Gamma 색 공간, WebGL 설정, 커스텀 템플릿 지정도 여기서 한다
- **WebGL 빌드**(출력 `Builds/WebGL`, gitignore 대상): 프로파일이 둘이다. 설정은 빌드마다 명시적으로 덮어쓴다
  - **Dev** — 메뉴 `Ilsum/Build WebGL (Dev)` / `IlsumBuild.BuildWebGL`. 빌드가 빠른 설정(`BuildTimes`, `OptimizeSpeed`, Strip Medium). 개발 중 확인용
  - **Release** — 메뉴 `Ilsum/Build WebGL (Release)` / `IlsumBuild.BuildWebGLRelease`. 용량 최우선(`DiskSizeLTO`, `OptimizeSize`, Strip High). 빌드가 오래 걸리므로 **배포 직전에만** 사용하고, 스트리핑 High는 반드시 브라우저 스모크 테스트(`--smoke`)로 확인
  - 배치 모드: `unity build --target WebGL --execute-method Ilsum.EditorTools.IlsumBuild.BuildWebGL[Release] -o Builds/WebGL`
  - 빌드 후 `Logs/ilsum-build-report.txt`(출력 파일 크기, 타입/에셋별 상위 크기, 포함 엔진 모듈)와 `Logs/ilsum-build.txt`(요약)가 생성된다. 에셋을 추가할 때마다 크기 증가를 확인할 것
- **배포(GitHub Pages)**: `Ilsum/Build WebGL (Dev|Release)`로 빌드한 뒤 `./Tools/deploy-pages.sh` 실행 → `gh-pages` 브랜치를 단일 커밋으로 force push (main은 건드리지 않음). Pages 소스는 `gh-pages` `/`, URL은 https://imsunghoon-com2us.github.io/ilsum/ . Pages는 `Content-Encoding` 헤더를 줄 수 없으므로 **`decompressionFallback = true`(IlsumSetup)를 유지**해야 한다. 소스 변경 직후에는 `gh api -X POST repos/imsunghoon-com2us/ilsum/pages/builds`로 Pages 빌드를 트리거해야 할 수 있음
- **에디터 작업은 `unity-mcp` 도구 사용**: 씬 조작, 콘솔 로그 확인(`Unity_GetConsoleLogs`), 에디터 코드 실행(`Unity_RunCommand`), 화면 캡처를 통한 시각 검증. 코드 변경 후 컴파일 오류도 `Unity_GetConsoleLogs`로 확인
- **빌드/테스트는 unity CLI 사용** (`~/.unity/bin/unity`): batchmode 빌드, 테스트 실행 등 헤드리스·재현 가능한 작업. 같은 프로젝트를 에디터가 열고 있으면 배치 실행이 충돌하므로, 에디터가 열려 있을 때는 위 메뉴 메서드를 에디터 안에서 실행한다
- 테스트 프레임워크(`com.unity.test-framework`)가 `Packages/manifest.json`에 없음. 테스트가 필요하면 패키지 추가 후 Test Runner 사용

### 로딩 성능 (H5)

- **측정**: `node Tools/measure-load.mjs <url> --net=4g --cpu=4 [--smoke]` — 헤드리스 Chrome(CDP)으로 캐시 없이 로딩 시간·전송량·콘솔 오류를 측정. `--smoke`는 시작→이동→공격 터치까지 확인(오류 시 종료 코드 1). 로컬은 `(cd Builds/WebGL && python3 -m http.server 8765)` 후 `http://localhost:8765/`
- **기준선(2026-11-30, Pages 배포본, 4G 1.6Mbps/CPU 4x)**: 로딩 **73.2초**, 전송 12.92MB (wasm 8.41 / data 4.41 / framework 0.07). 이 조건에서는 다운로드가 대부분이라 **전송 크기 축소가 핵심**
- **원칙**: 무거운 최적화는 기능 작업이 끝난 **릴리스 직전**에 한다(Release 빌드는 느리고, 콘텐츠가 늘면 최적화 대상이 바뀜). 대신 에셋을 추가할 때는 그 시점에 압축 설정(텍스처/오디오)을 맞추고 빌드 리포트로 증가량을 확인
- **릴리스 직전 체크리스트**:
  1. Release 프로파일로 빌드 → 기준선 대비 크기·시간 비교, `--smoke`로 회귀 확인
  2. TMP 폰트를 정적 아틀라스로 고정(원본 TTF ~1MB 제외). 개발 중엔 동적 유지(누락 글리프 발견용)
  3. 미사용 `com.unity.modules.*` 정리, URP/셰이더 변형 스트리핑
  4. 시작 시 CPU 작업 분산(`SfxSynth` 18클립 합성을 프레임 분산, 첫 화면 먼저 표시) — 실측 비중 확인 후
  5. Pages 압축 실험: `Disabled`(서버 gzip, `.wasm` 스트리밍 컴파일) vs 현재 Gzip 폴백(`decompressionFallback`) 비교
  6. 필요 시 Brotli/헤더 제어가 되는 호스팅(Cloudflare Pages 등) 검토. GitHub Pages는 `.unityweb`(`application/vnd.unity`)를 압축하지 않고 `max-age=600`
- 미사용 런타임 패키지(`com.unity.ai.inference` 등)는 제거했다. `com.unity.ai.assistant`/`com.unity.pipeline`은 unity-mcp·`unity` CLI용이므로 **제거 금지**

### 검증 시 주의 (에디터 플레이 모드)

- **에디터가 백그라운드(포커스 없음)이면 플레이어 루프가 frame 1에서 멈춘다.** 플레이 모드 진입만으로 동작을 확인했다고 판단하지 말 것
- 플레이 중 스크립트를 수정하면 도메인 리로드로 `GameBootstrap`의 비직렬화 필드가 사라진다. 코드를 고친 뒤에는 플레이 모드를 다시 시작할 것
- 포커스 없이 검증하려면 `IlsumDebugTools.SimulateAndCapture(png, 초, 너비, 높이, 시드)` 사용: 플레이 모드 없이 시뮬레이션을 결정적으로 진행(간단한 봇)하고 월드 렌더링을 PNG로 저장한다. HUD(UGUI)는 포함되지 않는다
- `unity command ...` 가 타임아웃되면(에디터 포커스 없음 등) 반복 재시도하지 말고 원인을 먼저 확인할 것

## 아키텍처 / 설정

### 이식 구조 (`Assets/Scripts/Ilsum/`)

원본 index.html 의 로직을 **UI/렌더링과 분리된 순수 C# 시뮬레이션**으로 옮기고, 렌더/HUD/입력/오디오가 이를 읽는 구조다. 시뮬레이션 좌표계는 원본과 동일(1단위 = 원본 1px, **y 아래 방향**)하고, y 뒤집기는 렌더러(`Gfx`)와 입력(`Display.ToCss`)에서만 처리한다.

- `Sim/` — `GameSim`(partial: 루프/플레이어/적 AI/이펙트 헬퍼), `Data.cs`(상수·적 테이블·콤보), `Entities.cs`. Unity 오브젝트에 의존하지 않는다. 외부로는 `OnSfx`/`OnBanner`/`OnNewGame` 이벤트와 공개 상태(`state`, `P`, `G`, 리스트들)만 노출. 객체는 풀링해 GC를 피한다(WebGL 대응)
- `Render/` — `Gfx`(즉시모드 메시 배처: 알파/가산 두 메시 = 드로우콜 2회), `SceneRenderer`(원본 canvas 드로잉 이식), `TextLayer`(월드 데미지 텍스트, TMP 풀)
- `UI/` — `HudView`(UGUI를 코드로 구성, DOM HUD 이식), `UiKit`(절차 생성 스프라이트/팩토리), `Display`(CSS px 환산), `Strings`(**한글 문자열 단일 출처**)
- `Input/GameInput` — Input System 폴링. 좌/우 화면 분할 조이스틱·탭·스와이프. 임계값은 CSS px 기준이라 원본과 동일
- `Audio/` — `SfxSynth`가 원본 WebAudio 합성(noise/tone/metal)을 오프라인 렌더링해 `AudioClip` 생성. 오디오 파일 없음
- `GameBootstrap` — 유일한 진입점. 매 프레임 `입력 → Sim.Tick → 카메라 → 렌더 → 텍스트 → HUD` 순서로 구동

### 설정/주의

- **색 공간은 Gamma** (원본 canvas 색을 그대로 재현 + 모바일 WebGL 유리). 정점 색 셰이더 `Assets/Shaders/IlsumVertexColor.shader`
- **한글 폰트**: WebGL은 시스템 폰트를 쓸 수 없어 Black Han Sans(OFL)를 TMP 동적 SDF 에셋으로 포함. 한자 `一閃`·기호 `◀▶→·`는 본 폰트에 없어 Noto Sans KR 서브셋(3KB)을 폴백으로 연결. **새 문자열을 추가하면 `Strings.All()`에 넣고 메뉴 `Ilsum/Build Font Asset` 재실행** (런타임 아틀라스 생성 방지)
- **화면 스케일**: 모든 UI/입력/카메라는 CSS px 기준. WebGL에서는 `Assets/Plugins/WebGL/IlsumWeb.jslib`로 `window.innerWidth`를 읽어 devicePixelRatio를 구한다. 커스텀 템플릿 `Assets/WebGLTemplates/Ilsum`이 DPR을 2로 제한하고 풀스크린/제스처 차단을 처리
- WebGL에서 `Application.targetFrameRate`는 설정하지 않는다(rAF 사용). 스레드·`OnAudioFilterRead`는 WebGL에서 동작하지 않으므로 사용 금지

### 프로젝트 기본 설정

- **렌더 파이프라인**: URP 17.6.0. `Assets/Settings/`에 PC/Mobile용 RP Asset·Renderer가 각각 분리되어 있음 (`PC_RPAsset`, `Mobile_RPAsset` 등). 품질 레벨별 할당은 `ProjectSettings/QualitySettings.asset`에서 관리
- **입력**: 새 Input System(`com.unity.inputsystem` 1.20.1) 사용, `activeInputHandler: 1`(새 시스템 전용). 레거시 `UnityEngine.Input` API는 사용 불가
- **UI**: `com.unity.ugui` 2.6.0 (TMP 포함, Essential Resources 임포트 완료)
- `Assets/Scenes/SampleScene.unity` 와 `Assets/TutorialInfo`는 URP 템플릿 잔재(빌드 대상 아님)
- **AI 관련 패키지**: `com.unity.ai.assistant`, `com.unity.ai.inference` 포함

## 원본 웹게임 (이식 대상 레퍼런스)

`Docs/original_webgame/index.html`(단일 파일, 약 1060줄)은 Unity로 이식할 원작 "일섬 — 타격감 액션 RPG"의 HTML5 Canvas 구현이다. 참고용이며 Unity 빌드에는 포함되지 않는다. 핵심 설계:

- **장르/흐름**: 탑다운 2D 웨이브 서바이벌 액션. 상태 `title → play → dead`. 3웨이브마다 보스(`G.wave % 3 === 0`). 웨이브당 적 수 `3 + floor(wave*1.6)`, 웨이브 2부터 dasher, 4부터 brute 등장
- **전투**: 3단 콤보(`SW` 배열: dur/hitAt/배율/넉백, 3타가 피니시 ×2.4), 대시(무적), 패리(`parryable` 윈도우 0.42초 이내), 적 텔레그래프(slam/ring/charge) 후 공격
- **타격감 연출**: hitstop, 슬로모션(`timeScale`), 화면 흔들림(`shk`), 줌, 스파크/잔상/데미지 텍스트. Unity 이식 시 이 연출 계층을 빠뜨리지 말 것
- **성장**: 골드로 atk/spd/hp 업그레이드(비용 `35*1.5^n`), 레벨/XP, 수식은 `maxHpOf`·`dmgOf`·`cost` 참고
- **적 스탯**: `ET` 테이블(grunt/dasher/brute/boss)에 반지름·HP·속도·피해·보상이 정의됨. 맵 반경 `BOUND = 620`
- **입력/UI**: 가상 조이스틱(터치) + 키보드, HUD는 DOM. 모바일 세로 화면 기준(safe-area 고려)
- **사운드**: 오디오 파일 없이 WebAudio로 합성(`noise`/`tone`/`metal`/`sfx`). Unity에서는 별도 에셋이나 합성 대체 필요

## 규칙

- 코드 주석, 커밋 메시지, 문서는 한국어로 작성하고 변수명/함수명은 영어를 사용 (전역 CLAUDE.md 규칙)
- `.meta` 파일은 에셋 GUID를 담고 있으므로 에셋 이동/삭제 시 반드시 짝을 맞춰 처리
- `Library/`, `Temp/`, `Logs/`, `UserSettings/`는 Unity가 생성하는 폴더이므로 수정 금지 (버전 관리 시 제외 대상)

## 스프라이트 제작 워크플로 (픽셀아트)

- 캐릭터/적 스프라이트는 **16x24 도트, 32x32 셀 중앙(FootRow=28), 프레임별 직접 도트**(`Assets/Scripts/Ilsum/Render/Art/`의 ASCII 배열)로 정의한다. 미러/자동 생성 금지
- 흐름: 내가 초안 → `Docs/Art/<이름>/`에 PNG 내보내기 → 사용자가 `Docs/Art/<이름>_fix/…_revised_sprites/frames/*.png`로 손질 → **`python3 Tools/png2ascii.py <frames 폴더> <접두어> [out.txt]`** 로 C# 배열 변환 후 그대로 적용(팔레트에 없는 색이면 오류). 적용 후 `IlsumDebugTools.ExportAtlas`로 아틀라스를 뽑아 원본 PNG와 픽셀 일치를 검증한다
- 스타일 기준은 사용자 수정 전사: 정면 눈 2개/측면 눈 1개, 굵은 검정 외곽선, 15~18색, 큰 주먹, 22행. 자세한 내용은 `Docs/ROADMAP.md`
