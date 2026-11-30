# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 프로젝트 개요

- Unity 6 프로젝트 (에디터 버전 `6000.6.11f1`, `ProjectSettings/ProjectVersion.txt` 참고), 제품명 `ilsum`
- 현재는 URP 템플릿 초기 상태: 커스텀 게임 코드 없음 (`Assets/TutorialInfo`는 템플릿 Readme용 코드)
- git 저장소가 아니며, 빌드/린트/테스트 스크립트나 README도 없음

## 빌드 및 실행

- CLI 빌드 스크립트는 없음. Unity Editor(Hub)에서 프로젝트를 열어 Play/Build 수행
- **에디터 작업은 `unity-mcp` 도구 사용**: 씬 조작, 콘솔 로그 확인(`Unity_GetConsoleLogs`), 에디터 코드 실행(`Unity_RunCommand`), 화면 캡처(`Unity_Camera_Capture` 등)를 통한 시각 검증. 코드 변경 후 컴파일 오류도 `Unity_GetConsoleLogs`로 확인
- **빌드/테스트는 unity CLI 사용**: batchmode 빌드, 테스트 실행 등 헤드리스·재현 가능한 작업. 같은 프로젝트를 에디터가 열고 있으면 CLI가 실행되지 않을 수 있으므로 주의
- 테스트 프레임워크(`com.unity.test-framework`)가 `Packages/manifest.json`에 없음. 테스트가 필요하면 패키지 추가 후 Test Runner 사용

## 아키텍처 / 설정

- **렌더 파이프라인**: URP 17.6.0. `Assets/Settings/`에 PC/Mobile용 RP Asset·Renderer가 각각 분리되어 있음 (`PC_RPAsset`, `Mobile_RPAsset` 등). 품질 레벨별 할당은 `ProjectSettings/QualitySettings.asset`에서 관리
- **입력**: 새 Input System(`com.unity.inputsystem` 1.20.1) 사용, `activeInputHandler: 1`(새 시스템 전용). 액션 정의는 `Assets/InputSystem_Actions.inputactions`. 레거시 `UnityEngine.Input` API는 사용 불가
- **UI**: `com.unity.ugui` 2.6.0
- **씬**: `Assets/Scenes/SampleScene.unity` (기본 샘플 씬)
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
