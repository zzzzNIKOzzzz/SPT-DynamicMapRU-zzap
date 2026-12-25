<p align="center">
  <a href="README.md"><img alt="한국어 (현재 문서)" src="https://img.shields.io/badge/%ED%95%9C%EA%B5%AD%EC%96%B4-%ED%98%84%EC%9E%AC%20%EB%AC%B8%EC%84%9C-1f6feb?style=for-the-badge"></a>
  <a href="README.en.md"><img alt="English" src="https://img.shields.io/badge/English-Read%20in%20English-6e7681?style=for-the-badge"></a>
</p>

# SPT-DynamicMapRU (zzap)

---
Это форк на мод с добавлением русского языка и разделением маркеров фракций. Я ни на что не претендую, лишь хочу добавить качество пользования для русскоговорящего комьюнити.
На GitHub создан для того, чтобы не потерять наработки и, возможно, авторы используют для себя какие-то методы для создания ЛУЧШЕЙ И ИДЕАЛЬНОЙ карты для всех!
Выражаю огромную благодарность всем авторам, которые стараются для всех, чтобы однажды поиграть и насладиться игрой. А не бесконечно тестировать))
---
This is a fork of the mod that adds Russian language support and separates faction markers. I’m not claiming any credit; I simply want to improve the user experience for the Russian-speaking community.
I’ve set this up on GitHub to ensure the work isn’t lost—and perhaps the original authors might find some of these methods useful in creating the BEST, most perfect map for everyone!
Huge thanks to all the authors who put in the effort so that, one day, we can actually sit back and enjoy the game—instead of just testing it endlessly!
---
이 모드는 러시아어를 추가하고 진영 마커를 분리하는 기존 모드를 포크한 것입니다. 저는 어떤 권리도 주장하지 않으며, 단지 러시아어를 사용하는 커뮤니티의 사용자 경험을 개선하고자 할 뿐입니다.
이 GitHub 계정은 기존 작업이 손실되지 않도록 보존하고, 원작자들이 자신들의 방식을 활용하여 모두에게 가장 이상적인 지도를 만들 수 있도록 하기 위해 만들어졌습니다.
모두가 언젠가 게임을 즐길 수 있도록 열심히 노력해 주시는 모든 원작자분들께 깊은 감사를 드립니다. 끝없는 테스트에만 매달리지 않으시길 바랍니다.
---

### ⚠️ IMPORTANT NOTICE / DISCLAIMER

- **Original Author:** Michael P. Starkweather (mpstark) — 1.2.x maintained by acidphantasm
- **Original Repository:** SPT-DynamicMaps
- **Original Link:** https://github.com/mpstark/SPT-DynamicMaps
- **License:** MIT (code) · map images: see each map folder (CC BY-NC-SA 4.0 / MIT data)

1. **Reflection & Take-Downs:** I deeply reflect on the ECOT incident. As an AI-assisted "vibe coder," I will immediately delete files if the original authors ask.
2. **No Re-Distribution:** These ported builds are unverified, temporary fixes. Please do NOT re-upload or share them anywhere else.
3. **Do Not Pester Original Authors:** Never report bugs or pester original modders regarding issues from my unofficial ports.
4. **Full Credit & Respect:** I will always credit original creators on GitHub and prioritize their decisions above all else.
5. **Support Original Creators:** Instead of using my ports, please visit the original authors' Forge pages to leave kind words or tips.

---

## 변경 이력

전체 변경 이력 4개는 [`changelog/`](changelog/) 폴더에 10개씩 나눠 있습니다 (번호가 클수록 최신, 최신 파일: [`CHANGELOG-001.md`](changelog/CHANGELOG-001.md)). 릴리즈별 요약은 [Releases](../../releases).

## 무엇이 다른가

SPT 5.0용 DynamicMaps(게임 지도 화면을 쓸 만한 지도로 바꾸는 모드)입니다.

SPT 4.1을 쓰시면 [이전 판(v2)](https://github.com/danyhappy564-cmyk/SPT-DynamicMap-zzap--bootleg-/releases/tag/v2)을 받으십시오. 소스는 [`4.1` 브랜치](https://github.com/danyhappy564-cmyk/SPT-DynamicMap-zzap--bootleg-/tree/refs/heads/4.1)에 있습니다.

- **지도 13장**: 공장·세관·삼림·해안가·인터체인지·리저브·등대·타르코프 시내·그라운드 제로·연구소·미궁·쇄빙선·터미널. 지명·탈출구·이동 지점·잠긴 문·스위치 표시 포함. 인터체인지·등대·연구소는 지금 게임 지형에 맞춘 그림만 들어 있습니다.
- **위험 구역**: 인터체인지·등대·터미널 지도에 지뢰 지역(빨강)·저격 구역(주황 빗금)·못 가는 구역(어둡게)을 게임 데이터 위치로 그렸습니다.
- **연구소**: 1층 비밀 연구실과 2층 보일러실 위 사무실까지 그려져 있습니다. 어두운 연구소 레이드에서도 같은 지도가 뜹니다.
- **쇄빙선**: 릴리즈 zip에 들어 있습니다(그림 제작: 파인애플애호가). 저장소에는 올리지 않았습니다.
- **한국어**: F12 설정과 지도 글자(지명·탈출구·문·층 이름). F12 "언어" = 자동 / 한국어 / English.
- **세력별 봇 색**: RUAF·블랙 디비전·레이더·로그·사이비 교도·보스 부하·터미널 민간인을 스캐브 색 대신 각자 색으로 보여 줍니다. F12 "6. 마커 색"에서 색을 바꾸거나 "세력별 색 구분"을 끄면 원래처럼 스캐브 색.
- **빠른 지도 그림**: 지도 그림을 메뉴가 뜰 때 뒤에서 미리 준비해, 지도를 처음 열 때 멈추지 않습니다.
- **퀘스트 핀**: 핀 밑에 퀘스트 이름이 나옵니다(스토리 퀘스트는 장 이름). 목표를 끝내면 지도를 다시 열지 않아도 핀이 사라집니다.
- **미니맵 끊김 줄이기**: 같은 층이면 다시 계산하지 않고, 확대가 끝난 뒤 한 번만 저장하고, 마커와 지도 그림을 따로 그립니다. F12에 미니맵 갱신 간격 설정 추가.
- 원본 기능 설명은 [`Plugin/README.md`](Plugin/README.md).

### 알려진 한계

- 연구소에는 지도 그림에 아직 없는 구역이 있습니다(아래쪽 복도 끝, 왼쪽 아래 방, 2층 위쪽 일부). 내 위치 표시는 그 구역에서도 맞습니다.
- 터미널과 미궁은 SPT에서 레이드가 꺼져 있을 수 있습니다. 지도는 메뉴에서 볼 수 있습니다.

## 설치

- 릴리즈의 `DynamicMaps-2.0.1.zip`을 SPT 폴더에 풀어 주세요. 클라이언트(`BepInEx/plugins/mpstark-dynamicmaps`)와 서버(`SPT_Runtime/user/mods/mpstark-dynamicmaps`)가 한 벌입니다.
- **DynamicMaps-Extended와 같이 설치하지 마세요**(같은 모드를 고친 다른 판이라 충돌합니다).

## 직접 빌드

```
dotnet build Server/mpstark-dynamicmaps.csproj -c Release
```

클라이언트까지 같이 빌드되고 `release/DynamicMaps-<버전>.zip`이 만들어집니다. 게임 설치 없이 빌드됩니다.

## 원작자·라이선스

- 플러그인 코드: Michael P. Starkweather(mpstark)의 [SPT-DynamicMaps](https://github.com/mpstark/SPT-DynamicMaps), MIT ©2024 — [`Plugin/LICENSE`](Plugin/LICENSE). 1.2.x부터의 유지보수는 acidphantasm. 2.0.1의 일부 기능(목표를 끝낸 핀 바로 지우기, 열쇠에 따른 문 표시 바로 바꾸기, ESC 메뉴에서 지도 감추기)과 해안선·인터체인지·등대의 새 표시는 acidphantasm의 [SPT-DynamicMaps](https://github.com/acidphantasm/SPT-DynamicMaps) 1.3.1~1.4.0에서 가져왔습니다. 이 판에서 고친 코드도 MIT.
- 원본 지도·데이터: TarkovData(TarkovTracker), TarkovDev(MIT ©2019 Oskar Risberg), Shebuka 지도 그림(CC BY-NC-SA 4.0) — [`map_and_data_credits.txt`](Plugin/Resources/Maps/map_and_data_credits.txt)와 각 지도 폴더의 LICENSE.
- 마커 아이콘: [`marker_credits.txt`](Plugin/Resources/Markers/marker_credits.txt) (BTR 아이콘 Kuromi).
- 등대·인터체인지는 원본 DynamicMaps 그림(Shebuka) 바탕에 리워크로 바뀐 곳만 게임 지형에서 뽑아 고친 것, 터미널은 설치된 게임 지형에서 직접 만든 것 — 모두 CC BY-NC-SA 4.0(각 폴더의 `LICENSE-MODIFIED BY ZZAP.md`·`zzap-LICENSE.md`). 게임 자산의 권리는 원권리자에게 있습니다.
- 연구소는 원본 Labs 그림(Shebuka)의 범위를 넓히고 1층 비밀 연구실·2층 사무실을 더한 것으로 원본과 같은 CC BY-NC-SA 4.0(`Labs_Rework/Layers/zzap-CHANGES.md`).
- 지도 그림(SVG)을 화면에 그리는 부분은 Unity의 Vector Graphics와 LibTessDotNet 코드를 씁니다 — 라이선스 글은 [`Plugin/VectorGraphics/NOTICES.md`](Plugin/VectorGraphics/NOTICES.md).
