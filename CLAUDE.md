# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 프로젝트 개요

- Unity 6 프로젝트 (에디터 버전 `6000.6.11f1`, `ProjectSettings/ProjectVersion.txt` 참고), 제품명 `ilsum`
- 현재는 URP 템플릿 초기 상태: 커스텀 게임 코드 없음 (`Assets/TutorialInfo`는 템플릿 Readme용 코드)
- git 저장소가 아니며, 빌드/린트/테스트 스크립트나 README도 없음

## 빌드 및 실행

- CLI 빌드 스크립트는 없음. Unity Editor(Hub)에서 프로젝트를 열어 Play/Build 수행
- 에디터 연동은 `unity-mcp` MCP 도구 사용 (`Unity_RunCommand`, `Unity_GetConsoleLogs`, `Unity_Camera_Capture` 등). 코드 변경 후 컴파일 오류는 `Unity_GetConsoleLogs`로 확인
- 테스트 프레임워크(`com.unity.test-framework`)가 `Packages/manifest.json`에 없음. 테스트가 필요하면 패키지 추가 후 Test Runner 사용

## 아키텍처 / 설정

- **렌더 파이프라인**: URP 17.6.0. `Assets/Settings/`에 PC/Mobile용 RP Asset·Renderer가 각각 분리되어 있음 (`PC_RPAsset`, `Mobile_RPAsset` 등). 품질 레벨별 할당은 `ProjectSettings/QualitySettings.asset`에서 관리
- **입력**: 새 Input System(`com.unity.inputsystem` 1.20.1) 사용, `activeInputHandler: 1`(새 시스템 전용). 액션 정의는 `Assets/InputSystem_Actions.inputactions`. 레거시 `UnityEngine.Input` API는 사용 불가
- **UI**: `com.unity.ugui` 2.6.0
- **씬**: `Assets/Scenes/SampleScene.unity` (기본 샘플 씬)
- **AI 관련 패키지**: `com.unity.ai.assistant`, `com.unity.ai.inference` 포함

## 규칙

- 코드 주석, 커밋 메시지, 문서는 한국어로 작성하고 변수명/함수명은 영어를 사용 (전역 CLAUDE.md 규칙)
- `.meta` 파일은 에셋 GUID를 담고 있으므로 에셋 이동/삭제 시 반드시 짝을 맞춰 처리
- `Library/`, `Temp/`, `Logs/`, `UserSettings/`는 Unity가 생성하는 폴더이므로 수정 금지 (버전 관리 시 제외 대상)
