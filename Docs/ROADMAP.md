# 일섬(一閃) Unity H5 이식 — 진행 현황 & 로드맵 (컴팩션 인계용)

## ▶ 이번 실행 범위 (사용자 요청: "로드맵 저장해주고 전사 재설계 진행해줘")
**Context**: 전사 16x24 도트가 "못생기고 어색함, 정면 눈 간격이 넓음, 측면 눈이 뒤쪽, 대칭이 부자연스러움" 피드백을 받았다. 원인은 반폭 미러(`Sprites32.Mirror8`)로 만든 대칭 구조. 참고 이미지(`Docs/Reference_Images/20230411222754_198984.jpg` 하단 6인)처럼 비대칭 3/4 포즈로 다시 찍는다.
1. **로드맵 저장**: 이 문서의 §1~§7을 `Docs/ROADMAP.md`로 저장(한국어, 진행 표 갱신 가능하게). 커밋 포함.
2. **전사 재설계**(§5 "개정 4" 규칙 그대로): `Assets/Scripts/Ilsum/Render/Art/ArtHeroes.cs`에서 `Mirror8`/`Lit`/`Remap` 사용을 제거하고 16x24 전폭 ASCII 9프레임(`hero_w_{down,up,side}{0,1,2}`, 이름·셀·FootRow=28 불변 → `SceneRenderer` 수정 불필요)을 직접 작성. 걷기 2는 1을 단순 반전하지 않고 3/4 방향 유지(필요 시 다리 부분만 교체). `Sprites32.Stack/Over/Fix` 재사용.
3. **검증**: `IlsumDebugTools.ExportAtlas` → 스크래치패드 PIL로 전사 프레임 확대 시트 + 참고 이미지 동일 배율 비교 → 체크리스트 자체 점검 2~3회 → `SimulateAndCapture(DPR2)` 게임 장면 캡처 → `Unity_GetConsoleLogs`로 행 길이 경고/컴파일 오류 0 확인 → 사용자에게 확대 시트+게임 장면 보고 후 커밋(푸시는 요청 시).

> 작성 시점 기준. 새 세션/컴팩션 후에는 이 문서 → `CLAUDE.md` → `git log` 순으로 읽으면 바로 이어갈 수 있다.

## 1. 프로젝트 개요
- **목표**: 원작 HTML5 웹게임 "일섬"(`Docs/original_webgame/index.html`)을 Unity 6(6000.6.11f1) **WebGL(H5)** 로 이식해 모바일 브라우저(세로)에서 서비스. 현재 비주얼을 **FF 픽셀 리마스터풍 손도트**로 리스킨하고, **전사/발키리/마법사 3직업 선택 + 직업별 기술**을 추가하는 중.
- **저장소**: `imsunghoon-com2us/ilsum` (public). **배포**: GitHub Pages `https://imsunghoon-com2us.github.io/ilsum/` (gh-pages 브랜치, `Tools/deploy-pages.sh`).
- **저작권 원칙**: 원작(FF 등) 이미지/팔레트/이름 복사 금지, 스타일만 차용한 오리지널 아트. 게임 제목은 "일섬".
- **언어/규칙**(CLAUDE.md): 응답/주석/커밋/문서 한국어, 변수·함수명 영어. 커밋 trailer `Co-Authored-By: Claude Sonnet 5.5`. `.claude/`, `.mcp.json`은 절대 커밋하지 않음.

## 2. 완료된 작업 (커밋 타임라인)
| 단계 | 내용 | 커밋 |
|---|---|---|
| 이식 | 원본 로직을 순수 C# 시뮬(`GameSim`)로 이식, 메시 배처 렌더(`Gfx`), UGUI HUD, Input System 입력, WebAudio 합성 사운드 → `SfxSynth`, 한글 폰트(Black Han Sans + Noto 서브셋), 모바일 풀스크린 WebGL 템플릿 | `99f4a81` |
| 배포 | GitHub 푸시, **GitHub Pages 배포**(`Tools/deploy-pages.sh`, `decompressionFallback=true` 필수) | `4f79852` (푸시됨) |
| 로딩 준비 | 빌드 프로파일 Dev/Release(`IlsumBuild`), 빌드 리포트(`IlsumBuildReport`), `Tools/measure-load.mjs`, `com.unity.ai.inference` 제거. 기준선 **73.2s/12.92MB → 67.7s/11.89MB** (4G·CPU4x) | `98874e7` |
| 리스킨 M1 | 저해상도 RenderTexture **픽셀 퍼펙트 파이프라인**(`PixelView`), 서브픽셀 스크롤, 스프라이트 아틀라스(`PixelArt`), 레이어형 `Gfx`, 던전 비주얼 | `393326f`, `b9631af` |
| 리스킨 M2a | 48px 프로시저럴 페인터 샘플(→ "픽셀 느낌 부족" 피드백으로 폐기) | `8bc16c9` |
| 리스킨 M2a′ | 32px ASCII 손도트 전환, 16px 타일(바닥 6종 저대비·벽·횃불 3프레임), 걷기 3프레임 체계 | `f99f0db` |
| 리스킨 M2a″ | **16x24 굵은 도트**(참고 이미지 규격), 전사/고블린 재작성(미러+광원 치환) | `6aa6e3f` (HEAD, **로컬만 — 푸시 안 됨**) |

> **미푸시 커밋**: `98874e7`, `393326f`, `b9631af`, `8bc16c9`, `f99f0db`, `6aa6e3f`. **공개 Pages 사이트는 아직 초기 벡터 버전**(푸시/배포는 사용자 요청 시에만).

## 3. 현재 코드 구조 & 핵심 상수 (`Assets/Scripts/Ilsum/`)
- `Sim/` : `GameSim`(partial), `Data.cs`(**`TilePx=16`, `TilesAcross=27`, `WorldPerPx≈2.87`**), `Entities.cs`(Body.walk, Enemy.moving 등). 좌표계는 원본과 동일(1단위=원본 1px, y 아래).
- `Render/` : `PixelView`(RT, 정수배 k, 서브픽셀 스크롤), `Gfx`(레이어 5: Ground/Shapes/Sprites/Overlay/Additive), `SceneRenderer`(타일·적·영웅·무기(벡터)·FX), `TextLayer`(월드 텍스트는 HUD 캔버스), `PixelArt`(512 아틀라스, `Grid/Pixels/PixelsWithFlash`, 에디터에선 읽기 가능).
- `Render/Art/` : `Sprites32`(Mirror/Mirror8/Flip/Flip16/Over/Remap/Stack/Center16 + 행 길이 검사), `ArtHeroes`(전사 16x24, 32x32 셀 중앙, FootRow=28), `ArtEnemies`(고블린 16x24), `ArtSprites`(유령/악마/사신 **임시 2배 확대**, 코인/화염구), `ArtTiles`(16px 손도트).
- `UI/` : `HudView`(UGUI, 월드 이미지 RawImage + 서브픽셀 오프셋), `UiKit`, `Display`, `Strings`. 폰트 에셋은 아직 Black Han Sans.
- 걷기 프레임 규칙: 0=서기, 1=왼발, 2=오른발(1의 좌우 반전). 4박자(0→1→0→2). 적은 `Enemy.moving`일 때만 걷기.
- 스케일: 모바일 DPR2 → k=5(도트 2.5 CSS px), RT≈156x338. 영웅 본체 약 69 월드단위. 시뮬 수치(충돌 반경 등)는 불변.

## 4. 사용자 피드백 히스토리 (결정 사항)
1. 캐릭터 크기 한 단계 키우기, 움직일 때 배경이 거슬림 → 서브픽셀 스크롤 + 저대비 바닥.
2. "해상도가 너무 낮아 보임" → 48px 시도 → "**너무 매끈, 픽셀 느낌 부족**".
3. **FF6 느낌, 손도트** 요청 → 32px 손도트 → "디자인이 맘에 안 듦" + **참고 이미지(FF 픽셀 리마스터 캐릭터 시트 2장, `Docs/Reference_Images/`)**.
4. 선택: **16x24급 굵은 도트**, 직업 모티브 제안안(전사 붉은 도복·머리띠 / 발키리 파란 날개 투구·창·방패 / 마법사 뾰족 모자·로브·빛나는 눈), 범위 = **캐릭터+배경+UI(FF 윈도우 메뉴풍)**.
5. **최신 피드백(전사)**: 못생기고 어색함 / **정면 눈 간격 너무 넓음** / **측면 눈이 너무 뒤쪽** / **좌우 대칭 아닌 편이 자연스러움** / 새 참고 이미지(주인공 6인) 따라가기.

## 5. 로드맵 (남은 작업)
### ▶ 다음: 전사 재설계 ("개정 4")
**참고 이미지 분석(5배 확대)**: 16x24 캔버스는 이미 일치. 차이는 **포즈·얼굴 배치·머리 덩어리감**. 전원이 **3/4 뷰로 몸을 틀고** 걷는/달리는 자세(한쪽 다리 뒤로, 굽힌 팔 + 큰 주먹, 앞 어깨가 더 크고 낮음). 얼굴은 진행 방향으로 돌아가 **눈이 진행 쪽 가장자리에 모이고(두 눈 간격 1~2도트)**, 코는 1도트 돌기, 입은 아주 작음. 머리는 몸의 ~45%, 이마를 덮는 비대칭 앞머리 + 뒤로 삐죽한 뭉치 + 가로 하이라이트 띠. 외곽선은 거의 검정·끊김 없음, 피부 3톤·옷 3톤·포인트색, 스프라이트당 14~18색.
**원인 진단**: 반폭 미러라 눈이 양 끝에 대칭 → 눈 간격 과대 / 측면 눈이 얼굴 앞 가장자리에서 3~4칸 뒤 / 윗선 대칭 스파이크가 왕관처럼 보임 / 팔이 몸에 붙은 막대·대칭 다리.
**설계 규칙**: ① **미러 금지**, 16x24 전폭 직접 ② 뷰 3종 모두 3/4(정면=얼굴 오른쪽, 측면, 후면), 좌향은 flipX ③ 눈 간격 ≤2, 눈은 얼굴 진행 가장자리 ≤2도트 안쪽, 코 1도트, 입 1~2도트 ④ 비대칭 앞머리+삐죽 뭉치+하이라이트 2줄 ⑤ 앞 어깨 크게·팔 굽힘·큰 주먹·서기 프레임도 약한 스트라이드 ⑥ 외곽선 연속·3톤·≤18색·좌상단 광원 ⑦ 전사 디자인 유지(붉은 옷·금 허리띠·머리띠·주황갈색 머리).
**작업 방식**: 정면 서기 → 참고 이미지와 **같은 배율로 나란히 비교**(스크래치패드 PIL 시트) → 체크리스트 자체 점검 2~3회 → 측면/후면/걷기 확장 → DPR2 게임 캡처로 실제 크기 확인 → 사용자에게 확대 시트+게임 장면 함께 보고. 품질이 안 오르면 얼굴/포즈 변형 2~3안을 시트로 제시해 선택받기.
**수정 파일**: `ArtHeroes.cs`(전사 9프레임 전폭 ASCII, 팔레트 확장). 고블린은 이번엔 유지. 미러/Remap 헬퍼는 발키리·마법사 완료 후 정리.

### M2b 아트 완성
발키리(날개 투구·긴 금발·방패·창), 마법사(큰 뾰족 모자·로브·빛나는 눈·지팡이), 유령/악마/사신 손도트(사신 64x64), 고블린 비대칭 재작성, **무기 3종 손도트 + 빌드 시 16방향 최근접 회전 프레임**, 화염구/마법탄/보물, **이펙트 도트화**(파티클=정사각 도트, 베기=굵은 도트 줄기, 빛무리 3단 밴딩).

### M3 직업 시스템
`ClassDef`(스탯) + `AttackDef`(shape: Arc/Line/Circle/Bolt, 범위·각도·배율·넉백·기절·dur·hitAt·돌진·이펙트), `ApplyHits` shape 기반 일반화, 마법사 `PlayerShot` 투사체. 전사(HP×1.2, 가로베기→내려찍기→회전베기, 분노 패시브) / 발키리(찌르기×2→방패 강타, 패링 0.6s·대시 무적+0.1s) / 마법사(마법탄→2연발→폭발, 대시 거리+30%). **직업 선택 UI**(타이틀 윈도우 카드 3장), 게임오버 "다시 도전/직업 변경". 봇 시뮬로 밸런스(직업 간 도달 웨이브 ±30%).

### M4 HUD/UI/폰트 (FF 윈도우풍)
파란 세로 그라데이션 + 흰/회색 이중 테두리 윈도우 패널(HUD·업그레이드·타이틀·직업선택·게임오버), 손가락/화살표 커서, 흰 글씨+1px 그림자, **OFL 픽셀 폰트(Galmuri 등) 사용 글자 서브셋**으로 교체(Black Han Sans ~1MB 제거), `Strings` 갱신.

### M5 마무리
직업별 브라우저 스모크(`measure-load.mjs --smoke`), 로딩/용량 측정(기준선 11.89MB), `CLAUDE.md` 갱신(픽셀 파이프라인·아트 규칙·도구), 미사용 헬퍼 정리, 커밋. (푸시/배포는 요청 시)

### 릴리스 직전 최적화 체크리스트 (CLAUDE.md에도 기록됨)
Release 프로파일(DiskSizeLTO/OptimizeSize/Strip High) 빌드·비교, TMP 폰트 정적 아틀라스(TTF 제외), 미사용 `com.unity.modules.*`·URP 셰이더 변형 정리, 시작 시 CPU 작업 분산(`SfxSynth` 18클립), Pages 압축 실험(Disabled vs Gzip 폴백), 필요 시 Brotli 가능한 호스팅 검토.

## 6. 개발 워크플로 메모
- **에디터 조작**: unity-mcp `Unity_RunCommand`(타입 직접 호출, `System.Reflection`/`File.Delete`/`Stopwatch` 금지 → 에디터 스크립트로 분리). 에디터가 **백그라운드면 플레이어 루프가 frame 1에서 멈춤** → 검증은 `IlsumDebugTools.SimulateAndCapture(png, 초, 너비CSS, 높이CSS, 시드, dpr=2)`(플레이 모드 없이 결정적 시뮬+픽셀 렌더 PNG)와 `ExportAtlas(png)`(아틀라스 PNG).
- **빌드**: `IlsumBuild.BuildWebGLDeferred()` 큐잉 → `Logs/ilsum-build.txt`의 `DONE` 폴링(백그라운드 bash). 약 1~2분. 결과 `Builds/WebGL`(gitignore).
- **브라우저 검증**: `(cd Builds/WebGL && python3 -m http.server 8765)` + `node Tools/measure-load.mjs http://localhost:8765/ --smoke --out=<dir>` (헤드리스 Chrome, DPR2, 터치). 4G/CPU4x 측정은 `--net=4g --cpu=4`.
- **스프라이트 확대 보기**: 스크래치패드 `venv`(PIL 설치됨) — 아틀라스 PNG를 NEAREST로 확대·합성. 참고 이미지: `Docs/Reference_Images/vvofgro7vjpc1.png`, `20230411222754_198984.jpg`.
- **커밋**: 로컬 복원점은 자유, **푸시/배포는 사용자 요청 시에만**. 배포는 빌드 후 `./Tools/deploy-pages.sh` + 필요 시 `gh api -X POST repos/imsunghoon-com2us/ilsum/pages/builds`.

## 7. 열린 이슈 / 리스크
- **손도트 품질**은 내가 ASCII로 찍는 한계가 있어 반복 필요(참고 이미지 수준 도달이 가장 큰 리스크).
- 서브픽셀 스크롤이 이동 중 도트 폭을 미세하게 달리 보이게 할 수 있음(필요 시 저속/정지 스냅).
- 충돌 반경은 그대로라 스프라이트가 커져도 판정이 관대(시각-판정 불일치).
- 현재 공개 사이트는 구버전 → 리스킨 완료 후 Release 빌드로 재배포 필요(사용자 승인 시).
