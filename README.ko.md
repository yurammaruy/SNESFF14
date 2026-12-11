<p align="center">
  <img src="assets/banner.webp" alt="SNES in FF14" width="880">
</p>

<p align="center">[Português](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [中文](README.zh.md) · [한국어](README.ko.md)</p>

# SNES in FF14

**게임 세계의 캐릭터 앞에 놓인 TV**에서 SNES 에뮬레이터(libretro + snes9x)를 실행하는 Dalamud 플러그인입니다. 듀티 대기나 긴 제작 중 시간을 보내기에 좋습니다. 모든 것이 창이 아닌 게임 화면 위의 HUD로 그려집니다.

> **주의:** Dalamud 플러그인은 스퀘어 에닉스가 공식적으로 허용하지 않습니다. 사용에 대한 책임은 본인에게 있습니다.
> 이 프로젝트에는 **ROM이나 BIOS가 포함되어 있지 않습니다**. 사용할 권리가 있는 ROM만 사용하세요.

## 설치

1. 게임에서: `/xlsettings` → **Experimental** 탭 → **Custom Plugin Repositories**.
2. 다음 URL을 추가하고 저장하세요:

   ```
   https://raw.githubusercontent.com/yurammaruy/SNESFF14/main/repo.json
   ```

3. `/xlplugins` → **All Plugins**에서 **SNES in FF14**를 검색해 설치하세요.

## 사용법

- `/snes` 에뮬레이터 열기/최소화. `/snes <ROM 경로>` ROM 바로 열기. `/snes pause` 일시정지/재개.
- 처음 한 번: **설정 → libretro 코어 다운로드** (클릭할 때만 buildbot.libretro.com에서 공식 `snes9x_libretro.dll`을 내려받습니다).
- ROM을 ROM 폴더에 넣고(자동 생성, 메뉴의 **ROM 폴더**로 열기) 목록에서 게임을 고르세요.
- TV는 **게임 세계의 캐릭터 앞**에 나타납니다. 설정에서 거리, 높이, 크기를 조절할 수 있습니다. TV 뒷면은 검은색입니다. **반대편** 버튼은 TV를 캐릭터의 반대쪽으로 옮깁니다.
- **버튼 막대는 화면 아래에 고정**되며 TV 아래쪽 버튼처럼 동작합니다: LED(클릭하여 키보드 전용/해제), 볼륨, **메뉴**, **설정**, **반대편**, **최소화**. 버튼 위에 마우스를 올리면 설명이 표시됩니다.
- **키보드:** 캡처 중에는 키 입력이 SNES에만 전달되고 캐릭터는 움직이지 않습니다. HUD 밖을 클릭하면 키보드가 게임으로 돌아갑니다.
- **Esc로 최소화**: 일시정지·음소거 후 모서리에 게임패드 아이콘이 표시됩니다. 클릭하면 복귀합니다(드래그 가능).
- **언어:** 기본값은 포르투갈어입니다. 설정 → 언어에서 포르투갈어, 영어, 일본어, 독일어, 프랑스어, 중국어, 한국어로 바꿀 수 있습니다.
- 상태 저장과 세이브 RAM은 ROM별로 플러그인 설정 폴더에 저장됩니다.

## 빌드

```
dotnet build SnesInFF14/SnesInFF14.csproj -c Release
```

## 버전 배포

```
git tag v0.2.2.0
git push origin v0.2.2.0
```

워크플로가 빌드하고 `latest.zip`이 포함된 릴리스를 만들고 `repo.json`을 갱신합니다.

## 라이선스

플러그인은 원하는 라이선스로 배포할 수 있습니다. snes9x 코어는 자체(비상업) 라이선스가 있으며 별도로 다운로드되고 여기서 재배포되지 않습니다.
